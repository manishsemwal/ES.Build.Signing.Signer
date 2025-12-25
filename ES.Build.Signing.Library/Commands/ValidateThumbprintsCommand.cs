// <copyright file="ValidateThumbprintsCommand.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

// Ignore Spelling: Thumbprints

using System.Runtime.CompilerServices;

[assembly: InternalsVisibleTo("ES.Build.Signing.Signer.Tests")]

namespace ES.Build.Signing.Library;

using System.ComponentModel;
using System.Security.Cryptography.X509Certificates;

/// <summary>
/// Command line options to validate all thumbprints to %OSBuildToolsRoot%\.machinedata\thumbprints.
/// </summary>
[Description("Validates thumbprints written to %OSBuildToolsRoot%\\.machinedata\\$(_buildArch)$(_buildType)\\signing\\thumbprints with thumbprints in cert store.")]
[VerbName("validatethumbprints")]
[SupportSpaceAsOptionValueSeparator]
public sealed class ValidateThumbprintsCommand : TelemetryOptionsBase
{
    /// <summary>
    /// Validates thumbprints are the same between the certificate store and thumbprint in memory or disk cache
    /// </summary>
    /// <param name="scenarioProvider">The scenario provider</param>
    /// <param name="certificateInfoProvider">The certificateInfo provider</param>
    /// <param name="thumbprintProvider">The thumbprint provider</param>
    /// <returns>true if validated; otherwise false</returns>
    internal bool ValidateThumbprints(IScenarioProvider scenarioProvider, ICertificateInfoProvider certificateInfoProvider, IThumbprintProvider thumbprintProvider)
    {
        ArgumentNullException.ThrowIfNull(scenarioProvider);
        ArgumentNullException.ThrowIfNull(certificateInfoProvider);
        ArgumentNullException.ThrowIfNull(thumbprintProvider);

        bool returnValue = true;

        ArgumentNullException.ThrowIfNull(ThumbprintsFolderPath);
        if (!Directory.Exists(ThumbprintsFolderPath))
        {
            Log.Error(ErrorCodes.ThumbprintsFolderPathNotFound, $"{ThumbprintsFolderPath} cache directory does not exist, validate failed.");
            return false;
        }

        try
        {
            SignCertificateFileAndStoreWrapper certStoreWrapper = new();
            string expectedStoreName = Variables.TestCertificatesStoreName ?? CertStoreNames.Test;
            X509Certificate2Collection? storeCerts = null; // These will be populated by ThumbprintProvider if needed.
            X509Certificate2Collection? backupCerts = null;
            int fallbackCount = 0;

            // Fetch all scenarios from scenarios.xml
            IEnumerable<Scenario> scenarios = scenarioProvider.GetScenarios();
            foreach (Scenario scenario in scenarios)
            {
                // Get all certificates for each scenario
                List<CertificateInfo?> certificateInfos = [];
                if (!scenario.CertificateInfos.IsNullOrEmpty())
                {
                    certificateInfos.AddRange(scenario.CertificateInfos.Select(certificateInfoProvider.GetCertificateInfo).ToList());
                }

                scenario?.ArchitectureCertificateInfos?.ForEach(architectureCertificateInfo =>
                {
                    certificateInfos.AddRange(architectureCertificateInfo.CertificateInfos.Select(x => certificateInfoProvider.GetCertificateInfo(x)).ToList());
                });

                foreach (CertificateInfo? ci in certificateInfos)
                {
                    if (ci is null)
                    {
                        continue;
                    }

                    string? thumbprintCertStore = thumbprintProvider.GetTestCertThumbprint(ci, storeCerts, backupCerts, out string? certStoreName);

                    string? thumbprintFromCacheFile= thumbprintProvider.GetTestCertThumbprintFromCache(ci, out _);

                    if (!string.IsNullOrEmpty(thumbprintCertStore) && !string.Equals(thumbprintCertStore, thumbprintFromCacheFile))
                    {
                        Log.Error(ErrorCodes.CertificateThumbprintMismatch, $"Cert store thumbprint {thumbprintCertStore} does not match thumbprint {thumbprintFromCacheFile} for certificate {ci.Name}");
                        returnValue = false;
                    }

                    if (!string.IsNullOrEmpty(certStoreName) && !certStoreName.EqualsIgnoreCase(expectedStoreName))
                    {
                        fallbackCount ++;
                    }
                }

                if (fallbackCount > 0)
                {
                    Log.Info($"Fallback to {CertStoreNames.My} for {fallbackCount} certificates.");
                }
            }
        }
        catch (Exception e)
        {
            Log.Error(ErrorCodes.ValidateThumbprintsError, e.Message);
            returnValue = false;
        }

        return returnValue;
    }

    /// <summary>
    /// This is the method that gets called once arguments are fully parsed.
    /// </summary>
    /// <returns>The exit code for the command - zero is success.</returns>
    protected override int Run()
    {
        Initialize(nameof(ValidateThumbprintsCommand));
        using ITelemetryWatcher w = WatchRun();

        int returnCode = default;
        try
        {
            CompositionRoot compositionRoot = new();
            compositionRoot.Initialize();

            returnCode = ValidateThumbprints(compositionRoot.ScenarioProvider, compositionRoot.CertificateInfoProvider, compositionRoot.ThumbprintProvider) ?
                ExitCode_Success : (int)ErrorCodes.ValidateThumbprintsError;
            if (returnCode != ExitCode_Success)
            {
                Log.Error(ErrorCodes.ValidateThumbprintsError, "Signer.exe failed to validate thumbprints.");
            }
        }
        catch (Exception e)
        {
            Log.Error(ErrorCodes.UnhandledException, $"Unhandled exception when running command {nameof(ValidateThumbprintsCommand)}");
            Log.Exception(ErrorCodes.UnhandledException, e);
        }

        return LogTelemetrySummary(nameof(ValidateThumbprintsCommand), exitCode: returnCode);
    }
}