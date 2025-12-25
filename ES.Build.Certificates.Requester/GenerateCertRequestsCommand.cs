// <copyright file="GenerateCertRequestsCommand.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

// Ignore Spelling: Eku cred


using System.Security.Cryptography;

namespace ES.Build.Certificates.Requester;

using System.Collections.Concurrent;
using System.ComponentModel;
using System.Linq;
using System.Security.Cryptography.X509Certificates;
using System.Text.RegularExpressions;
using Azure.Security.KeyVault.Certificates;
using ES.Build.Certificates;
using ES.Build.Certificates.Exceptions;
using ES.Build.Certificates.Interfaces;
using ES.Build.Certificates.Operations;
using ES.Build.Signing.Data;
using ES.Build.Signing.Data.Enums;
using Microsoft.Internal.Windows.Tools.Build.Utilities;
using Pkita.Gateway.Client.Model.Certificate;
using static ES.Build.Certificates.Command.AppSettings;

using CertificateInfo = ES.Build.Signing.Data.DataModels.CertificateInfo;

/// <summary>
/// Command line options to create Windows test certificates.
/// </summary>
[Description(
    "Generates PKCS#10 Certificate requests for Windows test certificates. " +
    "Key pairs are stored in Azure Key Vault and/or local request store")]
[VerbName("generate")]
[SupportSpaceAsOptionValueSeparator]
public sealed class GenerateCertRequestsCommand : CommandBase
{
    /// <summary>
    /// Required empty constructor for OptionsParser.
    /// </summary>
    public GenerateCertRequestsCommand()
    {
    }

    /// <summary>
    /// Constructor for testing purposes.
    /// </summary>
    /// <param name="client">Optional Azure Key Vault certificate client.</param>
    /// <param name="storeWrapper">Optional certificate store wrapper.</param>
    /// <param name="certificateRequestSubmitter">Optional certificate request submitter for CA submissions.</param>
    internal GenerateCertRequestsCommand(
        CertificateClient? client = null,
        ICertificateFileAndStoreWrapper? storeWrapper = null,
        ICertificateRequestSubmitter? certificateRequestSubmitter = null)
    {
        AzureClient = client;
        X509StoreWrapper = storeWrapper;
        CertificateRequestSubmitter = certificateRequestSubmitter;
    }

    /// <summary>
    /// Gets or sets certificate info folder path.
    /// </summary>
    [DefaultValue(ResourceConstants.CertificateInfoFolderPath)]
    [Description("Optional: Gets the certificate info folder override, defaults to embedded resource folder")]
    [Aliases("c", "certs")]
    public string? CertificateInfoFolderPath { get; set; }

    /// <summary>
    /// Deletes pending Azure certificate operations and allows a new certificate of the same name to be uploaded.
    /// </summary>
    [DefaultValue(false)]
    [Description("Optional: Deletes pending Azure certificate operation and allows a new certificate of the same name to be uploaded.")]
    [Aliases("clobber")]
    public bool ClobberExistingOperation { get; set; }

    /// <summary>
    /// String data to embed into the certificate as part of the Netscape Comments Extension (2.16.840.1.113730.1.13).
    /// </summary>
    [DefaultValue("")]
    [Description("Optional: String data to embed into the certificate using the Netscape Comments Extension (2.16.840.1.113730.1.13).")]
    [Aliases("comment")]
    public string? EmbeddedComments { get; set; }

    /// <summary>
    /// EKU Values file path.
    /// </summary>
    [DefaultValue(ResourceConstants.EkuValuesFilePath)]
    [Description("Optional: File to lookup EKU value data, defaults to embedded resource Scenarios.EkuValues.xml")]
    [Aliases("eku")]
    public string? EkuValuesFilePath { get; set; }

    /// <summary>
    /// Installs the certificates to Current User\Certificate Enrollment Requests".
    /// </summary>
    [DefaultValue(false)]
    [Description("Optional: Installs the certificates to \"Current User\\Certificate Enrollment Requests\"")]
    [Aliases("install")]
    public bool InstallToRequestStore { get; set; }

    /// <summary>
    /// Folder where the request files will be located
    /// </summary>
    [Description("The folder where the request files will be located.")]
    [Aliases("reqs")]
    public string? RequestFolder { get; set; }

    private AlgorithmType? AlgorithmTypeOverride { get; set; }
    private Task<List<CertificateProperties>>? CertificatePropertiesTask { get; set; }

    /// <summary>
    /// Dictionary to hold signed PKCS#10 requests and their corresponding certificate information.
    /// </summary>
    private ConcurrentDictionary<string, CertificateInfo> SignedPkcs10Map { get; } = new();

    private static string CertificateRequestFileExt { get; } = ".req";
    private static string TemplatePrefix { get; } = "WindowsBuildSigning";

    private static readonly object DirLock = new();

