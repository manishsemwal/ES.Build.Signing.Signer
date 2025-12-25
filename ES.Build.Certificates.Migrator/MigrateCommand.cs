// <copyright file="MigrateCommand.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Certificates.Migrator;

using System.Collections.Generic;
using System.ComponentModel;
using System.Net;
using System.Security.Cryptography.X509Certificates;
using System.Text.RegularExpressions;
using Azure;
using Azure.Core;
using Azure.Security.KeyVault.Certificates;
using ES.Build.Certificates.Command;
using ES.Build.Certificates.Interfaces;
using ES.Build.Certificates.KeyVaults;
using ES.Build.Certificates.Operations;
using ES.Build.Signing.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Internal.Windows.Tools.Build.Utilities;

/// <summary>
/// Command line options to create Windows test certificates.
/// </summary>
[Description(
    "Downloads certificates with non-integrated issuers to memory from one key vault and uploads them to one or more key vaults")]
[VerbName("migrate")]
[SupportSpaceAsOptionValueSeparator]
public sealed class MigrateCommand : CommandBase
{
    internal static readonly string CertificateNotFoundReasonPhrase = "CertificateNotFound";

    /// <summary>
    /// Empty constructor for OptionsParser.
    /// </summary>
    public MigrateCommand()
    {
    }

    /// <summary>
    /// Constructor for testing purposes.
    /// </summary>
    /// <param name="client"></param>
    /// <param name="destinations"></param>
    internal MigrateCommand(CertificateClient client, CertificateClient[] destinations)
    {
        AzureClient = client;
        DestinationClients = destinations;
    }

    /// <summary>
    /// Deletes pending Azure certificate operations and allows a new certificate of the same name to be uploaded.
    /// </summary>
    [DefaultValue(false)]
    [Description("Optional: Deletes pending Azure certificate operation and allows a new certificate of the same name to be uploaded.")]
    [Aliases("clobber")]
    public bool ClobberExistingOperation { get; set; }

    /// <summary>
    /// List of key vault Uri to upload certificates to.
    /// </summary>
    [Description("List of key vault URIs to upload certificates to.")]
    [Aliases("d", "destination")]
    public Uri[]? DestinationVaults { get; set; }

    /// <summary>
    /// Optional: Sets the lifetime percentage at which the certificate should be rotated.
    /// </summary>
    [DefaultValue(null)]
    [Description("Optional: Sets the lifetime percentage at which the certificate should be rotated.")]
    [Aliases("lifetime", "l")]
    public int? LifetimeRotationPercentage { get; set; }

    /// <summary>
    /// Optional: Add a friendly name to the certificate if it is not defined.
    /// </summary>
    [DefaultValue(true)]
    [Description("Optional: Sets a friendly name to the certificate.")]
    [Aliases("fn")]
    public bool SetFriendlyName { get; set; }

    /// <summary>
    /// Destination certificate clients.
    /// </summary>
    internal CertificateClient[]? DestinationClients { get; set; } = null;

    internal override async Task<List<Task<ICertificateOperationResult>>> RunCommandAsync()
    {
        // Validate arguments
        if (LifetimeRotationPercentage.HasValue && (LifetimeRotationPercentage.Value < 1 || LifetimeRotationPercentage.Value > 99))
        {
            throw new ArgumentOutOfRangeException(nameof(LifetimeRotationPercentage) ,$"Rotation percentage must be between 1 and 99.");
        }

        // Setup credential and source client. Credential will also be used for all clients
        // to discourage using a different identity to migrate certificates between tenants.
        // WorkloadIdentityCredential will throw an exception if it fails to initialize.
        TokenCredential credential = Credential;

        AzureClient ??= new(AzureKeyVault, credential, ClientOptions);

        // Fetch all certificates from the source using an async enumerable
        // https://learn.microsoft.com/en-us/archive/msdn-magazine/2019/november/csharp-iterating-with-async-enumerables-in-csharp-8
        AsyncPageable<CertificateProperties> sourceProps = AzureClient.GetPropertiesOfCertificatesAsync();

        // Setup destination clients if not already set by testing constructor
        DestinationClients ??= [.. DestinationVaults.Select((uri) => new CertificateClient(uri, credential))];

        // Asynchronously migrate each certificate to each destination.
        // As we discover each certificate, we will start a migration task for each destination.
        List<Task<ICertificateOperationResult>> migrateTasks = [];
        await foreach (CertificateProperties cert in sourceProps.ConfigureAwait(false))
        {
            // Attempting to pull a disabled certificate will throw an exception.
            // We may want to consider enabling them before migration, but ideally we
            // do not want to mutate the source key vault.
            if (!cert.Enabled.HasValue ||
                !cert.Enabled.Value)
            {
                Logger?.Log(LogLevel.Warning, $"Skipping disabled certificate: {cert.Name}");
            }
            // Only migrate specified certificates
            else if (!string.IsNullOrWhiteSpace(CertificateNameFilter) &&
                        !Regex.IsMatch(cert.Name, CertificateNameFilter, RegexOptions.IgnoreCase))
            {
                Logger?.Log(LogLevel.Debug, $"Skipping filtered certificate: {cert.Name}");
            }
            else
            {
                KeyVaultCertificateWithPolicy sourceCertWithPolicy = await AzureClient
                    .GetCertificateAsync(cert.Name)
                    .ConfigureAwait(false);

                // Return early if the source certificate is from an integrated CA.
                if (sourceCertWithPolicy.Policy.LifetimeActions.Any(a => a.Action == CertificatePolicyAction.AutoRenew))
                {
                    Logger?.Log(LogLevel.Warning, $"Skipping certificate with integrated CA: {cert.Name}");
                }
                else
                {
                    // Fetch the private key from source.
                    DownloadCertificateOptions downloadCertificateOptions = new(cert.Name)
                    {
                        KeyStorageFlags = X509KeyStorageFlags.Exportable | X509KeyStorageFlags.EphemeralKeySet
                    };

                    // Start the private key download task to be shared/awaited by all destinations clients.
                    Task<Response<X509Certificate2>> privateKeyTask = AzureClient!
                        .DownloadCertificateAsync(downloadCertificateOptions);

                    // Start a migration task for each cert + destination client.
                    foreach (CertificateClient destination in DestinationClients)
                    {
                        migrateTasks.Add(MigrateCertificateAsync(sourceCertWithPolicy, privateKeyTask, destination));
                    }
                }
            }
        }

        await Task.WhenAll(migrateTasks).ConfigureAwait(false);
        return migrateTasks;
    }

