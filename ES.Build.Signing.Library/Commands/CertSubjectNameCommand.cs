// <copyright file="CertSubjectNameCommand.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Library;

using System.ComponentModel;

/// <summary>
/// Command line options to get a certificate subject name.
/// </summary>
[Description("Get the subject name for a signing scenario.")]
[VerbName("certsubjectname")]
[SupportSpaceAsOptionValueSeparator]
public sealed class CertSubjectNameCommand : TelemetryOptionsBase
{
    /// <summary>
    /// Gets or sets the name of the scenario to retrieve certificates for.
    /// </summary>
    /// <remarks>
    /// THIS IS A CRITICAL SUMMARY EVENT, DO NOT REMOVE CATEGORY
    /// </remarks>
    [Description("The name of the scenario to get the cert subject for.")]
    [Aliases(OptionsConstants.ScenarioOption)]
    [Category(OptionsConstants.SummaryEvent)]
    public string? ScenarioName { get; set; }

    /// <summary>
    /// This is the method that gets called once arguments are fully parsed.
    /// </summary>
    /// <returns>The exit code for the command - zero is success.</returns>
    protected override int Run()
    {
        LogVerboseInfoToStdOut = false;
        Initialize(nameof(CertSubjectNameCommand));
        using ITelemetryWatcher w = WatchRun();

        if (ScenarioName is null)
        {
            Log.Error(ErrorCodes.UnsupportedOptions, $"The {nameof(ScenarioName)} parameter is required.");
            return LogTelemetrySummary(nameof(CertSubjectNameCommand), (int)ErrorCodes.UnsupportedOptions);
        }

        ErrorCodes returnCode = ErrorCodes.None;
        try
        {
            ScenarioDescription description = new(ScenarioName);

            IScenarioHandleFactory factory = new ScenarioHandleFactory();
            ScenarioHandle handle = factory.Create(description);

            CertificateInfo? certificateInfo = handle.CertificateInfos.OrderBy(certificate => certificate.HashAlgorithm).FirstOrDefault();
            if (certificateInfo?.Subject is not null)
            {
                Log.InfoCommandOutput(certificateInfo.Subject.ToString());
            }
        }
        catch (Exception e)
        {
            Log.Error(ErrorCodes.UnhandledException, $"Unhandled exception when running command {nameof(CertSubjectNameCommand)}");
            Log.Exception(ErrorCodes.UnhandledException, e);
            returnCode = ErrorCodes.UnhandledException;
        }

        return LogTelemetrySummary(nameof(CertSubjectNameCommand), (int)returnCode);
    }
}