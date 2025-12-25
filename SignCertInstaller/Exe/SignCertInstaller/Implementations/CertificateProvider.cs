// <copyright file="CertificateProvider.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.SignCertInstaller.Implementations;

using System.Collections.Generic;
using Azure;

/// <summary>
/// A class for getting certificates from Azure Key Vault
/// </summary>
internal sealed class CertificateProvider : ICertificateProvider
{
    private static int FailedVaultCount = 0;
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(60);
    private ISCILogger Log { get; }
    private ITelemetryContext TelemetryContext { get; }
    private IKeyVaultClientFactory KeyVaultClientFactory { get; }

    private Dictionary<Uri, (ReturnCode, string)> ResponseErrorsByUri = [];

    /// <summary>
    /// Initializes a new instance of the <see cref="CertificateProvider"/> class.
    /// </summary>
    public CertificateProvider(
        AuthenticationSettings? authenticationSettings,
        PolicyNames? names = null,
        IClientFactory? clientFactory = null,
        ISCILogger? logger = null,
        ITelemetryContext? telemetryContext = null)
    {
        names ??= PollyPolicies.DefaultPolicyNames;
        clientFactory ??= new ClientFactory(appSettings: null, logger, telemetryContext);
        KeyVaultClientFactory = clientFactory.GetKeyVaultClientFactory(authenticationSettings, names);

        TelemetryContext = telemetryContext ?? Telemetry.TelemetryContext.Instance;
        Log = logger ?? SCILogger.Instance;
    }

    /// <summary>
    /// Gets the certificates from the first available vault in a redundant set of key vaults.
    /// </summary>
    /// <param name="vaultURLs">A set of one or more redundant key vaults to get certificates from.</param>
    /// <returns>The certificates from the first vault successfully accessed as KeyVaultSecret objects</returns>
    public async Task<KeyVaultSecretsResponse> DownloadCertificatesByVaultSetAsync(Uri[] vaultURLs, Uri? preferredKeyVaultUri)
    {
        // validate inputs before taking action
        foreach (Uri vaultURL in vaultURLs)
        {
            if (vaultURL.IsWellFormedOriginalString() is false)
            {
                throw new ArgumentException("The vault URL is not a valid URI", nameof(vaultURLs));
            }
        }

        if (preferredKeyVaultUri is not null && preferredKeyVaultUri.IsWellFormedOriginalString() is false)
        {
            throw new ArgumentException("The vault URL is not a valid URI", nameof(preferredKeyVaultUri));
        }

        using var w = TelemetryContext.WatchMethod(
        [
            new KVP("VaultUrls", JsonConvert.SerializeObject(vaultURLs))
        ]);

        // order the key vaults randomly, but with a preferred key vault first if it is in the list
        Queue<Uri>? keyVaultQueue = null;
        if (preferredKeyVaultUri is not null)
        {
            if (vaultURLs.Contains(preferredKeyVaultUri))
            {
                // default ordering is ascending so returning 0, puts it first
                keyVaultQueue = new(vaultURLs.OrderBy(x => x.Equals(preferredKeyVaultUri) ? 0 : 1));
            }
        }

        // if the preferred key vault was not in the list, or if there was no preferred key vault, order randomly
        if (keyVaultQueue is null)
        {
            keyVaultQueue = new(vaultURLs.OrderBy(x => Random.Shared.Next()));
        }

        List<Exception> exceptions = [];

        // no key vaults, nothing to do
        if (keyVaultQueue.Count == 0)
        {
            return new();
        }

        while (keyVaultQueue.Count > 0)
        {
            Uri vaultURL = keyVaultQueue.Dequeue();

            TelemetryContext.Info("Getting certificates from KeyVault",
            [
                new KVP("KeyVaultUrl", vaultURL.ToString())
            ]);
            Log.Verbose($"⬇️ Getting certificates from KeyVault '{vaultURL}'");

            try
            {
                using CancellationTokenSource cancelTokenSource = new(Timeout);
                KeyVaultSecretsResponse secrets = await DownloadCertificatesByVaultAsync(vaultURL, () => Task.CompletedTask, cancelTokenSource.Token).ConfigureAwait(false);

                return secrets;
            }
            catch (OperationCanceledException e)
            {
                TelemetryContext.Warning("Timed out getting certificates from Vault", e,
                [
                    new KVP(nameof(vaultURL), vaultURL.ToString())
                ]);

                Log.Write($"🛑 Timed out getting certificates from Vault: '{vaultURL}'");

                exceptions.Add(e);
            }
#pragma warning disable CA1031 // Do not catch general exception types
            catch (Exception e)
            {
                TelemetryContext.Warning("Failed getting certificates from Vault", e,
                [
                    new KVP(nameof(vaultURL), vaultURL.ToString())
                ]);

                Log.Error($"🛑 Experienced error '{e.GetType()}' with message '{e.Message}' while getting certificates from vault '{vaultURL}'");

                exceptions.Add(e);
            }
#pragma warning restore CA1031 // Do not catch general exception types
        }

        SignCertInstallerException ex = new("Exhausted all vaults attempting to load certificates.", new AggregateException(exceptions));
        TelemetryContext.Failed("Failed getting certificates from all Vaults", ex,
        [
            new KVP("VaultUrls", JsonConvert.SerializeObject(vaultURLs))
        ]);

        throw ex;
    }

