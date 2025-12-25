// <copyright file="SecretDownloader.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

// Ignore Spelling: Downloader

namespace ES.Build.Signing.SignCertInstaller.Implementations;

using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using ES.Build.Signing.SignCertInstaller.Extensions;
using ES.Build.Signing.SignCertInstaller.Library.Types;
using ES.Build.Signing.Utilities;
using global::Azure;

internal sealed class SecretDownloader : ISecretDownloader
{
    public AppSettings AppSettings { get; }

    private ICertificateProvider Provider { get; }
    private ITelemetryContext TelemetryContext { get; }
    private IFileWriter Writer { get; }
    private ISCILogger Log { get; }

    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(60);
    private List<KeyValuePair<Uri, ReturnCode>> StatusByVault = [];

    /// <summary>
    /// Initializes a new instance of the <see cref="SecretDownloader"/> class.
    /// </summary>
    public SecretDownloader(
        AuthenticationSettings? authenticationSettings,
        AppSettings? appSettings = null,
        IClientFactory? clientFactory = null,
        IFileWriter? writer = null,
        ISCILogger? logger = null,
        ITelemetryContext? telemetryContext = null)
    {
        AppSettings = appSettings ?? AppSettings.Instance;

        clientFactory ??= new ClientFactory(appSettings, logger, telemetryContext);
        Provider = clientFactory.GetCertificateProvider(authenticationSettings);
        Writer = writer ?? FileWriter.Instance;
        TelemetryContext = telemetryContext ?? Telemetry.TelemetryContext.Instance;
        Log = logger ?? SCILogger.Instance;
    }

    /// <summary>
    /// Downloads all of the secrets associated with the current scenario and writes them to file according to their specifications.
    /// </summary>
    /// <param name="scenario">The scenario to download for.</param>
    /// <returns>A return code indicating success or failure.</returns>
    public ReturnCode DownloadSecretsByScenario(AzureKeyVaultToFile scenario)
    {
        ArgumentNullException.ThrowIfNull(scenario, nameof(scenario));

        using var w = TelemetryContext.WatchMethod();

        // Get the secrets with backing certificates
        List<FileWriteSecretSpecification>? secretsLeftToFind = scenario.Secrets?.ToList();
        if (scenario.KeyVaultURLs != null && scenario.KeyVaultURLs.Count > 0)
        {
            secretsLeftToFind = DownloadSecretsByVaultSet(scenario.KeyVaultURLs, scenario.Secrets)
                .GetAwaiter().GetResult();

            // If we completely failed to download the expected secrets, there's no point in continuing.
            if (ExitCode != ReturnCode.Success)
            {
                return ExitCode;
            }

            // Get the secrets without backing certificates
            secretsLeftToFind = DownloadSecretsById(secretsLeftToFind);

            if (secretsLeftToFind.Count > 0)
            {
                string missingSecrets = string.Join(", ", secretsLeftToFind.Select(s => s.Name));
                string vaultUris = string.Join(", ", scenario.KeyVaultURLs.Select(u => u.AbsoluteUri));
                Log.Error($"🛑 Exhausted all vaults attempting to download secrets.");
                Log.Error($"🛑 Missing secrets: {missingSecrets}");
                Log.Error($"🛑 Vaults searched: {vaultUris}");
                TelemetryContext.Failed($"Some secrets could not be found or written to file.",
                [
                    new KVP("MissingSecrets", missingSecrets),
                    new KVP("VaultUrls", vaultUris)
                ]);
                return ReturnCode.Failure;
            }
        }
        else
        {
            // There were no key vaults to download from, the config must be bad
            return ReturnCode.BadRequestFile;
        }

        return ReturnCode.Success;
    }

    // The suggested ReturnCode based on the results of DownloadSecretsByVaultSet
    private ReturnCode ExitCode = ReturnCode.Success;