    internal override async Task<List<Task<ICertificateOperationResult>>> RunCommandAsync()
    {
        // Session ID for the current batch of certificates.
        // This will be burned into the cert as part of the comments extension.
        // Will also be included as a tag in the AKV.
        string batchGuid = SessionId.ToString();

        KVP[] additionalTags = [new KVP("BatchGuid", batchGuid)];

        SetupRequestFilesDirectory(RequestFolder!);

        // Load in certificate info based on the provided EKU and certificate info files
        EkuValueProvider ekuValueProvider = new(EkuValuesFilePath);
        CertificateInfoProvider certInfoProvider = new(ekuValueProvider, CertificateInfoFolderPath!);
        List<CertificateInfo> certInfos = certInfoProvider.GetAllCertificateInfos();
        CertificateInfo[] filteredCertInfos = [.. certInfos.Where(info =>
            info.TestCertificateDetails?.UpdateMethod != UpdateMethod.Manual &&
            Regex.IsMatch(info.Name ?? string.Empty, CertificateNameFilter!, RegexOptions.IgnoreCase))];

        // Validate that we have certificates to generate
        if (filteredCertInfos.IsNullOrEmpty())
        {
            string msg =
                "No certificates to generate. Please check EKU and CertificateInfo folder.\n" +
                $"CertificateInfo Folder: \"{CertificateInfoFolderPath}\"\n" +
                $"EKU File: \"{EkuValuesFilePath}\"";

            Logger?.LogError(msg);
            throw new ArgumentException("No certificates were generated.");
        }

        // Since we know we will need to contact Azure Key Vault, we can initialize the client here.
        // We will also kick off the task to get the certificate properties from Azure Key Vault.
        if (AzureKeyVault is not null)
        {
            // TODO: Ask for AKV support or implement AKV secret workaround:
            // MLDsa certificates are not supported in Azure Key Vault, so only allow local key storage for now.
            // This is a temporary limitation until either AKV supports MLDsa officially, or we implement a temporary workaround
            // to use secrets for MLDsa certificates. The latter is not ideal, as it would require merging private keys
            // locally instead of using the native AKV functionality.
            if (filteredCertInfos.Any(c => c.AlgorithmType is
                AlgorithmType.MLDsa44 or
                AlgorithmType.MLDsa65 or
                AlgorithmType.MLDsa87))
            {
                ArgumentException e = new(
                    "MLDsa certificates are not supported in Azure Key Vault. " +
                    "Please use local key storage or exlcude MLDsa certificates from your request.");
            }

            AzureClient ??= new(AzureKeyVault, Credential, ClientOptions);
            CertificatePropertiesTask = KeyVaultCertificateHelper.GetCertificatePropertiesAsync(AzureClient);
        }

        // Asynchronously handle each certificate request operation
        List<Task<ICertificateOperationResult>> CertificateTasks = [];
        foreach (CertificateInfo certInfo in filteredCertInfos)
        {
            CertificateTasks.Add(StartRequestOperationAsync(certInfo, additionalTags: additionalTags));
        }

        // Await all certificate tasks. No need to throw exceptions here, as we will process the results in the next block
        await Task.WhenAll(CertificateTasks).ConfigureAwait(false);

        // Submit certificate requests to PKITA if configured
        if (SubmitToCA)
        {
            Logger?.LogInformation("Submitting certificate requests to CA provider.");
            ArgumentNullException.ThrowIfNull(CertificateRequestSubmitter);

            List<ICertificateOperationResult> caResults =
                await CertificateRequestSubmitter.SubmitCertificateRequestsAsync(
                    SignedPkcs10Map,
                    batchGuid.ToString(),
                    Logger).ConfigureAwait(false);

            // Add CA results to the overall certificate tasks list
            CertificateTasks.AddRange(caResults.Select(Task.FromResult));
        }

        return CertificateTasks;
    }

    /// <summary>
    /// Creates the directory to save the request files. If already exists, deletes and recreates.
    /// </summary>
    /// <param name="reqFilesDirectory">Path to directory where request files will be saved.</param>
    /// <param name="logger">Logger to write events to</param>
    /// <exception cref="CertificateRequestFolderException">Can be thrown when certInfo or rsa is null</exception>
    internal void SetupRequestFilesDirectory(string reqFilesDirectory, ILogger? logger = null)
    {
        try
        {
            Logger?.LogInformation($"Setting up certificate request folder at \"{reqFilesDirectory}\"");
            if (Directory.Exists(reqFilesDirectory))
            {
                Directory.Delete(reqFilesDirectory);
            }

            Directory.CreateDirectory(Path.Combine(reqFilesDirectory, AlgorithmType.Ecc.ToString()));
            Directory.CreateDirectory(Path.Combine(reqFilesDirectory, "RSA"));
        }
        catch (Exception e)
        {
            string msg = $"{nameof(SetupRequestFilesDirectory)}: Failed to setup request directory. {e}";
            logger?.LogError(e, msg);

            throw new CertificateRequestFolderException(msg, e);
        }
    }

