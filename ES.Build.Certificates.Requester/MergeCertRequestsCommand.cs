// <copyright file="MergeCertRequestsCommand.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

// Ignore Spelling: Eku cred

namespace ES.Build.Certificates.Requester;

using System.ComponentModel;
using System.Linq;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Azure.Security.KeyVault.Certificates;
using ES.Build.Certificates.Interfaces;
using Microsoft.Internal.Windows.Tools.Build.Utilities;

/// <summary>
/// Command line options to create Windows test certificates.
/// </summary>
[Description(
    "Merges a public key signed by a CA with a private key stored in an Azure Key Vault." +
    "The cryptographic merge operation is done by Azure Key Vault so the private key is never ingested.")]
[VerbName("merge")]
[SupportSpaceAsOptionValueSeparator]
public sealed class MergeCertRequestsCommand : CommandBase
{
    /// <summary>
    /// Required empty constructor for OptionsParser.
    /// </summary>
    public MergeCertRequestsCommand()
    {
    }

    /// <summary>
    /// Constructor for testing purposes.
    /// </summary>
    /// <param name="client"></param>
    internal MergeCertRequestsCommand(CertificateClient client)
    {
        AzureClient = client;
    }

    /// <summary>
    /// Folder containing signed public keys.
    /// </summary>
    [Description("Folder containing signed public keys.")]
    [Aliases("pub", "pk")]
    public string? PublicKeys { get; set; }

    /// <summary>
    /// Gets or sets local certificate store name used for fetching private keys.
    /// </summary>
    [DefaultValue(CertEnrollReqStore)]
    [Description("Name of the local certificate store to use when merging private keys.\n" +
        $"Only used when {nameof(LocalKeys)} is set.")]
    [Aliases("store")]
    public string? SourceStoreName { get; set; }

    /// <summary>
    /// Gets or sets the location of the local certificate store used for fetching private keys.
    /// </summary>
    [DefaultValue(StoreLocation.CurrentUser)]
    [Description("Location of the local certificate store to use when merging private keys.\n" +
        $"Only used when {nameof(LocalKeys)} is set.")]
    [Aliases("sl")]
    public StoreLocation? SourceStoreLocation { get; set; }

    /// <summary>
    /// Gets or sets the name of the local certificate store where merged private certificates are placed.
    /// </summary>
    [DefaultValue("FulfilledCertificates")]
    [Description("Name of the local certificate store to place merged private certificates.\n" +
        $"Only used when {nameof(LocalKeys)} is set.")]
    [Aliases("dsn")]
    public string? DestinationStoreName { get; set; }