    /// <summary>
    /// Gets the secrets from the first available vault in a redundant set of key vaults.
    /// </summary>
    /// <param name="vaultURLs">A set of one or more redundant key vaults to get certificates from.</param>
    /// <param name="secretsToFind">The names of secrets to retrieve.</param>
    /// <returns>The certificates from the first vault successfully accessed as KeyVaultSecret objects</returns>
    public async Task<List<FileWriteSecretSpecification>> DownloadSecretsByVaultSet(
        List<Uri>? vaultURLs,
        List<FileWriteSecretSpecification>? secretsToFind)
    {
        ArgumentNullException.ThrowIfNull(vaultURLs, nameof(vaultURLs));
        ArgumentNullException.ThrowIfNull(secretsToFind, nameof(secretsToFind));

        List<FileWriteSecretSpecification> secretsLeftToFind = new(secretsToFind);

        using var w = TelemetryContext.WatchMethod(
        [
            new KVP("VaultUrls", JsonConvert.SerializeObject(vaultURLs))
        ]);

        Random random = new();
        Queue<Uri> keyVaultQueue = new(vaultURLs.OrderBy(x => random.Next()));

        do
        {
            Uri vaultURL = keyVaultQueue.Dequeue();

            TelemetryContext.Info($"Getting secrets from KeyVault",
            [
                new KVP("KeyVaultUrl", vaultURL.ToString())
            ]);
            Log.Verbose($"⬇️ Getting secrets from KeyVault '{vaultURL}'");

            try
            {
                secretsLeftToFind = await DownloadSecretsByVaultAsync(vaultURL, secretsLeftToFind).ConfigureAwait(false);
                StatusByVault.Add(new(vaultURL, ReturnCode.Success));
            }
            catch (RequestFailedException e)
            {
                ProcessDownloadError(vaultURL, "Could not connect to keyvault", e,
                    new KVP("Error Code", e.ErrorCode),
                    new KVP("Status", e.Status.ToString(CultureInfo.InvariantCulture)));
                StatusByVault.Add(new(vaultURL, ReturnCode.KeyVaultsUnavailable));
            }
            catch (OperationCanceledException e)
            {
                ProcessDownloadError(vaultURL, "Timed-out getting certificate list from Vault", e);
                StatusByVault.Add(new(vaultURL, ReturnCode.TimedOut));
            }
            catch (SignCertInstallerException e)    // This catches all of the exceptions from DownloadSecretByIdSetAsync
            {
                if (e.InnerException is not null and AggregateException ae)
                {
                    foreach (Exception ex in ae.Flatten().InnerExceptions)
                    {
                        switch (ex)
                        {
                            case OperationCanceledException oce:
                                ProcessDownloadError(vaultURL, "Timed-out getting secrets from Vault", oce);
                                StatusByVault.Add(new(vaultURL, ReturnCode.TimedOut));
                                break;

                            case RequestFailedException rfe:    // These are broken out in GetSecretByIdSetAsync, which sets ExitCode
                                ProcessDownloadError(vaultURL, "Could not connect to keyvault", rfe);
                                StatusByVault.Add(new(vaultURL, ExitCode));
                                break;

                            default:
                                break;
                        }
                    }
                }
            }
#pragma warning disable CA1031 // Do not catch general exception types
            catch (Exception e)
            {
                ProcessDownloadError(vaultURL, $"Experienced error '{e.GetType()}' with message '{e.Message}' while getting secrets from vault", e);

                StatusByVault.Add(new(vaultURL, ReturnCode.Failure));
            }

#pragma warning restore CA1031 // Do not catch general exception types
        }
        while (keyVaultQueue.Any() && secretsLeftToFind.Any());

        // Figure out what the exit code should be
        ExitCode =
            // At least one vault was successfully accessed and downloaded all secrets
            StatusByVault.Any(r => r.Value == ReturnCode.Success) && ExitCode == ReturnCode.Success ? ReturnCode.Success :

            // Every vault timed out
            StatusByVault.All(r => r.Value == ReturnCode.TimedOut) ? ReturnCode.TimedOut :

            // One or more vaults were inaccessible and the rest timed out
            StatusByVault.All(r => r.Value is ReturnCode.KeyVaultsUnavailable or ReturnCode.TimedOut) ? ReturnCode.KeyVaultsUnavailable :

            // Exit code was already set to something other than success, such as SecretDownloadFailure
            ExitCode != ReturnCode.Success ? ExitCode :

            // At least one vault timed out but none were inaccessible and no secrets were found
            StatusByVault.Any(r => r.Value == ReturnCode.TimedOut) && secretsLeftToFind.Count == vaultURLs.Count ? ReturnCode.TimedOut :

            // None of the previous conditions were met
            ReturnCode.Failure;

        return secretsLeftToFind;
    }

    /// <summary>
    /// Sends a warning to telemetry and logs an error to the console.
    /// </summary>
    /// <param name="vaultURL">The URL of the current key vault</param>
    /// <param name="errorText">The error text. '{vaultURL}' will be appended to the end.</param>
    /// <param name="e">The Exception.</param>
    /// <param name="keyValues">Any KVPs to add to telemetry other than vaultURL</param>
    private void ProcessDownloadError(Uri vaultURL, string errorText, Exception e, params KVP[]? keyValues)
    {
        KVP vaultPair = new("KeyVaultUrl", vaultURL.ToString());
        KVP[] errorData = keyValues is null ?
            [vaultPair] :
            Enumerable.Concat([vaultPair], keyValues).ToArray();

        TelemetryContext.Warning(errorText, e, errorData);
        Log.Error($"🛑 {errorText} '{vaultURL}'");
    }

