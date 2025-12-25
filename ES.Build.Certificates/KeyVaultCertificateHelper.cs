// <copyright file="KeyVaultCertificateHelper.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

// Ignore Spelling: Cer Akv

namespace ES.Build.Certificates.KeyVaults;

using System.Linq;
using System.Security.Cryptography;
using System.Threading.Tasks;
using Azure;
using Azure.Core;
using Azure.Security.KeyVault.Certificates;
using ES.Build.Certificates.Enums;
using ES.Build.Certificates.Operations;
using ES.Build.Signing.Data.Enums;
using AkvCertWithPolicy = Azure.Security.KeyVault.Certificates.KeyVaultCertificateWithPolicy;

/// <summary>
/// Helper static class for operations involving Azure Key Vault and Windows test certificates.
/// </summary>
public static class KeyVaultCertificateHelper
{
    private static KVP DefaultTag { get; } = new("CertificateType", "Leaf");
    private static KVP OpcVsixSha2Tag { get; } = new("Exportable", "True");
    private static string OpcCertName { get; } = "OpcVsixSha2";

    /// <summary>
    /// Clobbers an existing certificate operation in Azure Key Vault.
    /// </summary>
    /// <param name="name"></param>
    /// <param name="client"></param>
    /// <param name="logger"></param>
    /// <returns></returns>
    public static async Task ClobberExistingOperationAsync(string name, CertificateClient client, ILogger? logger = null)
    {
        try
        {
            logger?.LogInformation($"Deleting existing certificate operation for {name} in {client.VaultUri}");
            var op = await client.GetCertificateOperationAsync(name).ConfigureAwait(false);
            await op.DeleteAsync().ConfigureAwait(false);
        }
        catch
        {
            logger?.LogDebug($"Exception when attempting to delete existing operation for {name}");
        }
    }

    /// <summary>
    /// Gets all certificate properties from an Azure Key Vault client.
    /// </summary>
    /// <param name="azureClient"></param>
    /// <returns>List of all non-pending certificate properties from vault.</returns>
    public static async Task<List<CertificateProperties>> GetCertificatePropertiesAsync(CertificateClient azureClient)
    {
        AsyncPageable<CertificateProperties> certificateProperties =
            azureClient.GetPropertiesOfCertificatesAsync();

        List<CertificateProperties> certificateList = [];
        await foreach (CertificateProperties certProps in certificateProperties.ConfigureAwait(false))
        {
            certificateList.Add(certProps);
        }

        return certificateList;
    }

    /// <summary>
    /// Merges tags from an existing certificate into a new certificate options object.
    /// </summary>
    /// <param name="name">The name of the certificate</param>
    /// <param name="myTags">The new tags to be added</param>
    /// <param name="oldProperties">The old tags to include or overwrite</param>
    /// <param name="logger"></param>
    public static void MergeTags(
        string name,
        IDictionary<string, string> myTags,
        CertificateProperties oldProperties,
        ILogger? logger = null)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(myTags);