    private async Task<ICertificateOperationResult> MigrateCertificateAsync(
    KeyVaultCertificateWithPolicy sourceCer,
    Task<Response<X509Certificate2>> privateKeyPair,
    CertificateClient dest,
    ILogger? logger = null)
    {
        // Validate arguments
        ArgumentNullException.ThrowIfNull(sourceCer, nameof(sourceCer));
        ArgumentNullException.ThrowIfNull(privateKeyPair, nameof(privateKeyPair));
        ArgumentNullException.ThrowIfNull(dest, nameof(dest));

        MigrateCertificateOperationResult result =
            new(sourceCer.Name, sourceCer.Properties.VaultUri, dest.VaultUri)
            {
                Success = false
            };

        try
        {
            // Fetch the source certificate policy.
            CertificatePolicy sourcePolicy = sourceCer.Policy;

            // Await the private key download task.
            X509Certificate2 privateCert = await privateKeyPair.ConfigureAwait(false);

            // Add a friendly name if requested.
            if (SetFriendlyName)
            {
                privateCert.FriendlyName = $"{sourceCer.Name}-{FriendlyNameSuffix}";
            }

            ImportCertificateOptions importCertificateOptions = new(sourceCer.Name, privateCert.Export(X509ContentType.Pfx));

            // Fetch the destination certificate if it exists.
            string requestErrorCode = string.Empty;
            Response? httpResponse = null;
            Response<KeyVaultCertificateWithPolicy>? destinationCertificateResponse = null;
            CertificateProperties? destinationCertProperties = null;
            CertificatePolicy? destinationCertPolicy;

            try
            {
                destinationCertificateResponse = await dest
                    .GetCertificateAsync(sourceCer.Name)
                    .ConfigureAwait(false);

                httpResponse = destinationCertificateResponse.GetRawResponse();
            }
            catch (RequestFailedException e)
            {
                // Might still be a valid response if the certificate does not exist.
                httpResponse = e.GetRawResponse();
                requestErrorCode = e.ErrorCode ?? string.Empty;
            }

            if (!httpResponse!.IsError && destinationCertificateResponse is not null)
            {
                // We want to preserve any existing policies.
                destinationCertProperties = destinationCertificateResponse.Value.Properties;
                destinationCertPolicy = destinationCertificateResponse.Value.Policy;

                // If a certificate is already waiting for a signed public key, any attempt to upload
                // a new certificate of the same name will fail. ClobberExistingOperation will delete
                // the existing operation and allow the new certificate to be uploaded.
                if (ClobberExistingOperation)
                {
                    await KeyVaultCertificateHelper
                        .ClobberExistingOperationAsync(destinationCertProperties.Name, dest, logger)
                        .ConfigureAwait(false);
                }
            }
            // If the certificate does not exist, we will create a new policy.
            else if (httpResponse.Status == (int)HttpStatusCode.NotFound &&
                requestErrorCode.EqualsIgnoreCase(CertificateNotFoundReasonPhrase))
            {
                destinationCertPolicy = new CertificatePolicy(WellKnownIssuerNames.Unknown, privateCert.Subject)
                {
                    Enabled = true,
                    ContentType = CertificateContentType.Pkcs12,
                    Exportable = true,

                };
            }
            else
            {
                result.Response = httpResponse;
                result.Success = false;
                return result;
            }

            // Set the lifetime action if requested.
            if (LifetimeRotationPercentage.HasValue)
            {
                LifetimeAction lifetimeAction = new(CertificatePolicyAction.EmailContacts)
                {
                    LifetimePercentage = LifetimeRotationPercentage.Value
                };

                // Only a single lifetime action is allowed, so we have to clear if already exists
                destinationCertPolicy.LifetimeActions.Clear();
                destinationCertPolicy.LifetimeActions.Add(lifetimeAction);
            }

            // We should modify as few fields as possible to avoid
            // breaking existing certificates. These fields are an exception because they
            // must always be the same as the source certificate.
            destinationCertPolicy.KeySize = sourcePolicy?.KeySize;
            destinationCertPolicy.KeyType = sourcePolicy?.KeyType;
            destinationCertPolicy.KeyCurveName = sourcePolicy?.KeyCurveName;
            
            importCertificateOptions.Policy = destinationCertPolicy;
            foreach (KeyValuePair<string, string> tag in sourceCer.Properties.Tags)
            {
                importCertificateOptions.Tags[tag.Key] = tag.Value;
            }

            // Upload the certificate to the destination and record response
            Response<KeyVaultCertificateWithPolicy> response =
                await KeyVaultCertificateHelper
                .UploadCertificateAsync(
                    importCertificateOptions,
                    dest,
                    destinationCertProperties,
                    logger)
                .ConfigureAwait(false);

            result.Response = response.GetRawResponse();
            result.Success = !result.Response.IsError;

            return result;
        }
        catch (Exception e)
        {
            result.Success = false;
            result.Exception = e;
            return result;
        }
    }
}