    /// <summary>
    /// Downloads the specified secrets from the specified vault if present and writes them to file.
    /// </summary>
    /// <param name="vaultURL">The URL of the key vault to get secrets from.</param>
    /// <param name="secretsToFind">The specifications of which secrets to download and where to write them to.</param>
    /// <returns>'secretsToFind' with found secrets removed from the list.</returns>
    public async Task<List<FileWriteSecretSpecification>> DownloadSecretsByVaultAsync(
        Uri vaultURL,
        List<FileWriteSecretSpecification> secretsToFind)
    {
        using var w = TelemetryContext.WatchMethod(
        [
            new KVP("VaultUrl", JsonConvert.SerializeObject(vaultURL))
        ]);

        // Get the list of available certificates from the key vault
        using CancellationTokenSource cancelTokenSource = new(Timeout);
        List<SecretProperties> certPointers = await Provider
            .GetCertificatesListByVaultAsync(vaultURL, new(secretsToFind), null, cancelTokenSource.Token)
            .ConfigureAwait(false);

        // Match the items in the list to the secrets we are looking for, then download and install to file
        Dictionary<FileWriteSecretSpecification, Task> tasks = [];
        foreach (FileWriteSecretSpecification spec in secretsToFind.Where(s => !string.IsNullOrEmpty(s.Name)))
        {
            SecretProperties? pointer = certPointers.FirstOrDefault(p => p.Name.EqualsIgnoreCase(spec.Name));
            if (pointer is not null && spec?.FullPath is not null)
            {
                if (spec.Installable)
                {
                    tasks.Add(spec, DownloadSecretToFileAsync([pointer.Id.ToString()], spec, cancelTokenSource.Token));
                }
                else
                {
                    tasks.Add(spec, DownloadSecretValueToFileAsync([pointer.Id.ToString()], spec.FullPath, cancelTokenSource.Token));
                }
            }
        }

        await Task.WhenAll(tasks.Values).ConfigureAwait(false);

        List<FileWriteSecretSpecification> downloadedSecrets = tasks
            .Where(k => k.Value.IsCompletedSuccessfully).Select(k => k.Key)
            .ToList();

        TelemetryContext.Info("Secrets downloaded", [
            new KVP("VaultUrl", JsonConvert.SerializeObject(vaultURL))
        ],
        [
            new MVP("Secrets Written to File Count", downloadedSecrets.Count)
        ]);

        if (downloadedSecrets.Count != 0)
        {
            Log.Write($"✅ Successfully downloaded {downloadedSecrets.Count} secrets and saved to files.");
        }

        return secretsToFind.Except(downloadedSecrets).ToList();
    }

    /// <summary>
    /// Gets all those secrets that have specified ID values instead of backing certificates.
    /// </summary>
    /// <param name="secrets">A set of SecretSpecification objects.</param>
    /// <returns>The SecretSpecifications for any secrets that have still not been downloaded</returns>
    public List<FileWriteSecretSpecification> DownloadSecretsById(List<FileWriteSecretSpecification> secrets)
    {
        ArgumentNullException.ThrowIfNull(secrets, nameof(secrets));

        using var w = TelemetryContext.WatchMethod(
        [
            new KVP("SecretsCount", secrets.Count.ToString(CultureInfo.InvariantCulture))
        ]);

        List<FileWriteSecretSpecification> secretsLeftToFind = secrets;
        CancellationToken token = new();
        Dictionary<FileWriteSecretSpecification, Task> tasks = [];

        foreach (FileWriteSecretSpecification spec in secrets.Where(s => s.Ids?.Length > 0))
        {
            // Remove if existing secret if appropriate
            if (AppSettings.Action != CertAction.Install && RetryFileHelper.FileExists(spec.FullPath))
            {
                RetryFileHelper.DeleteFile(spec.FullPath, TelemetryContext.Warning);
                if (AppSettings.Action is not CertAction.Reinstall)
                {
                    secretsLeftToFind.Remove(spec);
                }
            }

            // Install unless this is a cleaning pass
            if (AppSettings.Action is CertAction.Install or CertAction.Reinstall)
            {
                if (spec.Ids?.Length > 0 && spec.FullPath is not null)
                {
                    if (spec.Installable)
                    {
                        tasks.Add(spec, DownloadSecretToFileAsync(spec.Ids, spec, token));
                    }
                    else
                    {
                        tasks.Add(spec, DownloadSecretValueToFileAsync(spec.Ids, spec.FullPath, token));
                    }
                }
            }
        }
        Task.WaitAll([.. tasks.Values]);
        List<FileWriteSecretSpecification> downloadedSecrets = tasks
            .Where(k => k.Value.IsCompletedSuccessfully)
            .Select(k => k.Key)
            .ToList();

        TelemetryContext.Info("Secrets downloaded", metrics:
        [
            new MVP("Secrets Written to File Count", downloadedSecrets.Count)
        ]);

        if (downloadedSecrets.Count != 0)
        {
            Log.Write($"✅ Successfully downloaded {downloadedSecrets.Count} secrets by id and saved to files.");
        }

        return secretsLeftToFind.Except(downloadedSecrets).ToList();
    }