        // If no tags are found, return unchanged
        if (!oldProperties.Tags.IsNullOrEmpty())
        {
            // Add tags to new cert options if they don't already exist
            foreach (KVP tag in oldProperties.Tags)
            {
                if (!myTags.TryGetValue(tag.Key, out string? value) || string.IsNullOrWhiteSpace(value))
                {
                    myTags.Add(tag.Key, tag.Value);
                }
                else
                {
                    logger?.Log(LogLevel.Warning, $"Tag {tag.Key}={tag.Value} for certificate already exists in local set: {tag.Key}={value}");
                }
            }
        } else
        {
            logger?.Log(LogLevel.Debug, $"Previous version of {name} in {oldProperties.VaultUri} has no tags to merge.");
        }
    }

    /// <summary>
    /// Extracts the key pair from a certificate and creates a new self-signed Windows test certificate.
    /// Effectively resets a certificate to a self-signed state before it was merged with a public key signed by a CA.
    /// Useful for testing certificate merge operations on old key-pairs without having to make new CALM requests.
    /// </summary>
    /// <param name="cert">The certificate to revert back to self-signed state</param>
    /// <param name="certInfo"></param>
    /// <param name="client"></param>
    /// <param name="props"></param>
    /// <param name="logger"></param>
    /// <returns>A result object representing the state of the operation</returns>
    public static async Task<KeyVaultCertificateOperationResult> ReSignAndUploadCertAsync(
        X509Certificate2 cert,
        CertificateInfo certInfo,
        CertificateClient client,
        Task<List<CertificateProperties>> props,
        ILogger? logger = null)
    {
        KeyVaultCertificateOperationResult result =
            new(CertificateOperationType.Generate, certInfo.Name, client.VaultUri)
            {
                Success = false
            };

        try
        {
            // Depending on which historical set of certificates we're working with, we may need to always specify SHA256.
            // This is mostly test code to simulate the behavior of the CALM service, so no need to spend time dynamically determining the algorithm.
#pragma warning disable CS0618 // Type or member is obsolete
            certInfo.AlgorithmType = AlgorithmType.Sha2;
#pragma warning restore CS0618 // Type or member is obsolete

            HashAlgorithmName hashAlgorithm = CertificateRequestHelper.AlgorithmTypeNameMap[certInfo.HashAlgorithm.Value];
            CertificateRequest req = new(certInfo.Subject.ToString(), cert.GetRSAPrivateKey(), hashAlgorithm, RSASignaturePadding.Pkcs1);

            // Create a self-signed certificate. 
            // Expiration here doesn't really matter since we're just storing the certificate for the key pair, and not the cert itself.
            using X509Certificate2 tmp = req.CreateSelfSigned(DateTimeOffset.UtcNow, DateTimeOffset.UtcNow.AddMonths(6));

            Pkcs12LoaderLimits limits = new()
            {
                // Preserves the friendly name of the certificate
                PreserveCertificateAlias = true
            };

            X509Certificate2 selfSigned = X509CertificateLoader.LoadPkcs12(
                tmp.Export(X509ContentType.Pfx),
                string.Empty,
                X509KeyStorageFlags.Exportable | X509KeyStorageFlags.EphemeralKeySet,
                limits);

            // Process the self-signed certificate and stage for future merge
            // This is where setup ends and the actual test begins 🧪
            return await StagePendingKeyVaultCertAsync(certInfo.Name, selfSigned, client, props, clobberExistingOperation: true, logger: logger).ConfigureAwait(false);
        }
        catch(Exception e)
        {
            result.Success = false;
            result.Exception = e;
            return result;
        }
    }

    /// <summary>
    /// Processes a self-signed certificate for storage in Azure Key Vault.
    /// The certificate is marked as disabled and pending until a signed public key is merged with it.
    /// </summary>
    /// <param name="name">The name of the cert as it would appear in AKV</param>
    /// <param name="selfSigned">The self-signed private certificate</param>
    /// <param name="client">The client to use for AKV operations</param>
    /// <param name="certificatePropertiesTask">A task that returns certificate properties from which tags are extracted.</param>
    /// <param name="additionalTags">Additional user supplied tags to include</param>
    /// <param name="clobberExistingOperation">deletes any existing operations targeting the certificate name.</param>
    /// <param name="logger"></param>
    /// <returns>A result object representing the state of the operation</returns>
    /// <exception cref="ArgumentException"/>
    public static async Task<KeyVaultCertificateOperationResult> StagePendingKeyVaultCertAsync(
        string name,
        X509Certificate2 selfSigned,
        CertificateClient client,
        Task<List<CertificateProperties>>? certificatePropertiesTask = null,
        KVP[]? additionalTags = null,
        bool clobberExistingOperation = false,
        ILogger? logger = null)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            string msg = "No certificate name provided";
            logger?.LogError(msg);
            throw new ArgumentException(msg);
        }

        KeyVaultCertificateOperationResult result =
            new(CertificateOperationType.Generate, name, client.VaultUri)
            {
                Success = false
            };

        try
        {
            ArgumentNullException.ThrowIfNull(selfSigned);

            ImportCertificateOptions options = new(name, selfSigned.Export(X509ContentType.Pfx));
            options.Tags.Add(DefaultTag);

            // Add additional user provided tags
            if (additionalTags is not null)
            {
                foreach (KVP tag in additionalTags)
                {
                    options.Tags.Add(tag);
                }
            }

            // Add specific tag for OpcVsixSha2
            if (name.EqualsIgnoreCase(OpcCertName))
            {
                options.Tags.Add(OpcVsixSha2Tag);
            }

            // imported certificates should be disabled until merged with signed public key
            options.Enabled = false;
            options.Policy = new CertificatePolicy
            {
                // We have to set reuse key to true to allow the merge operation to succeed.
                // Otherwise, CreateCertificateOperation will have AKV create a completely new key pair.
                ReuseKey = true,
                ContentType = CertificateContentType.Pkcs12,
                Exportable = true,
            };

            string keyTypeOid = selfSigned.PublicKey.Oid.Value;
            switch (keyTypeOid)
            {
                case CertificateRequestHelper.RsaOid:
                    options.Policy.KeySize = selfSigned.GetRSAPrivateKey().KeySize;
                    options.Policy.KeyType = CertificateKeyType.Rsa;
                    break;
                case CertificateRequestHelper.EccOid:
                    options.Policy.KeyCurveName = CertificateKeyCurveName.P521;
                    options.Policy.KeyType = CertificateKeyType.Ec;
                    break;
                default:
                    throw new ArgumentException($"Unrecognized key type OID: {keyTypeOid}");
            }

            // If a certificate is already waiting for a signed public key, any attempt to upload
            // a new certificate of the same name will fail. ClobberExistingOperation will delete
            // the existing operation and allow the new certificate to be uploaded.
            if (clobberExistingOperation)
            {
                await ClobberExistingOperationAsync(options.Name, client, logger).ConfigureAwait(true);
            }

            // If an existing certificate is found, we will need to merge the tags
            CertificateProperties? oldProperties = null;
            if (certificatePropertiesTask is not null)
            {
                List<CertificateProperties> props = await certificatePropertiesTask.ConfigureAwait(false);
                oldProperties = props
                    .Where((certProp) => certProp.Name.EqualsIgnoreCase(name))
                    .OrderByDescending(certProp => certProp.NotBefore)
                    .FirstOrDefault();
            }

            // Upload the certificate to Azure Key Vault
            Response<AkvCertWithPolicy> uploadResponse =
                await UploadCertificateAsync(
                    options,
                    client,
                    oldProperties,
                    logger)
                .ConfigureAwait(false);

            result.Response = uploadResponse.GetRawResponse();
            result.Success = !result.Response.IsError;

            // return immediately if the upload failed
            if (!result.Success)
            {
                return result;
            }

            logger?.LogInformation($"Self-signed Certificate {name} successfully uploaded. Preparing for future merge...");

            // This kicks off a certificate creation operation in Azure Key Vault. It will be in a pending state until
            // we get the signed public key and merge it with the self-signed certificate.
            CertificateOperation pendingMergeOperation =
                await client!.StartCreateCertificateAsync(
                    name,
                    uploadResponse.Value?.Policy,
                    enabled: true,
                    tags: uploadResponse.Value?.Properties?.Tags,
                    preserveCertificateOrder: null)
                .ConfigureAwait(false);

            await pendingMergeOperation.UpdateStatusAsync().ConfigureAwait(false);
            result.Response = pendingMergeOperation.GetRawResponse();
            result.Success = !result.Response.IsError;
            return result;
        }
        catch(Exception e)
        {
            result.Success = false;
            result.Exception = e;
            return result;
        }
    }

    /// <summary>
    /// Uploads a certificate to Azure Key Vault.
    /// </summary>
    /// <param name="importOptions"></param>
    /// <param name="client"></param>
    /// <param name="oldProperties"></param>
    /// <param name="logger"></param>
    /// <returns>A result object representing the state of the import</returns>
    /// <exception cref="ArgumentNullException">Can be Thrown when importOptions or client is null</exception>
    public static async Task<Response<AkvCertWithPolicy>> UploadCertificateAsync(
        ImportCertificateOptions importOptions,
        CertificateClient client,
        CertificateProperties? oldProperties = null,
        ILogger? logger = null)
    {
        // Ensure the certificate and client are not null
        ArgumentNullException.ThrowIfNull(importOptions);
        ArgumentNullException.ThrowIfNull(client);

        try
        {
            logger?.Log(LogLevel.Debug, $"Preparing certificate \"{importOptions.Name}\" for upload to \"{client.VaultUri}\"");

            // Add in any tags from an existing AKV certificate
            // Need to pass in the exact reference to Tags dictionary because it can not be set, only modified.
            if (oldProperties is not null)
            {
                MergeTags(importOptions.Name, importOptions.Tags, oldProperties);
            }

            logger?.Log(LogLevel.Debug, $"Importing certificate \"{importOptions.Name}\" to \"{client.VaultUri}\"");
            return await client.ImportCertificateAsync(importOptions).ConfigureAwait(false);
            
        }
        catch (Exception e)
        {
            string msg = $"Failed to upload certificate \"{importOptions.Name}\" to \"{client.VaultUri}\"";
            logger?.LogWarning(e, msg);
            throw;
        }
    }
}
