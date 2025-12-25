// <copyright file="ScenarioHandler.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.SignCertInstaller.Implementations;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using ES.Build.Signing.SignCertInstaller.Interfaces;
using ES.Build.Signing.SignCertInstaller.Library.Types;
using ES.Build.Signing.SignCertInstaller.Types;
using ES.Build.Signing.Utilities;
using Microsoft.Internal.Windows.Tools.Build.Utilities;
using Microsoft.Internal.Windows.Tools.Utilities.Certificates.Implementations;
using Newtonsoft.Json;
using TDK;

/// <summary>
/// A class for the front end of SignCertInstaller that installs certificates and secrets
/// </summary>
internal sealed class ScenarioHandler : IScenarioHandler
{
    private AppSettings AppSettings { get; }

    private IClientFactory ClientFactory { get; }
    private ILastUpdateProvider LastUpdateProvider { get; }
    private IRequestConfigLoader ConfigLoader { get; }
    private ISCILogger Log { get; }
    private ITelemetryContext TelemetryContext { get; }
    private ITestCertificateInfoProvider TestCertificateInfoProvider { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="ScenarioHandler"/> class.
    /// </summary>
    public ScenarioHandler(
        AppSettings? appSettings = null,
        IClientFactory? clientFactory = null,
        ILastUpdateProvider? lastUpdateProvider = null,
        IRequestConfigLoader? configLoader = null,
        ISCILogger? logger = null,
        ITelemetryContext? telemetryContext = null,
        ITestCertificateInfoProvider? testCertificateInfoProvider = null)
    {
        AppSettings = appSettings ?? AppSettings.Instance;

        ClientFactory = clientFactory ?? new ClientFactory(appSettings, logger, telemetryContext);
        LastUpdateProvider = lastUpdateProvider ?? new LastUpdateProvider(certFactory: null, clientBuilder: null, telemetryContext);
        ConfigLoader = configLoader ?? new RequestConfigLoader(appSettings, logger, telemetryContext);
        Log = logger ?? SCILogger.Instance;
        TelemetryContext = telemetryContext ?? Telemetry.TelemetryContext.Instance;
        TestCertificateInfoProvider = testCertificateInfoProvider ?? new TestCertificateInfoProvider(appSettings, certFactory: null, logger, telemetryContext); ;
    }

    /// <summary>
    /// Gets the list of key vaults from the config JSON and installs their certificates to the store.
    /// </summary>
    /// <returns>A return code indicating success or failure.</returns>
    public async Task<ReturnCode> Run()
    {
        using var w = TelemetryContext.WatchMethod();

        try
        {
            // Read our source config files
            List<RequestConfig> configs = ConfigLoader.GetRequestConfig();

            foreach (RequestConfig config in configs)
            {
                if (config?.AzureKeyVaultToFile?.IsNullOrEmpty() is null &&
                    config?.AzureKeyVaultToCertStore?.IsNullOrEmpty() is null &&
                    config?.FileToCertStore?.IsNullOrEmpty() is null &&
                    config?.SelfSignedToCertStore?.IsNullOrEmpty() is null)
                {
                    TelemetryContext.Failed($"No scenarios specified in request JSON",
                    [
                        new KVP(
                            nameof(AppSettings.Request),
                            AppSettings.Request?.Length > 0 is false ? $"No {nameof(AppSettings.Request)}" : string.Join(';', AppSettings.Request))
                    ]);

                    return ReturnCode.BadRequestFile;
                }

                ReturnCode result = ReturnCode.Success;

                // Scenario AzureKeyVaultToCertStore
                if (config.AzureKeyVaultToCertStore != null || config.FileToCertStore != null || config.SelfSignedToCertStore != null)
                {
                    result = await ProcessCertificatesForInstall(config).ConfigureAwait(false);
                }

                // Scenario AzureKeyVaultToFile
                if (result == ReturnCode.Success && config.AzureKeyVaultToFile != null)
                {
                    ProcessSecretsForDeletion(config);
                    result = ProcessSecretsForDownload(config);
                }

                if (result != ReturnCode.Success)
                {
                    string errorMessage = $"Failed to setup certificates because certificate processing failed with return code {result}.";

                    if (!string.IsNullOrWhiteSpace(config.DocLink))
                    {
                        errorMessage += $" Please see {config.DocLink} for further instructions.";
                    }

                    if (!string.IsNullOrWhiteSpace(config.Owner))
                    {
                        errorMessage += $" {nameof(config.Owner)}:{config.Owner}";
                    }

                    if (!string.IsNullOrWhiteSpace(config.AreaPath))
                    {
                        errorMessage += $" {nameof(config.AreaPath)}:{config.AreaPath}";
                    }

                    if (!string.IsNullOrWhiteSpace(config.IcMLink))
                    {
                        errorMessage += $" {nameof(config.IcMLink)}:{config.IcMLink}";
                    }

                    Log.Error($"🛑 {errorMessage}");
                    TelemetryContext.Failed(errorMessage, nameof(result), result.ToString());
                    return result;
                }
            }

            return ReturnCode.Success;
        }
        catch (Exception e)
        {
            TelemetryContext.Failed("Failed to setup certificates", e);
            throw;
        }
    }

    private void ProcessSecretsForDeletion(RequestConfig config, int maxFails = 3)
    {
        if (AppSettings.Action == CertAction.Install)
        {
            return;
        }

        // TODO: Should we have retries? Should maxFails be more permissive in Reinstall mode?
        string?[]? certsToRemove = config.AzureKeyVaultToFile?
            .SelectMany(f => f.Secrets?.Select(s => s.FullPath) ?? Array.Empty<string>())
            .Distinct()
            .ToArray();

        int fails = 0;
        foreach (string? secret in certsToRemove ?? [])
        {
            try
            {
                if (RetryFileHelper.FileExists(secret))
                {
                    RetryFileHelper.DeleteFile(secret, TelemetryContext.Warning);
                }
            }
            catch (Exception)
            {
                Log.Error($"⚠️ Failed to delete secret at {secret}");
                TelemetryContext.Info("DeletionFailed", "Path", secret);
                if (fails > maxFails)
                {
                    Log.Error($"🛑 Exceeded tries '{maxFails}' for deleting secret at {secret}");
                    throw;
                }
                fails++;
            }
        }
    }

    private ReturnCode ProcessSecretsForDownload(RequestConfig config)
    {
        if (AppSettings.Action is CertAction.Clean or CertAction.DeepClean)
        {
            return ReturnCode.Success;
        }

        List<Task<ReturnCode>> tasks = [];
        foreach (AzureKeyVaultToFile scenario in config?.AzureKeyVaultToFile ?? [])
        {
            ISecretDownloader secretLoader = ClientFactory.GetSecretDownloader(scenario.AuthenticationSettings);
            TelemetryContext.Info("Download scenario",
            [
                new KVP(nameof(AzureKeyVaultToCertStore), JsonConvert.SerializeObject(scenario)),
            ]);

            Log.Verbose($"➡️ Loading scenario '{scenario.Name}'");
            TelemetryContext.Verbose("Downloading secrets", "Scenario", scenario.Name);
            tasks.Add(Task.Run(() => secretLoader.DownloadSecretsByScenario(scenario)));
        }
        Task<ReturnCode[]> t = Task.WhenAll(tasks);

        foreach (ReturnCode returnCode in t.Result)
        {
            if (returnCode != ReturnCode.Success)
            {
                // We throw failure on one of two conditions: Installation failed because we are not running as admin, or a required cert set failed to install.
                TelemetryContext.Failed("Failed to download secrets", "ReturnCode", returnCode.ToString());
                return returnCode;
            }
        }

        string message = (config == null) ? "ℹ️ No secrets to download." : "✅ All secret downloads completed successfully.";
        Log.Write(message);
        return ReturnCode.Success;
    }

    /// <summary>
    /// Processes and installs certificates based on the provided configuration. This method iterates through
    /// each scenario defined in the AzureKeyVaultToCertStore of the configuration. It determines the need for
    /// installation, re-installation, or skipping the process based on the token state and application settings.
    /// The method handles the loading and setting up of either test or general certificates and manages the
    /// last update tokens based on the actions performed for caching so we can limit the load on the windows cert store
    /// which can fall over when accessed too frequently on a machine.
    /// </summary>
    /// <param name="config">The configuration settings for certificate installation</param>
    /// <returns>Returns a task that represents the asynchronous operation, with a ReturnCode indicating
    /// the success or failure of the process.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1031:Do not catch general exception types", Justification = "<Pending>")]
    private async Task<ReturnCode> ProcessCertificatesForInstall(RequestConfig config)
    {
        // Normalize to type Scenario
        List<Scenario> scenarios = [];
        if (config.AzureKeyVaultToCertStore.IsNullOrEmpty() is false)
        {
            scenarios.AddRange(config.AzureKeyVaultToCertStore);
        }

        if (config.FileToCertStore.IsNullOrEmpty() is false)
        {
            scenarios.AddRange(config.FileToCertStore);
        }

        if (config.SelfSignedToCertStore.IsNullOrEmpty() is false)
        {
            scenarios.AddRange(config.SelfSignedToCertStore);
        }

        // The foreach loop will only execute if scenarios has items
        foreach (Scenario scenario in scenarios)
        {
            TelemetryContext.Info("KeyVaultSet",
            [
                new KVP(nameof(AzureKeyVaultToCertStore), JsonConvert.SerializeObject(scenario)),
            ]);

            TokenState needsUpdate = await LastUpdateProvider.NeedsUpdate(scenario).ConfigureAwait(false);
            if (needsUpdate == TokenState.Stale && AppSettings.Action == CertAction.Install)
            {
                AppSettings.Action = CertAction.Reinstall;
                TelemetryContext.Info("Token invalid, reinstalling certificates", nameof(TokenState), needsUpdate.ToString());
            }

            if (needsUpdate == TokenState.Fresh && AppSettings.Action == CertAction.Install)
            {
                Log.Write($"ℹ️ Skipping Install Scenario '{scenario.Name}', already installed.");

                if (scenario.SetCertificateType == CertificateSetType.Test)
                {
                    Log.Verbose($"➡️ Updating XML Certificate Infos");
                    TestCertificateInfoProvider.UpdateCertificateInfos(LastUpdateProvider.GetTestCertificateThumbprints(scenario));
                }

                string? executingAssembly = (AppSettings.SelfBinaryPath != null) ? AppSettings.SelfBinaryPath : Process.GetCurrentProcess()?.MainModule?.FileName;

                if (executingAssembly is not null)
                {
                    string testHost = "testhost.exe";

                    if (executingAssembly.EndsWith(testHost, StringComparison.OrdinalIgnoreCase))
                    {
                        executingAssembly = Assembly.GetExecutingAssembly().Location;
                    }
                }
                else
                {
                    executingAssembly = Assembly.GetExecutingAssembly().Location;
                }
                executingAssembly = LongPath.ChangeExtension(executingAssembly, "exe");

                Log.Write($"ℹ️ If you have certificate issues, run the command:");
                Log.Write($"     {Environment.ExpandEnvironmentVariables($"{executingAssembly} /KeyVaultSetsConfiguration={string.Join(',', AppSettings.Request ?? [])} /Action=Reinstall /UpdateTestCertificatesInPlace={AppSettings.UpdateTestCertificatesInPlace}")}");
                TelemetryContext.Info("Skipping scenario, already updated");

                // ensure the last update token has it's last write time updated so bootstrapcerts will notice and write evidence
                LastUpdateProvider.RefreshTokenFileTime(scenario, DateTimeOffset.Now);

                continue;
            }
            else
            {
                TelemetryContext.Info("Token invalid, installing certificates", nameof(TokenState), needsUpdate.ToString());
            }

            Log.Verbose($"➡️ Loading Install Scenario '{scenario.Name}'");
            ScenarioReturnResult result = new("NoActionTaken", ReturnCode.Success);

            if (scenario is AzureKeyVaultToCertStore azureKeyVaultToCertStore)
            {
                Uri? perferredKeyVaultUri = null;
                if (AppSettings.Action == CertAction.Install)
                {
                    perferredKeyVaultUri = LastUpdateProvider.GetLastUsedKeyVault(scenario);
                }

                switch (scenario.SetCertificateType)
                {
                    case CertificateSetType.Test:
                        TelemetryContext.Verbose("Setting up test certificates");
                        ICertificateLoader testCertLoader = ClientFactory.GetTestCertificateLoader(azureKeyVaultToCertStore.AuthenticationSettings);
                        result = await testCertLoader.LoadCertificatesAsync(azureKeyVaultToCertStore, perferredKeyVaultUri)
                            .ConfigureAwait(false);
                        break;

                    case CertificateSetType.General:
                    case CertificateSetType.Unknown:
                    default:
                        TelemetryContext.Verbose("Setting up non-test certificates");
                        ICertificateLoader certificateLoader = ClientFactory.GetCertificateLoader(azureKeyVaultToCertStore.AuthenticationSettings);
                        result = await certificateLoader.LoadCertificatesAsync(azureKeyVaultToCertStore, perferredKeyVaultUri)
                            .ConfigureAwait(false);
                        break;
                }
            }
            else if (scenario is FileToCertStore fileToCertStore)
            {
#pragma warning disable CA1031 // Do not catch general exception types
                try
                {
                    TelemetryContext.Verbose("Setting up test certificates from file");
                    ICertificateLoader testCertLoader = ClientFactory.GetTestCertificateLoader(fileToCertStore.AuthenticationSettings);
                    result = testCertLoader.LoadCertificates(fileToCertStore);
                }
                catch (Exception e)
                {
                    if (fileToCertStore.AzureKeyVaultToCertStoreFallback is null)
                    {
                        throw;
                    }
                    else
                    {
                        TelemetryContext.Failed(e);
                        result = new ScenarioReturnResult(nameof(FileToCertStore), ReturnCode.FileToCertStoreInstallFailure);
                    }
                }
#pragma warning restore CA1031 // Do not catch general exception types

                if (result.ReturnCode != ReturnCode.Success && fileToCertStore.AzureKeyVaultToCertStoreFallback is not null)
                {
                    string logMessage = $"{nameof(FileToCertStore)} was not successful, attempting fallback";
                    TelemetryContext.Failed(logMessage, "ReturnCode", result.ToString());
                    Log.Write($"⚠️ {logMessage}");

                    Uri? perferredKeyVaultUri = LastUpdateProvider.GetLastUsedKeyVault(scenario);
                    ICertificateLoader testCertLoader = ClientFactory.GetTestCertificateLoader(fileToCertStore.AzureKeyVaultToCertStoreFallback.AuthenticationSettings);
                    result = await testCertLoader.LoadCertificatesAsync(fileToCertStore.AzureKeyVaultToCertStoreFallback, perferredKeyVaultUri).ConfigureAwait(false);
                }
            }
            else if (scenario is SelfSignedToCertStore selfSignedToCertStore)
            {
                try
                {
                    TelemetryContext.Verbose("Generating self-signed test certificates");
                    ICertificateLoader testCertLoader = ClientFactory.GetTestCertificateLoader(selfSignedToCertStore.AuthenticationSettings);
                    result = testCertLoader.LoadCertificates(selfSignedToCertStore);
                }
                catch (Exception e)
                {
                    TelemetryContext.Failed(e);
                    result = new ScenarioReturnResult(nameof(SelfSignedToCertStore), ReturnCode.SelfSignedToCertStoreInstallFailure);
                }
            }
            else
            {
                throw new NotImplementedException($"ProcessCertificatesForInstall: Scenario {scenario.Name} is not implemented");
            }

            if (result.ReturnCode != ReturnCode.Success)
            {
                // We throw failure on one of two conditions: Installation failed because we are not running as admin, or a required cert scenario failed to install.
                TelemetryContext.Failed("Failed to install certificates", "ReturnCode", result.ToString());
                return result.ReturnCode;
            }

            if (!AppSettings.WhatIf)
            {
                // If we installed certs, update the LastUpdate token. If we removed certs, delete the token so the next install can proceed.
                switch (AppSettings.Action)
                {
                    case CertAction.Install:
                    case CertAction.Reinstall:
                        // don't make a last update token for empty key vault scenarios
                        if (result.CertificatesInstalled.Count > 0)
                        {
                            string? usedSource = null;
                            // we only write the token if we actually talked to a key vault or generated our own
                            if (result.InstallType is
                                    (nameof(AzureKeyVaultToCertStore)) or
                                    (nameof(SelfSignedToCertStore)))
                            {
                                if (result.MetaData.TryGetValue(ReturnResult.KEY_SOURCE, out string? source))
                                {
                                    usedSource = source;
                                    LastUpdateProvider.SetToken(scenario, DateTimeOffset.Now, usedSource, result.CertificatesInstalled);
                                }
                            }
                        }
                        break;

                    case CertAction.Clean:
                    case CertAction.DeepClean:
                    default:
                        LastUpdateProvider.RemoveToken(scenario);
                        break;
                }
            }
        }

        Log.Write("✅ Store certificate setup completed successfully");
        return ReturnCode.Success;
    }
}