    /// <summary>
    /// Gets or sets the path of the folder where merged private certificates are placed.
    /// </summary>
    [DefaultValue(null)]
    [Description($"Path of folder to place fully merged certificates.\n" +
        $"Only used when {nameof(LocalKeys)} is set.")]
    [Aliases("dir")]
    public string? DestinationFolder { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether to use local keys for the merge operation instead of Azure Key Vault. 
    /// </summary>
    [DefaultValue(false)]
    [Description($"When set, uses local keys for the merge operation instead of Azure Key Vault.\n" +
        $"Private keys will be searched used from {nameof(SourceStoreLocation)} / {nameof(SourceStoreName)}.\n" +
        $"Fulfilled private certificates will be placed in {nameof(SourceStoreLocation)} / {nameof(DestinationStoreName)}.\n" +
        $"{nameof(DestinationFolder)} can also be set to save merged certificates as .pfx files.")]
    [Aliases("lk")]
    public bool? LocalKeys { get; set; }

    private static readonly object DirLock = new();

    internal override async Task<List<Task<ICertificateOperationResult>>> RunCommandAsync()
    {
        // Ensure we have been provided public keys to merge
        DirectoryInfo publicKeyDirInfo = new(PublicKeys!);
        if (!publicKeyDirInfo.Exists) { throw new DirectoryNotFoundException($"Public key directory \"{PublicKeys}\" does not exist."); }
        FileInfo[] publicKeyFileInfos = [.. publicKeyDirInfo.GetFiles("*", SearchOption.AllDirectories).Where(info => info.Extension == ".cer")];
        if (publicKeyFileInfos.Length == 0) { throw new FileNotFoundException($"No public key files found in \"{PublicKeys}\"."); }

        List<Task<ICertificateOperationResult>> tasks = [];

        if (LocalKeys.HasValue && LocalKeys.Value)
        {
            ArgumentException.ThrowIfNullOrEmpty(SourceStoreName, nameof(SourceStoreName));
            ArgumentException.ThrowIfNullOrEmpty(DestinationStoreName, nameof(DestinationStoreName));

            // ArgumentNullException.ThrowIfNull() doesn't like it when you pass in nullable structs
            StoreLocation location = SourceStoreLocation ?? throw new ArgumentNullException(nameof(SourceStoreLocation));
            ICertificateFileAndStoreWrapper storeWrapper = X509StoreWrapper ?? new CertificateFileAndStoreWrapper();
            X509Certificate2Collection privateCerts =
                storeWrapper.GetCertificateCollectionFromStore(SourceStoreName, location) ??
                throw new CryptographicException($"Failed to import certificates from {location} / {SourceStoreName}.");

            foreach (FileInfo pub in publicKeyFileInfos)
            {
                Logger?.LogInformation("Saving certificates to Certificate Enrollment Requests store");
                tasks.Add(MergeWithLocalStoreAsync(pub, privateCerts));
            }
        }
        else
        {
            if (AzureKeyVault is null)
            {
                throw new ArgumentException("Please specify a merge destination.");
            }

            AzureClient ??= new(AzureKeyVault, Credential, ClientOptions);

            foreach (FileInfo pub in publicKeyFileInfos)
            {
                tasks.Add(MergeWithAkvAsync(pub, AzureClient));
            }
        }

        await Task.WhenAll(tasks).ConfigureAwait(false);
        return tasks;
    }

    private static async Task<ICertificateOperationResult> MergeWithAkvAsync(FileInfo publicKeyFile, CertificateClient client)
    {
        KeyVaultCertificateOperationResult result =
            new(CertificateOperationType.Merge, publicKeyFile.Name, client.VaultUri)
            {
                Success = false
            };

        try
        {
            var name = Path.GetFileNameWithoutExtension(publicKeyFile.Name);
            byte[] publicKeyBytes = await File.ReadAllBytesAsync(publicKeyFile.FullName).ConfigureAwait(false);

            List<Task> mergeTasks = [];

            if (client is not null)
            {
                MergeCertificateOptions mergeOptions = new(name, [publicKeyBytes]);
                var response = await client.MergeCertificateAsync(mergeOptions).ConfigureAwait(false);
                result.Response = response.GetRawResponse();
                result.Success = !result.Response.IsError;
            }

        }
        catch (Exception e)
        {
            result.Exception = e;
            result.Success = false;
        }

        return result;
    }

    private async Task<ICertificateOperationResult> MergeWithLocalStoreAsync(
        FileInfo publicKeyFile,
        X509Certificate2Collection certCollection)
    {
        CertificateOperationResult result =
            new(CertificateOperationType.Merge, publicKeyFile.Name)
            {
                Success = false
            };

        try
        {
            string name = Path.GetFileNameWithoutExtension(publicKeyFile.Name);
            byte[] publicKeyBytes = await File.ReadAllBytesAsync(publicKeyFile.FullName).ConfigureAwait(false);

            using X509Certificate2 signedPubCert = X509CertificateLoader.LoadCertificateFromFile(publicKeyFile.FullName);

            // Ensure that the public key of the signed certificate matches the public key of the private key
            using X509Certificate2? privateCert =
                certCollection.FirstOrDefault(
                    priv => priv.GetPublicKeyString().EqualsIgnoreCase(signedPubCert.GetPublicKeyString())) ??
                throw new CryptographicException("Failed to find matching certificate in local collection.");

            // Merges the signed public certificates with the private key to create a new certificate
            using X509Certificate2 mergedCert = CertificateRequestHelper.Merge(signedPubCert, privateCert);

            // Ensure our merged certificate is exportable
            byte[] mergedCertBytes = mergedCert.Export(X509ContentType.Pfx);
            string friendlyName = privateCert.FriendlyName ?? name;
            X509KeyStorageFlags keyStorageFlags = X509KeyStorageFlags.Exportable | X509KeyStorageFlags.PersistKeySet |
                (SourceStoreLocation == StoreLocation.LocalMachine ? X509KeyStorageFlags.MachineKeySet : X509KeyStorageFlags.UserKeySet);

            X509Certificate2 exportableMergedCert = X509CertificateLoader.LoadPkcs12(
                mergedCertBytes,
                string.Empty,
                keyStorageFlags,
                new Pkcs12LoaderLimits()
                {
                    PreserveCertificateAlias = true
                });

            exportableMergedCert.FriendlyName = friendlyName;

            Logger?.LogInformation($"Saving merged certificate to {DestinationStoreName}");
            ICertificateFileAndStoreWrapper storeWrapper = X509StoreWrapper ?? new CertificateFileAndStoreWrapper();
            storeWrapper.InstallCertificates([exportableMergedCert], DestinationStoreName, SourceStoreLocation ?? StoreLocation.CurrentUser);

            if (!string.IsNullOrWhiteSpace(DestinationFolder))
            {
                await SaveAsPfxFileAsync(mergedCertBytes, name).ConfigureAwait(false);
            }

            result.Success = true;
        }
        catch (Exception e)
        {
            result.Exception = e;
            result.Success = false;
        }

        return result;
    }

    private async Task SaveAsPfxFileAsync(byte[] certBytes, string name)
    {
        if (!Directory.Exists(DestinationFolder))
        {
            lock (DirLock)
            {
                if (!Directory.Exists(DestinationFolder))
                {
                    Directory.CreateDirectory(DestinationFolder);
                }
            }
        }

        Logger?.LogInformation($"Setting up certificate output folder at \"{DestinationFolder}\"");
        Directory.CreateDirectory(DestinationFolder);
        // Save the merged certificate to the output folder
        await File.WriteAllBytesAsync(Path.Combine(DestinationFolder, $"{name}.pfx"), certBytes).ConfigureAwait(false);
    }
}