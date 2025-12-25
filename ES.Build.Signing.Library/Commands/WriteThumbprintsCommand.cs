// <copyright file="WriteThumbprintsCommand.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

// Ignore Spelling: Thumbprints

using System.Runtime.CompilerServices;

[assembly: InternalsVisibleTo("ES.Build.Signing.Signer.Tests")]

namespace ES.Build.Signing.Library;

using System.ComponentModel;
using ES.Build.Signing.Data.DataModels;

/// <summary>
/// Command line options to write all thumbprints to %OSBuildToolsRoot%\.machinedata\thumbprints.
/// </summary>
[Description("Writes thumbprint for a combination of subject name and ekus.")]
[VerbName("writethumbprints")]
[SupportSpaceAsOptionValueSeparator]
public sealed class WriteThumbprintsCommand : TelemetryOptionsBase
{
    internal bool Writethumbprints(IScenarioProvider scenarioProvider, ICertificateInfoProvider certificateInfoProvider, IThumbprintProvider thumbprintProvider)
    {
        bool returnValue = true;
        try
        {
            // Fetch all scenarios from scenarios.xml
            Scenario[] scenarios = scenarioProvider.GetScenarios();

            // Create thumbprints folder if it does not exist
            Directory.CreateDirectory(ThumbprintsFolderPath);

            foreach (Scenario scenario in scenarios)
            {
                // Get all certificates for each scenario
                List<CertificateInfo?> certificateInfos = [];
                if (!scenario.CertificateInfos.IsNullOrEmpty())
                {
                    certificateInfos.AddRange(scenario.CertificateInfos.Select(certificateInfoProvider.GetCertificateInfo).ToList());
                }

                scenario?.ArchitectureCertificateInfos?.ForEach(architectureCertificateInfo =>
                    certificateInfos.AddRange(architectureCertificateInfo.CertificateInfos.Select(x => certificateInfoProvider.GetCertificateInfo(x)).ToList()));

                certificateInfos?.ForEach(certificateInfo =>
                {
                    if (certificateInfo is not null)
                    {
                        thumbprintProvider.WriteToLastUpdateTokenDiskCache(certificateInfo);
                    }
                });
            }
        }
        catch (Exception e)
        {
            Log.Error(ErrorCodes.WriteThumbprintsError, e.Message);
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
        LogVerboseInfoToStdOut = false;

        Initialize(nameof(WriteThumbprintsCommand));
        using ITelemetryWatcher w = WatchRun();

        ArgumentNullException.ThrowIfNull(ThumbprintsFolderPath);

        int returnCode = default;
        try
        {
            CompositionRoot compositionRoot = new();
            compositionRoot.Initialize();

            returnCode = Writethumbprints(compositionRoot.ScenarioProvider, compositionRoot.CertificateInfoProvider, compositionRoot.ThumbprintProvider) ?
                ExitCode_Success : (int)ErrorCodes.WriteThumbprintsError;
            if (returnCode != ExitCode_Success)
            {
                Log.Error(ErrorCodes.WriteThumbprintsError, "Signer.exe failed to write thumbprints.");
            }
        }
        catch (Exception e)
        {
            Log.Error(ErrorCodes.UnhandledException, $"Unhandled exception when running command {nameof(WriteThumbprintsCommand)}");
            Log.Exception(ErrorCodes.UnhandledException, e);
        }

        return LogTelemetrySummary(nameof(WriteThumbprintsCommand), exitCode: returnCode);
    }
}