    private async Task<ICertificateOperationResult> StartRequestOperationAsync(
        CertificateInfo certInfo,
        KVP[]? additionalTags = null)
    {
        CertificateOperationResult result = new(CertificateOperationType.Generate, certInfo.Name ?? string.Empty)
        {
            Success = false
        };

        try
        {
            // If the template name is not specified, we will add one.
            if (string.IsNullOrWhiteSpace(certInfo.TemplateName))
            {
                certInfo.TemplateName = TemplatePrefix + certInfo.Name;
            }

            // Generate the certificate requests, adding batch info to each request.
            // This is a CPU bound operation, so we want to use Task.Run to offload it to a background thread.
            // https://learn.microsoft.com/en-us/dotnet/csharp/asynchronous-programming/async-scenarios#recognize-cpu-bound-and-io-bound-work
            string embeddedComments = EmbeddedComments;
            ICertificateRequestSubmission sub = await Task.Run(() => CertificateRequestHelper.GenerateCertificateSubmission(certInfo, embeddedComments, Logger)).ConfigureAwait(false);

            // Unfortunately the concepts of algorithm type and key type are conflated in AlgorithmType, where all "SHA" algorithm types are considered RSA.
            string baseAlgoType = sub.SourceCertInfo.AlgorithmType.ToString(); 
            string algorithmTypeFolderName = baseAlgoType.Contains("sha", StringComparison.InvariantCultureIgnoreCase) ? "RSA" : baseAlgoType;

            // Write the certificate request to a file
            string dir = Path.Combine(
               RequestFolder!,
               algorithmTypeFolderName,
               certInfo.HashAlgorithm.ToString());

            if (!Directory.Exists(dir))
            {
                lock (DirLock)
                {
                    if (!Directory.Exists(dir))
                    {
                        Directory.CreateDirectory(dir);
                    }
                }
            }

            string reqFilePath =
                Path.Combine(dir,
                    $"{sub.SourceCertInfo.Name}{CertificateRequestFileExt}");

            List<Task> tasks = [];

            // Start the task to write the certificate request to a file
            string csrContent = sub.Request.CreateSigningRequestPem();
            Task reqFileTask = File.WriteAllTextAsync(
                reqFilePath,
                csrContent);

            tasks.Add(reqFileTask);

            // Add the signed CSR content and its corresponding certificate info to the map
            // This can be used later for submission to PKITA or other CA services
            SignedPkcs10Map.TryAdd(csrContent, sub.SourceCertInfo);

            // Start the task to stage the pending certificate in Azure Key Vault
            Task<ICertificateOperationResult> certTask = StagePendingCertAsync(sub, additionalTags);

            tasks.Add(certTask);

            // Await return of all tasks
            await Task.WhenAll(tasks).ConfigureAwait(false);
            await reqFileTask.ConfigureAwait(false);
            return await certTask.ConfigureAwait(false);
        }
        catch (Exception e)
        {
            result.Success = false;
            result.Exception = e;
            return result;
        }
    }

    private async Task<ICertificateOperationResult> StagePendingCertAsync(
        ICertificateRequestSubmission reqSubmission,
        KVP[]? additionalTags = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reqSubmission.SourceCertInfo.Name,
            $"{nameof(CertificateInfo)} must have a name");

        string name = reqSubmission.SourceCertInfo.Name;

        X509Certificate2 selfSigned = reqSubmission.Request.CreateSelfSigned(DateTimeOffset.UtcNow, DateTimeOffset.UtcNow.AddYears(1));

        // Apply the friendly name suffix to the certificate
        selfSigned.FriendlyName =
            $"{reqSubmission.SourceCertInfo.Name}" + (string.IsNullOrWhiteSpace(FriendlyNameSuffix)
                ? string.Empty
                : $"-{FriendlyNameSuffix}");


        Task<KeyVaultCertificateOperationResult>? azureTask = null;
        if (AzureClient is not null)
        {
            azureTask =
                KeyVaultCertificateHelper.StagePendingKeyVaultCertAsync(
                    name,
                    selfSigned,
                    AzureClient,
                    CertificatePropertiesTask,
                    additionalTags,
                    ClobberExistingOperation,
                    Logger);
        }

        if (InstallToRequestStore)
        {
            SaveToRequestStore(selfSigned);
        }

        return azureTask is not null
            ? await azureTask.ConfigureAwait(false)
            : new CertificateOperationResult(CertificateOperationType.Generate, name)
            {
                Success = true
            };
    }

    private void SaveToRequestStore(X509Certificate2 cert)
    {
        Logger?.LogInformation("Saving certificates to Certificate Enrollment Requests store");
        ICertificateFileAndStoreWrapper storeWrapper = X509StoreWrapper ?? new CertificateFileAndStoreWrapper();
        storeWrapper.InstallCertificates([cert], CertEnrollReqStore, StoreLocation.CurrentUser);
    }
}