    /// <summary>
    /// Gets all available certificates from the specified vault.
    /// </summary>
    /// <param name="vaultURL">The URL of the key vault to get certificates from.</param>
    /// <param name="cancelToken">A cancellation token specifying when the attempt should time out</param>
    /// <returns>The certificates as KeyVaultSecret objects</returns>
    public async Task<KeyVaultSecretsResponse> DownloadCertificatesByVaultAsync(
        Uri vaultURL,
        Func<Task> afterSecretListCallback,
        CancellationToken cancelToken)
    {
        // validate inputs before taking action
        if (Uri.IsWellFormedUriString(vaultURL.ToString(), UriKind.Absolute) == false)
        {
            throw new ArgumentException("The vault URL is not a valid URI", nameof(vaultURL));
        }

        using var w = TelemetryContext.WatchMethod(
        [
            new KVP("VaultUrl", JsonConvert.SerializeObject(vaultURL))
        ]);

        List<SecretProperties>? allSecrets = null;
        Uri? currentSecret = null;
        try
        {
            SecretClient keyVaultClient = KeyVaultClientFactory.GetClient(vaultURL);

            allSecrets = await GetCertificatesListByVaultAsync(vaultURL, null, keyVaultClient, cancelToken).ConfigureAwait(false);

            IEnumerable<SecretProperties> secretsToDownload = allSecrets
                .Where(s => s.Enabled == true);

            int disabledCount = allSecrets.Count - secretsToDownload.Count();

            //TODO: Once we are set up to not have to use thumbprints for comparison, switch this method to return SecretItems instead of KeyVaultSecrets.
            //TODO: The comparison happens in X509Wrapper and we can hold off on downloading the cert until the comparison is done.
            //TODO: In theory this decision could be gated now on MatchCriteria but that would be more work.
            List<Task<KeyVaultSecret>> tasks = secretsToDownload
                .AsParallel()
                .Select(x =>
                    Task.Run(async () =>
                    {
                        currentSecret = x.Id;
                        Response<KeyVaultSecret> response = await keyVaultClient
                            .GetSecretAsync(x.Name, cancellationToken: cancelToken)
                            .ConfigureAwait(false);
                        return response.Value;
                    })
                )
                .ToList();

            KeyVaultSecret[] secrets = await Task.WhenAll(tasks).ConfigureAwait(false);

            TelemetryContext.Info("Certificates Retrieved", metrics:
            [
                new MVP("Certificates Retrieved Count", secrets.Length),
                new MVP("Certificates Disabled Count", disabledCount)
            ]);
            Log.Verbose($"ℹ️ {secrets.Length} certificates retrieved.");
            Log.Verbose($"ℹ️ {disabledCount} certificates disabled.");
            Log.Verbose($"✅ Successfully retrieved all certificates from KeyVault '{vaultURL}'");

            return new()
            {
                KeyVault = vaultURL,
                Secrets = secrets
            };
        }
        catch (Exception e)
        {
            if (e is RequestFailedException rfe)
            {
                Uri targetUri = currentSecret ?? vaultURL;
                (ReturnCode rc, string message) = ParseRequestFailedException(rfe, targetUri);
                ResponseErrorsByUri.Add(targetUri, (rc, message));
                TelemetryContext.Warning(message, e,
                [
                    new KVP("secretID", targetUri.ToString())
                ]);
            }
            else if (allSecrets is null)
            {
                TelemetryContext.Warning("Failed to list certificates in Vault", e,
                [
                    new KVP(nameof(vaultURL), vaultURL.ToString())
                ]);

                Interlocked.Increment(ref FailedVaultCount);
            }
            else
            {
                TelemetryContext.Warning("Failed getting certificates from Vault", e,
                [
                    new KVP(nameof(vaultURL), vaultURL.ToString())
                ]);
            }

            throw;
        }
    }

    /// <summary>
    /// Gets the response errors from the last attempt to get certificates from key vault.
    /// </summary>
    /// <returns></returns>
    public Dictionary<Uri, (ReturnCode, string)> GetResponseErrors()
    {
        return ResponseErrorsByUri;
    }

