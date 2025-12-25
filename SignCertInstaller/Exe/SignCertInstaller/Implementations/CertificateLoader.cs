// <copyright file="CertificateLoader.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

// Ignore Spelling: admin

namespace ES.Build.Signing.SignCertInstaller.Implementations;

using System.ComponentModel;
using System.Threading;
using System.Globalization;
using System.Text.Json;
using Azure;
using ES.Build.Certificates;
using ES.Build.Signing.SignCertInstaller.Library.Types;
using ES.Build.Signing.Utilities;
using Microsoft.Internal.Windows.Tools.Auth.Types;

/// <summary>
/// A class for loading certificates onto the machine. It pulls certificates from a KeyVault and 
/// installs those into a certificate store defined in the <see cref="AzureKeyVaultToCertStore"/>.
/// </summary>
/// <remarks>
/// Inherited by <see cref="TestCertificateLoader"/>
/// </remarks>
internal class CertificateLoader : ICertificateLoader
{
    /// <summary>
    /// The KeyVaultSecret tag indicating the <see cref="CertificateType"/>
    /// </summary>
    public const string CertTypeTagKey = "CertificateType";

    /// <summary>
    /// The root store name is internally "Root" so nameof works here
    /// </summary>
    internal static (string StoreName, StoreLocation StoreLocation) RootStorePair =>
        (nameof(StoreName.Root), StoreLocation.LocalMachine);

    /// <summary>
    /// The intermediate store name is "CA" so we must use the exact string
    /// </summary>
    internal static (string StoreName, StoreLocation StoreLocation) IntermediateStorePair =>
        ("CA", StoreLocation.CurrentUser);

    /// <summary>
    /// The leaf store name varies by signing type, so only specify the store location.
    /// </summary>
    internal const StoreLocation LeafStoreLocation = StoreLocation.CurrentUser;

    /// <summary>
    /// Gets the Application Settings
    /// </summary>
    protected AppSettings AppSettings { get; }

    /// <summary>
    /// Gets ICertificateInstaller interface
    /// </summary>
    protected ICertificateInstaller CertificateInstaller { get; }

    /// <summary>
    /// Gets the Logger
    /// </summary>
    protected ISCILogger Log { get; }

    /// <summary>
    /// Gets the Telemetry source
    /// </summary>
    protected ITelemetryContext TelemetryContext { get; }