    /// <summary>
    /// Downloads a secret value by a set of one or more IDs and writes it to a file.
    /// </summary>
    /// <param name="ids">The IDs for the secret to download.</param>   // Looks like this is just the names, not the IDs...
    /// <param name="filePath">The path to write to.</param>
    /// <param name="token">A cancellation token.</param>
    /// <returns>A Task representing the operation in process.</returns>
    public async Task DownloadSecretValueToFileAsync(string[] ids, string filePath, CancellationToken token)
    {
        KeyVaultSecretsResponse secret = await GetSecretByIdSetAsync(ids, token).ConfigureAwait(false);
        Writer.WriteSecretValueToFile(secret.Secrets[0], filePath);

        TelemetryContext.Verbose("Secret Written To File", [
            new KVP("SecretName", secret.Secrets[0].Name),
            new KVP("FilePath", filePath)
        ]);
    }

    /// <summary>
    /// Downloads a secret to .cer file by a set of one or more IDs
    /// </summary>
    /// <param name="names">The names for the secret to download.</param>
    /// <param name="fileWriteSecretSpecification">The specification</param>
    /// <param name="token">A cancellation token.</param>
    /// <returns>A Task representing the operation in process.</returns>
    public async Task DownloadSecretToFileAsync(string[] names, FileWriteSecretSpecification fileWriteSecretSpecification, CancellationToken token)
    {
        KeyVaultSecretsResponse secret = await GetSecretByIdSetAsync(names, token).ConfigureAwait(false);
        Writer.WriteSecretToFile(secret.Secrets[0], fileWriteSecretSpecification);

        TelemetryContext.Verbose("Secret Written To File", [
            new KVP("SecretName", secret.Secrets[0].Name),
            new KVP("FilePath", fileWriteSecretSpecification.FullPath)
        ]);
    }

    /// <summary>
    /// Gets a Secret with one of the specified IDs from key vault.
    /// </summary>
    /// <param name="ids">The IDs for the secret to download.</param>
    /// <param name="token">A cancellation token.</param>
    /// <returns>A Task representing the the operation in process.</returns>
    /// <exception cref="SignCertInstallerException">Thrown when the secret could not be downloaded with any of the supplied IDs.</exception>"
    public async Task<KeyVaultSecretsResponse> GetSecretByIdSetAsync(string[] ids, CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(ids, nameof(ids));

        Queue<string> idQueue = new(ids.OrderBy(x => new Random().Next()));
        //List<Exception> exceptions = new();
        List<KeyValuePair<string, Exception>> errorsByID = [];

        // Loop through the IDs until we find one that works or we run out of IDs.
        //
        do
        {
            string id = idQueue.Dequeue();
            try
            {
                return await Provider.GetSecretAsync(id, token).ConfigureAwait(false);
            }
#pragma warning disable CA1031 // Do not catch general exception types
            catch (Exception e)
            {
                errorsByID.Add(new KeyValuePair<string, Exception>(id, e));
            }
#pragma warning restore CA1031 // Do not catch general exception types
        }
        while (idQueue.Any());

        // Log all the errors and choose the most important return code to send back
        List<ReturnCode> returnCodes = [];
        foreach (var pair in errorsByID)
        {
            Uri secretID = new(pair.Key);
            string? vaultPath = secretID.AbsoluteUri.Substring(0, secretID.AbsoluteUri.IndexOf("/secrets/", StringComparison.InvariantCultureIgnoreCase));
            Uri vaultURL = new(vaultPath);
            Exception exception = pair.Value;
            if (exception is RequestFailedException rfe)
            {
                (ReturnCode rc, string message) = CertificateProvider.ParseRequestFailedException(rfe, secretID);
                ProcessDownloadError(secretID, message, rfe);
                returnCodes.Add(rc);
            }
            else
            {
                ProcessDownloadError(secretID, "Unknown return code getting secret from Vault", exception);
                returnCodes.Add(ReturnCode.SecretDownloadFailure);
            }
        }

        // Set the final return code
        ExitCode = CertificateProvider.SelectReturnCodeFromList(returnCodes);

        SignCertInstallerException ex = new($"Secret could not be downloaded with any of the supplied IDs.",
            new AggregateException(errorsByID.Select(k => k.Value)));
        TelemetryContext.FailedAndThrow(ex, [new("FirstID", ids[0])]);
        throw ex; // we don't actually get here as FailedAndThrow throws for us
    }
}