    /// <summary>
    /// Gets all available certificates from the specified vault.
    /// </summary>
    /// <param name="vaultURL">The URL of the key vault to get certificates from.</param>
    /// <param name="secretsToFind">Specifications for which secrets to get from the key vault</param>
    /// <param name="cancelToken">A cancellation token specifying when the attempt should time out</param>
    /// <returns>The certificates as KeyVaultSecret objects</returns>
    public async Task<List<SecretProperties>> GetCertificatesListByVaultAsync(
        Uri vaultURL,
        List<SecretSpecification>? secretsToFind,
        SecretClient? keyVaultClient,
        CancellationToken cancelToken)
    {
        // validate inputs before taking action
        if (Uri.IsWellFormedUriString(vaultURL.ToString(), UriKind.Absolute) == false)
        {
            throw new ArgumentException("The vault URL is not a valid URI", nameof(vaultURL));
        }

        using var w = TelemetryContext.WatchMethod(
        [
            new KVP("VaultUrl", JsonConvert.SerializeObject(vaultURL))
        ]);
        try
        {
            keyVaultClient ??= KeyVaultClientFactory.GetClient(vaultURL);

            List<SecretProperties> secretProperties = [];
            await foreach (SecretProperties properties in keyVaultClient.GetPropertiesOfSecretsAsync(cancelToken))
            {
                secretProperties.Add(properties);
            }

            TelemetryContext.Info("Certificates Found", metrics:
            [
                new MVP("Certificates Found Count", secretProperties.Count)
            ]);
            Log.Verbose($"ℹ️ {secretProperties.Count} certificates found in vault. Retrieving...");

            // If we have a specific set of secrets to find, filter the list. Otherwise grab them all.
            return (secretsToFind == null) ? secretProperties :
                secretProperties.Join(secretsToFind, a => a.Name, b => b.Name, (a, b) => a).ToList();
        }
        catch (Exception e)
        {
            TelemetryContext.Warning("Failed listing certificates from Vault", e,
            [
                new KVP(nameof(vaultURL), vaultURL.ToString())
            ]);
            throw;
        }
    }

    internal static (ReturnCode rc, string message) ParseRequestFailedException(RequestFailedException rfe, Uri targetUri)
    {
        return rfe.Status switch
        {
            401 => (ReturnCode.NoAuthToken, $"Unauthorized getting secrets from Vault: {targetUri}"),
            403 => (ReturnCode.Forbidden, $"Forbidden getting secret from Vault: {targetUri}"),
            404 => (ReturnCode.SecretMissingFromKeyVault, $"Secret missing from Vault: {targetUri}"),
            429 => (ReturnCode.TimedOut, $"Too many requests getting secrets from Vault: {targetUri}"),
            500 => (ReturnCode.KeyVaultsUnavailable, $"Internal Server Error getting secrets from Vault: {targetUri}"),
            _ => (ReturnCode.SecretDownloadFailure, $"Unknown return code getting secret from Vault: {targetUri}")
        };
    }

    public static ReturnCode SelectReturnCodeFromList(List<ReturnCode> returnCodes)
    {
        return
            returnCodes.All(r => r is ReturnCode.NoAuthToken) ? ReturnCode.NoAuthToken :
            returnCodes.All(r => r is ReturnCode.Forbidden or ReturnCode.NoAuthToken) ? ReturnCode.Forbidden :
            returnCodes.All(r => r is ReturnCode.TimedOut) ? ReturnCode.TimedOut :
            returnCodes.All(r => r is ReturnCode.KeyVaultsUnavailable) ? ReturnCode.KeyVaultsUnavailable :
            returnCodes.Any(r => r is ReturnCode.SecretMissingFromKeyVault) ? ReturnCode.SecretMissingFromKeyVault :
            returnCodes.Any(r => r is ReturnCode.SecretDownloadFailure) ? ReturnCode.SecretDownloadFailure :
            ReturnCode.SecretDownloadFailure;
    }

    /// <summary>
    /// Gets a specific certificate or secret from key vault.
    /// </summary>
    /// <param name="secretId">The secret ID</param>
    /// <param name="token">A cancellation token</param>
    /// <returns>The certificate or secret as a KeyVaultSecret object</returns>
    public async Task<KeyVaultSecretsResponse> GetSecretAsync(string secretId, CancellationToken token)
    {
        SecretProperties properties = new(new Uri(secretId));

        SecretClient keyVaultClient = KeyVaultClientFactory.GetClient(properties.VaultUri);
        Response<KeyVaultSecret> secret = await keyVaultClient.GetSecretAsync(properties.Name, cancellationToken: token)
            .ConfigureAwait(false);

        return new()
        {
            KeyVault = properties.VaultUri,
            Secrets = [secret.Value]
        };
    }
}