    private ICertificateProvider Provider { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="CertificateLoader"/> class.
    /// </summary>
    /// <param name="installer"></param>
    /// <param name="provider"></param>
    /// <param name="telemetryContext"></param>
    public CertificateLoader(
        AuthenticationSettings? authenticationSettings,
        AppSettings? appSettings = null,
        IAdminCheck? adminCheck = null,
        ICertificateFactory? certFactory = null,
        ICertificateInstaller? installer = null,
        IClientFactory? clientFactory = null,
        ISCILogger? logger = null,
        ITelemetryContext? telemetryContext = null)
    {
        AppSettings = appSettings ?? AppSettings.Instance;
        Log = logger ?? SCILogger.Instance;
        TelemetryContext = telemetryContext ?? Telemetry.TelemetryContext.Instance;

        certFactory ??= new CertificateFactory();
        CertificateInstaller = installer ?? new CertificateInstaller(appSettings, adminCheck, certFactory, logger, telemetryContext);

        clientFactory ??= new ClientFactory(appSettings, logger, telemetryContext);
        Provider = clientFactory.GetCertificateProvider(authenticationSettings);
    }

    /// <summary>
    /// Gets the certificates from file and installs them to the store.
    /// </summary>
    /// <param name="scenario">A scenario that defines the set of key vaults to install from</param>
    /// <returns>Return codes indicating success or failure</returns>
    public ScenarioReturnResult LoadCertificates(FileToCertStore scenario)
    {
        TelemetryContext.Verbose("Installing certificates from file");

        List<CertData> certInfos = new(scenario.Secrets.Count);

        foreach (FileWriteSecretSpecification secretSpecification in scenario.Secrets)
        {
            if (secretSpecification is not null)
            {
                string certInfoPath = Path.Combine(Environment.ExpandEnvironmentVariables(secretSpecification.RestorePath), $"{secretSpecification.Name}.certinfo");
                if (File.Exists(certInfoPath))
                {
                    // load the cert info
                    string json = File.ReadAllText(certInfoPath);
                    CertData certInfo = CertData.Deserialize(json);

                    // populate the certificate
                    CertificateInstaller.PopulateCertificateFromFileSystem(certInfo, secretSpecification);

                    certInfos.Add(certInfo);
                }
            }

        }

        return InstallCertificatesToCertStore(certInfos.ToArray(), scenario);
    }

    /// <summary>
    /// Generates and installs self-signed certificates to the store.
    /// </summary>
    /// <param name="scenario"></param>
    /// <returns><see cref="ScenarioReturnResult"/> representing the status of the scenario operation</returns>
    public ScenarioReturnResult LoadCertificates(SelfSignedToCertStore scenario)
    {
        ArgumentNullException.ThrowIfNull(scenario);
        ArgumentNullException.ThrowIfNull(scenario.CertificatesInfoDir);

        using var w = TelemetryContext.WatchMethod(
        [
            new KVP(nameof(scenario.CertificatesInfoDir), scenario.CertificatesInfoDir)
        ]);

        TelemetryContext.Verbose("Generating and installing self-signed certificates");

        CertificateGenerator generator = new(scenario, telemetryContext: TelemetryContext);
        List<CertData> certs = generator.GenerateCertificates(scenario.StoreName);
        ScenarioReturnResult result = InstallCertificatesToCertStore([.. certs], scenario);
        result.MetaData[ReturnResult.KEY_SOURCE] = scenario.CertificatesInfoDir!;

        return result;
    }

    /// <summary>
    /// Gets the certificates from a set of key vaults and installs them to the store.
    /// </summary>
    /// <param name="scenario">A scenario that defines the set of key vaults to install from</param>
    /// <param name="preferredKeyVaultUri">The preferred key vault will be used first.</param>
    /// <returns>Return codes indicating success or failure</returns>
    public async Task<ScenarioReturnResult> LoadCertificatesAsync(AzureKeyVaultToCertStore scenario, Uri? preferredKeyVaultUri)
    {
        // TODO Eventually: This pattern of nested actions, such as LoadCertificatesAsync handling cert download, filtering, and installation, is not ideal.
        // It is a violation of the Single Responsibility Principle.
        // A better pattern would be to have all of these actions orchestrated from ScenarioHandler.ProcessCertificatesForInstall, with child methods as needed to
        // to manage the details for each of the actions, and only CertificateProvider making key vault queries.
        // This would allow for better testing and error handling, and would make it easier to understand the flow of the code. It would also allow us to
        // stop using moq/dependency injection for the other classes and get rid of a bunch of interfaces.
        // See Task 47810715: Remove unnecessary dependency injection from SignCertInstaller

        ArgumentNullException.ThrowIfNull(scenario);  // ReturnCode.RequestJsonInvalid
        ArgumentNullException.ThrowIfNull(scenario.KeyVaultURLs);  // ReturnCode.RequestJsonInvalid

        using var w = TelemetryContext.WatchMethod(
        [
            new KVP("KeyvaultURLs", JsonConvert.SerializeObject(scenario.KeyVaultURLs))
        ]);

        Log.Verbose($"➡️ Setting up {scenario.Name} certificates.");

        // ensure the preferred keyvault is even in the current list
        if (preferredKeyVaultUri is not null && !scenario.KeyVaultURLs.Contains(preferredKeyVaultUri))
        {
            Log.Verbose($"ℹ️ The preferred key vault '{preferredKeyVaultUri}' is not in the list of key vaults to check. It will be ignored.");
            preferredKeyVaultUri = null;
        }

        // Get all the certificate secrets
        KeyVaultSecretsResponse secrets = null;
        try
        {
            secrets = await Provider.DownloadCertificatesByVaultSetAsync(scenario.KeyVaultURLs, preferredKeyVaultUri).ConfigureAwait(false);
        }
#pragma warning disable CA1031 // Do not catch general exception types
        catch (Exception e)
        {
            if (e.InnerException is AggregateException ae)
            {
                RequestFailedException? keyVaultErrorException = (RequestFailedException?)ae.InnerExceptions.FirstOrDefault(ex => ex is RequestFailedException);
                if (keyVaultErrorException is not null && keyVaultErrorException.ErrorCode is not null)
                {
                    if (keyVaultErrorException.ErrorCode.Contains("Forbidden", StringComparison.OrdinalIgnoreCase))
                    {
                        Log.Error("🛑 You do not have permissions to download certificates. You need to request R/W access for the OS source code." +
                            " Please follow the instructions at: https://aka.ms/windowsengineeringaccess");

                        TelemetryContext.Failed("Failed getting certificates from Vault", e,
                        [
                            new KVP("KeyVaultSet", scenario.Name),
                            new KVP("ReturnCode", ((int) ReturnCode.Forbidden).ToString(CultureInfo.InvariantCulture))
                        ]);
                        return new ScenarioReturnResult(nameof(AzureKeyVaultToCertStore), ReturnCode.Forbidden);
                    }
                    if (keyVaultErrorException.ErrorCode.Contains("Unauthorized", StringComparison.OrdinalIgnoreCase))
                    {
                        Log.Error("🛑 You were not able to obtain an authentication token. For user-based authentication, you must use multi-factor authentication to access 'AzureKeyVault'.");

                        TelemetryContext.Failed("Failed getting certificates from Vault", e,
                        [
                            new KVP("KeyVaultSet", scenario.Name),
                            new KVP("ReturnCode", ((int) ReturnCode.NoAuthToken).ToString(CultureInfo.InvariantCulture))
                        ]);
                        return new ScenarioReturnResult(nameof(AzureKeyVaultToCertStore), ReturnCode.NoAuthToken);
                    }
                }

                AuthException authException = (AuthException)ae.InnerExceptions.FirstOrDefault(ex => ex is AuthException);
                if (authException is not null && authException.Message.Contains("No authentication source yielded a valid token", StringComparison.OrdinalIgnoreCase))
                {
                    Log.Error("🛑 You were not able to obtain an authentication token. For user-based authentication, you must use multi-factor authentication to access 'AzureKeyVault'.");

                    TelemetryContext.Failed("Failed getting certificates from Vault", e, new[]
                    {
                        new KVP("KeyVaultSet", scenario.Name),
                        new KVP("ReturnCode", ((int) ReturnCode.NoAuthToken).ToString(CultureInfo.InvariantCulture))
                    });
                    return new ScenarioReturnResult(nameof(AzureKeyVaultToCertStore), ReturnCode.NoAuthToken);
                }

                int inaccessibleVaults = ae.InnerExceptions.Count(ex => ex is TaskCanceledException);   // All vaults inaccessible case
                if (inaccessibleVaults == scenario.KeyVaultURLs.Length)
                {
                    Log.Error("🛑 Timed out getting certificates from all vaults");

                    TelemetryContext.Failed("Timed out getting certificates from all vaults", e,
                    [
                        new KVP("KeyVaultSet", scenario.Name),
                        new KVP("ReturnCode", ((int) ReturnCode.TimedOut).ToString(CultureInfo.InvariantCulture))
                    ]);
                    return new ScenarioReturnResult(nameof(AzureKeyVaultToCertStore), ReturnCode.TimedOut);
                }

                if (keyVaultErrorException is not null)     // Handle the other RequestFailedExceptions
                {
                    Log.Error($"🛑 Unable to acquire certificates for '{scenario.Name}' that are required for this build. Error: {keyVaultErrorException.Message}");

                    // Get the specific response errors
                    Dictionary<Uri, (ReturnCode, string)> errorSet = Provider.GetResponseErrors();
                    Log.Error($"🛑 Specific errors: {JsonConvert.SerializeObject(errorSet)}");

                    // Select which error code to return
                    ReturnCode exitCode = CertificateProvider.SelectReturnCodeFromList(errorSet.Values.Select(v => v.Item1).ToList());

                    TelemetryContext.Failed("Failed getting certificates from Vault", e,
                    [
                        new KVP("KeyVaultSet", scenario.Name),
                        new KVP("ReturnCode", ((int) exitCode).ToString(CultureInfo.InvariantCulture))
                    ]);
                    return new ScenarioReturnResult(nameof(AzureKeyVaultToCertStore), exitCode);
                }

            }
            else if (e is SignCertInstallerException)
            {

                Log.Error("🛑 Timed out getting certificates from all vaults");

                TelemetryContext.Failed("Timed out getting certificates from all vaults", e,
                [
                        new KVP("KeyVaultSet", scenario.Name),
                        new KVP("ReturnCode", ((int) ReturnCode.TimedOut).ToString(CultureInfo.InvariantCulture))
                    ]);
                return new ScenarioReturnResult(nameof(AzureKeyVaultToCertStore), ReturnCode.TimedOut);
            }

            Log.Error($"🛑 Unable to acquire certificates for '{scenario.Name}' that are required for this build.");

            string action = AppSettings.Action is CertAction.Clean or CertAction.DeepClean ? "remove" : "install";
            TelemetryContext.Failed("Failed to acquire certificates from vault", e,
            [
                new KVP("KeyVaultSet", scenario.Name),
                new KVP("Action", action)
            ]);
            return new ScenarioReturnResult(nameof(AzureKeyVaultToCertStore), ReturnCode.Failure);
        }
#pragma warning restore CA1031 // Do not catch general exception types

        // Filter down to just the ones we need
        KeyVaultSecret[] skippableCertificates = secrets.Secrets
            .Where(x => x?.Properties.Tags == null || !x.Properties.Tags.ContainsKey(CertTypeTagKey))
            .ToArray();

        if (skippableCertificates.Length > 0)
        {
            TelemetryContext.Warning($"Certificates without {CertTypeTagKey} will be skipped",
            [
                new KVP("SkippedSecretIds", JsonConvert.SerializeObject(skippableCertificates.Select(s => s.Id)))
            ]);

            foreach (KeyVaultSecret certEntry in skippableCertificates)
            {
                Log.Error($"⚠️ Vault id '{certEntry.Id}' does not have tag '{CertTypeTagKey}' and will be skipped");
            }
        }

        KeyVaultSecret[] workingSecrets = secrets.Secrets;

        if (scenario.Tags is not null)
        {
            scenario.Tags = scenario.Tags.ToDictionary(tag => tag.Key, tag => EscapeWildcard(tag.Value));
            workingSecrets = FilterSecretsWithTags(workingSecrets, scenario.Tags);
        }

        // filter out skippable certificates
        workingSecrets = workingSecrets
            .Except(skippableCertificates)
            .ToArray();

        if (scenario.SecretsToInstall is not null)
        {
            TelemetryContext.Info("Certificates that will be installed using the secrets filter",
            [
                new KVP("SecretsToInstall", JsonConvert.SerializeObject(scenario.SecretsToInstall.Select(s => s.Name)))
            ]);

            workingSecrets = FilterSecrets(workingSecrets, scenario.SecretsToInstall.Where(s => s.Name is not null).Select(s => s.Name ?? string.Empty).ToArray(), true);
        }

        if (scenario.SecretsToExclude is not null)
        {
            TelemetryContext.Info("Certificates that will be excluded from installation",
            [
                new KVP("SecretsToExclude", JsonConvert.SerializeObject(scenario.SecretsToExclude.Select(s => s.Name)))
            ]);

            workingSecrets = FilterSecrets(workingSecrets, scenario.SecretsToExclude.Where(s => s.Name is not null).Select(s => s.Name ?? string.Empty).ToArray(), false);

            if (scenario.SecretsToInstall is not null)
            {
                List<SecretSpecification> mismatchedFilters = scenario.SecretsToInstall.Intersect(scenario.SecretsToExclude).ToList();
                if (mismatchedFilters.Count > 0)
                {
                    TelemetryContext.Warning(FormattableString.Invariant($"Conflicting filter criteria"),
                    [
                        new KVP("SecretsCriteria", JsonConvert.SerializeObject(mismatchedFilters.Select(s => s.Name)))
                    ]);
                }
            }
        }

        ScenarioReturnResult result = InstallCertificateSecrets(scenario, workingSecrets);
        result.MetaData[ReturnResult.KEY_SOURCE] = secrets.KeyVault.ToString();

        return result;
    }

    /// <summary>
    /// Get certificate type from tags
    /// </summary>
    /// <param name="tags">The certificate tags</param>
    /// <returns></returns>
    private static CertificateType GetCertificateTypeFromTags(IDictionary<string, string> tags)
    {
        if (tags.TryGetValue(CertTypeTagKey, out string value))
        {
            if (value != null)
            {
                return value switch
                {
                    _ when value.EqualsIgnoreCase(nameof(CertificateType.Root)) => CertificateType.Root,
                    _ when value.EqualsIgnoreCase(nameof(CertificateType.Intermediate)) => CertificateType.Intermediate,
                    _ when value.EqualsIgnoreCase(nameof(CertificateType.Leaf)) => CertificateType.Leaf,
#pragma warning disable CS0618 // Test is obsolete, but we are leaving it here until we can deploy this everywhere and change the tags in the key vault to Leaf
                    _ when value.EqualsIgnoreCase(nameof(CertificateType.Test)) => CertificateType.Test,
#pragma warning restore CS0618 // Type or member is obsolete
                    _ => CertificateType.Unknown // Default case for Leaf or any other unrecognized values
                };
            }
        }

        return CertificateType.Unknown; // This is returned if TryGetValue fails or value is null
    }

    /// <summary>
    /// Install certificate secrets based on scenario
    /// </summary>
    /// <param name="scenario">The scenario</param>
    /// <param name="secrets">The secrets collection</param>
    /// <returns>The return result</returns>
    private ScenarioReturnResult InstallCertificateSecrets(AzureKeyVaultToCertStore scenario, KeyVaultSecret[] secrets)
    {
        // Convert all the secrets to CertInfo objects
        CertData[] certInfos = secrets
            .AsParallel()
            .Select(x => CertificateInstaller.ConvertFromSecret(x))
            .ToArray();

        return InstallCertificatesToCertStore(certInfos, scenario);
    }

    private ScenarioReturnResult InstallCertificatesToCertStore(CertData[] certInfos, Scenario scenario)
    {
        // Now filter them into Root, Intermediate and Leaf
        CertData[] rootSecrets = certInfos
            .Where(c => c.IsRoot)
            .ToArray();

        CertData[] intermediateSecrets = certInfos
            .Where(c => c.IsIntermediate)
            .ToArray();

        CertData[] leafSecrets = certInfos
            .Where(c => c.IsLeaf)
            .ToArray();

        // if this feature is enabled, gather the root and intermediate certificates from the leaf cert chains
        if (scenario.InstallDynamicCertChains && scenario is not SelfSignedToCertStore)
        {
            (CertData[] dynamicRoots, CertData[] dynamicIntermediates) = CertificateInstaller.GetRootsAndIntermediates(leafSecrets);

            int rootsFound = dynamicRoots.Length;
            int intermediatesFound = dynamicIntermediates.Length;
            int rootsAdded = 0;
            int intermediatesAdded = 0;

            List<CertData> rootsToAdd = new();
            for (int i = 0; i < rootsFound; i++)
            {
                if (!rootSecrets.Contains(dynamicRoots[i]))
                {
                    rootsToAdd.Add(dynamicRoots[i]);
                    rootsAdded++;
                }
            }
            rootSecrets = [.. rootSecrets, .. rootsToAdd];

            List<CertData> intermediateToAdd = new();
            for (int i = 0; i < intermediatesFound; i++)
            {
                if (!intermediateSecrets.Contains(dynamicIntermediates[i]))
                {
                    intermediateToAdd.Add(dynamicIntermediates[i]);
                    intermediatesAdded++;
                }
            }
            intermediateSecrets = [.. intermediateSecrets, .. intermediateToAdd];

            TelemetryContext.Verbose("Dynamic Cert Chain Results", metrics:
            [
                new MVP("DynamicRootsFound", rootsFound),
                new MVP("DynamicIntermediatesFound", intermediatesFound),
                new MVP("DynamicRootsAdded", rootsAdded),
                new MVP("DynamicIntermediatesAdded", intermediatesAdded)
            ]);
        }

        TelemetryContext.Verbose("Secrets found", metrics:
        [
            new MVP("RootSecretCount", rootSecrets.Length),
            new MVP("IntermediateSecretCount", intermediateSecrets.Length),
            new MVP("LeafSecretCount", leafSecrets.Length),
        ]);

        // Roots
        // If Action == Clean, the roots and intermediates will get filtered out by InstallCertificateSecrets, so we don't have to do that here, and we can still get a value for rootReturn.
        ReturnResult rootReturn = CertificateInstaller.InstallCertificateSecrets(
            rootSecrets,
            RootStorePair.StoreName,
            RootStorePair.StoreLocation,
            scenario.MatchCriteria);

        // Currently, the return code from the root-certificates is what we care about for auto-elevation
        if (rootReturn.ReturnCode == ReturnCode.RootCertificateNeedElevation)
        {
            if (AppSettings.AutoElevate)
            {
                AdminCertInstallRequest request = new()
                {
                    StoreName = RootStorePair.StoreName,
                    StoreLocation = RootStorePair.StoreLocation,
                    CertificatesBase64 = rootReturn.CertificatesFailed.ToDictionary(
                        kvp => kvp.Key,
                        kvp => Convert.ToBase64String(kvp.Value.Export(DetermineCertificateContentType(kvp.Value)))),
                    Criteria = scenario.MatchCriteria,
                    Exportable = rootSecrets.Any(c => c.IsExportable),
                    Action = AppSettings.Action,
                    WhatIf = AppSettings.WhatIf
                };
                string requestFileJson = JsonSerializer.Serialize(request);
                string requestFile = Path.Combine(Path.GetTempPath(), $"AdminCertInstallRequest_{Guid.NewGuid()}.json");
                File.WriteAllText(requestFile, requestFileJson);
                TelemetryContext.Info("🔼 Auto-elevating to install root certificates");
                ProcessHelper processHelper = new(TelemetryContext);
                string adminHelperPath = Path.Combine(AppContext.BaseDirectory, "SignCertInstaller.AdminHelper.exe");

                ProcessHelperResult processHelperResult = new();
                int retryCount = 3;
                for (int i = 0; i < retryCount; i++)
                {
#pragma warning disable CA1031 // Do not catch general exception types
                    try
                    {
                        processHelperResult = processHelper.ExecuteAsAdmin(
                            TimeSpan.FromMinutes(15),
                            adminHelperPath,
                            $"adminhelpercommand /RequestFile {requestFile}");

                        if (processHelperResult.Succeeded)
                        {
                            break;
                        }
                    }
                    catch (Win32Exception ex) when (ex.NativeErrorCode == 1223)
                    {
                        TelemetryContext.Warning($"User cancelled the admin prompt. Retrying {i + 1}/{retryCount}...");
                    }
                    catch (Exception ex)
                    {
                        TelemetryContext.Warning($"Auto-elevation failed with error: {ex.Message}. Retrying {i + 1}/{retryCount}...");
                    }
#pragma warning restore CA1031 // Do not catch general exception types

                    if (i < retryCount - 1)
                    {
                        // Wait a bit before retrying to give the user a moment
                        Thread.Sleep(1000);
                    }
                }

                // Clean up the temp request file
                try
                {
                    File.Delete(requestFile);
                }
                catch (IOException)
                {
                    // Ignore cleanup errors - file will be cleaned up by temp folder cleanup
                }

                if (processHelperResult.Succeeded)
                {
                    // Update rootReturn based on the admin install.
                    // Move failed certificates to installed and clear the failed collection
                    Dictionary<string, X509Certificate2> installedCerts = new(rootReturn.CertificatesFailed);
                    rootReturn.CertificatesFailed.Clear();
                    rootReturn.ReturnCode = ReturnCode.Success;
                    rootReturn.AddCertificatesInstalled(installedCerts);
                    TelemetryContext.Info("✅ Auto-elevation succeeded in installing root certificates");
                }
                else
                {
                    TelemetryContext.Info("🛑 Auto-elevation failed to install root certificates");
                    rootReturn.ReturnCode = ReturnCode.Failure;
                    return new ScenarioReturnResult(nameof(AzureKeyVaultToCertStore), rootReturn);
                }
            }
            else
            {
                return new ScenarioReturnResult(nameof(AzureKeyVaultToCertStore), rootReturn);
            }
        }

        PostInstallAction(rootSecrets, CertificateType.Root);

        // Intermediates
        ReturnResult intReturn = CertificateInstaller.InstallCertificateSecrets(
            intermediateSecrets,
            IntermediateStorePair.StoreName,
            IntermediateStorePair.StoreLocation,
            scenario.MatchCriteria);

        PostInstallAction(intermediateSecrets, CertificateType.Intermediate);

        // Leaves - default store may be overridden in the request config via scenario definition
        ReturnResult testReturn = CertificateInstaller.InstallCertificateSecrets(
            leafSecrets,
            scenario.StoreName!,
            scenario.StoreLocation ?? LeafStoreLocation,
            scenario.MatchCriteria);

        PostInstallAction(leafSecrets, CertificateType.Leaf);

        Log.Write($"✅ Successfully setup {scenario.Name} certificates");
        return new ScenarioReturnResult(nameof(AzureKeyVaultToCertStore), rootReturn, intReturn, testReturn);
    }

    internal virtual void PostInstallAction(CertData[] secrets, CertificateType certificateType)
    {
        // currently nothing here for overriding if needed.
    }

    /// <summary>
    /// Determines the appropriate X509ContentType for a certificate.
    /// Uses X509Certificate2.GetCertContentType to determine the certificate format.
    /// </summary>
    /// <param name="certificate">The certificate to determine the content type for</param>
    /// <returns>X509ContentType.Pfx if certificate has private key, otherwise X509ContentType.Cert</returns>
    private static X509ContentType DetermineCertificateContentType(X509Certificate2 certificate)
    {
        try
        {
            // Export to get the raw bytes and determine type
            byte[] certBytes = certificate.HasPrivateKey
                ? certificate.Export(X509ContentType.Pfx)
                : certificate.Export(X509ContentType.Cert);

            // Use GetCertContentType to validate the actual format
            X509ContentType detectedType = X509Certificate2.GetCertContentType(certBytes);
            return detectedType;
        }
        catch (CryptographicException)
        {
            // Fall back to simple check if GetCertContentType fails
            return certificate.HasPrivateKey ? X509ContentType.Pfx : X509ContentType.Cert;
        }
    }

    private static string EscapeWildcard(string pattern)
    {
        return Regex.Escape(pattern)
            .Replace(@"\*", ".*", StringComparison.Ordinal)
            .Replace(@"\?", ".", StringComparison.Ordinal);
    }

    private static KeyVaultSecret[] FilterSecrets(KeyVaultSecret[] secrets, string[] filter, bool match)
    {
        Regex secretsToInstall = new(@"\b(" + string.Join("|", filter.Select(s => EscapeWildcard(s)).ToArray()) + @"\b)", RegexOptions.IgnoreCase, TimeSpan.FromSeconds(1));
        secrets = secrets
            .Where(s => match ?
                secretsToInstall.IsMatch(s.Name) :
                !secretsToInstall.IsMatch(s.Name))
            .ToArray();

        return secrets;
    }

    private static KeyVaultSecret[] FilterSecretsWithTags(KeyVaultSecret[] secrets, Dictionary<string, string> tags)
    {
        List<KeyVaultSecret> filteredSecrets = [];
        foreach (KeyVaultSecret secret in secrets)
        {
            bool isMatch = true;
            if (secret.Properties.Tags is null)
            {
                continue;
            }

            foreach (string key in tags.Keys)
            {
                if (!secret.Properties.Tags.ContainsKey(key) || !Regex.IsMatch(secret.Properties.Tags[key], tags[key], RegexOptions.IgnoreCase, TimeSpan.FromSeconds(1)))
                {
                    isMatch = false;
                    break;
                }
            }

            if (isMatch)
            {
                filteredSecrets.Add(secret);
            }
        }

        return [.. filteredSecrets];
    }
}
