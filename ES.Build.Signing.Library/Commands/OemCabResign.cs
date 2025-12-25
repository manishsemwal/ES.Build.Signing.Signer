// <copyright file="OemCabResign.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

// Ignore Spelling: Util

namespace ES.Build.Signing.Library;

using System.ComponentModel;
using System.Diagnostics;
using ES.Build.Signing.Library.OemCabResign;

/// <summary>
/// Command line options to perform cab resign.
/// </summary>
[Description(@"Oem Cab Resigning tool")]
[VerbName("CabResign")]
[SupportSpaceAsOptionValueSeparator]
public sealed class CabResign : TelemetryOptionsBase
{
    /// <summary>
    /// Gets or sets the list of complete path of files to send to PRSS for signing.
    /// </summary>
    [Description("The comma separated list file of cabs to resign")]
    [Aliases("si")]
    [SplitOn(",")]
    [Category(OptionsConstants.SummaryEvent)]
    public string[] OemCabs { get; set; } = [];

    /// <summary>
    /// Gets or sets the destination folder path for signed cabs.
    /// </summary>
    [Description("Destination path of signed cabs")]
    [Aliases("dest")]
    public string? Destination { get; set; }

    /// <summary>
    /// Gets or sets the oem scenario to resign cab with.
    /// </summary>
    /// <remarks>
    /// THIS IS A CRITICAL SUMMARY EVENT, DO NOT REMOVE CATEGORY
    /// </remarks>
    [Description("Oem scenario to resign cab with")]
    [Aliases("os")]
    [DefaultValue(OptionsConstants.OemScenario)]
    [Category(OptionsConstants.SummaryEvent)]
    public string? OemScenario { get; set; }

    /// <summary>
    /// Gets or sets the path to hashutil tool.
    /// </summary>
    [Description("Path to hashutil")]
    [Aliases("hu")]
    [DefaultValue(null)]
    public string? HashUtilPath { get; set; }

    /// <summary>
    /// Gets or sets the path to makecat tool.
    /// </summary>
    [Description("Path to makecat.exe")]
    [Aliases("mc")]
    [DefaultValue(null)]
    public string? MakeCatPath { get; set; }

    /// <summary>
    /// Gets or sets the path to pkgsigntool.
    /// </summary>
    [Description("Path to pkgsigntool.exe")]
    [Aliases("pst")]
    [DefaultValue(null)]
    public string? PkgSignToolPath { get; set; }

    /// <summary>
    /// Initialize the logger, telemetry and other common functionality.
    /// </summary>
    /// <param name="commandName">The command name</param>
    protected override void Initialize(string commandName)
    {
        base.Initialize(commandName);

        string externalToolsDir = Path.Combine(TheWaysDir, "external");
        HashUtilPath ??= Path.Combine(externalToolsDir, "hashutil", "hashutil.exe");
        MakeCatPath ??= Path.Combine(externalToolsDir, "desktopsigningtools", "makecat.exe");
        PkgSignToolPath ??= Path.Combine(NTTree, "imagingtools", "pkgsigntool.exe");
    }

    /// <summary>
    /// Calls OemResignLib.
    /// </summary>
    /// <returns>Process exit code</returns>
    protected override int Run()
    {
        Initialize(nameof(CabResign));
        using ITelemetryWatcher w = WatchRun();

        if (Destination is null)
        {
            Log.Error(ErrorCodes.UnsupportedOptions, $"{nameof(Destination)} is required");
            return (int)ErrorCodes.UnsupportedOptions;
        }
        if (OemScenario is null)
        {
            Log.Error(ErrorCodes.UnsupportedOptions, $"{nameof(OemScenario)} is required");
            return (int)ErrorCodes.UnsupportedOptions;
        }

        int returnCode = default;
        try
        {
            OemCabResignLib oemCabResignLib = new(OemCabs, Destination, OemScenario)
            {
                HashUtilPath = HashUtilPath,
                MakeCatPath = MakeCatPath,
                PkgSignToolPath = PkgSignToolPath,
                UrtrunPath = UrtRunPath,
            };
            Stopwatch stopWatch = Stopwatch.StartNew();
            oemCabResignLib.Resign();
            stopWatch.Stop();
            Log.Info($"Processed {OemCabs.Length} cabs in {stopWatch.Elapsed}");
        }
        catch (Exception e)
        {
            // TODO: Merge Log.Error() and Log.Exception() when new Log API is released.
            Log.Error(ErrorCodes.UnhandledException, $"Unhandled exception when running command {nameof(CabResign)}");
            Log.Exception(ErrorCodes.UnhandledException, e);
            returnCode = (int)ErrorCodes.UnhandledException;
        }

        return LogTelemetrySummary(nameof(CabResign), exitCode: returnCode);
    }
}