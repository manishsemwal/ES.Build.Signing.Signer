// <copyright file="OemInfResign.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

// Ignore Spelling: Infs Util

namespace ES.Build.Signing.Library;

using System.ComponentModel;
using System.Diagnostics;
using ES.Build.Signing.Library.OemCabResign;

/// <summary>
/// Command line options to perform inf resign.
/// </summary>
[Description(@"Oem Inf Resigning tool")]
[VerbName("InfResign")]
[SupportSpaceAsOptionValueSeparator]
public sealed class InfResign : TelemetryOptionsBase
{
    /// <summary>
    /// Gets or sets the path to directory root containing Infs.
    /// </summary>
    [Description("Path to infs folder(s) to resign")]
    [Aliases("si")]
    [Category(OptionsConstants.SummaryEvent)]
    public string? OemInfsPath { get; set; }

    /// <summary>
    /// Gets or sets the destination path of signed Infs.
    /// </summary>
    [Description("Destination path of signed infs")]
    [Aliases("dest")]
    public string? Destination { get; set; }

    /// <summary>
    /// Gets or sets oem scenario to resign Inf with.
    /// </summary>
    /// <remarks>
    /// THIS IS A CRITICAL SUMMARY EVENT, DO NOT REMOVE CATEGORY
    /// </remarks>
    [Description("Oem scenario to resign inf with")]
    [Aliases("os")]
    [DefaultValue(OptionsConstants.OemScenario)]
    public string? OemScenario { get; set; }

    /// <summary>
    /// Gets or sets the path to HashUtil tool.
    /// </summary>
    [Description("Path to hashutil")]
    [Aliases("hu")]
    [DefaultValue(null)]
    public string? HashUtilPath { get; set; }

    /// <summary>
    /// Gets or sets the path to Inf2Cat tool.
    /// </summary>
    [Description("Path to inf2cat.exe")]
    [Aliases("ic")]
    [DefaultValue(null)]
    public string? Inf2CatPath { get; set; }

    /// <summary>
    /// Gets or sets target architecture for signed Inf packages.
    /// </summary>
    [Description("Target Architecture for signed Inf packages")]
    [Aliases("ta")]
    [DefaultValue("x86")]
    public string? InfTargetArch { get; set; }

    /// <summary>
    /// Gets or sets list of filenames that should not be signed.
    /// </summary>
    [Description("List of Filenames that should not be signed")]
    [Aliases("fx")]
    [DefaultValue(null)]
    public string[] FileExceptions { get; set; } = [];

    /// <summary>
    /// Initialize the logger, telemetry and other common functionality.
    /// </summary>
    /// <param name="commandName">The command name</param>
    protected override void Initialize(string commandName)
    {
        base.Initialize(commandName);

        string externalToolsDir = Path.Combine(TheWaysDir, "external");
        HashUtilPath ??= Path.Combine(externalToolsDir, "hashutil", "hashutil.exe");
        Inf2CatPath ??= Path.Combine(externalToolsDir, "inf2cat", "inf2cat.exe");
    }

    /// <summary>
    /// Calls OemResignLib.
    /// </summary>
    /// <returns>Process exit code</returns>
    protected override int Run()
    {
        Initialize(nameof(InfResign));
        using ITelemetryWatcher w = WatchRun();

        if (OemInfsPath is null)
        {
            Log.Error(ErrorCodes.UnsupportedOptions, $"Missing required option: {nameof(OemInfsPath)}");
            return LogTelemetrySummary(nameof(InfResign), exitCode: (int)ErrorCodes.UnsupportedOptions);
        }
        if (Destination is null)
        {
            Log.Error(ErrorCodes.UnsupportedOptions, $"Missing required option: {nameof(Destination)}");
            return LogTelemetrySummary(nameof(InfResign), exitCode: (int)ErrorCodes.UnsupportedOptions);
        }

        int returnCode = default;
        try
        {
            OemInfResignLib oemInfResignLib = new(OemInfsPath, Destination, OemScenario, FileExceptions)
            {
                HashUtilPath = HashUtilPath,
                Inf2CatPath = Inf2CatPath,
                Urtrun64Path = UrtRunPath64,
            };

            Stopwatch stopWatch = Stopwatch.StartNew();
            oemInfResignLib.Resign();
            stopWatch.Stop();
            Log.Info($"Processed all infs found in {stopWatch.Elapsed}");
        }
        catch (Exception e)
        {
            // TODO: Merge Log.Error() and Log.Exception() when new Log API is released.
            Log.Error(ErrorCodes.UnhandledException, $"Unhandled exception when running command {nameof(InfResign)}");
            Log.Exception(ErrorCodes.UnhandledException, e);
            returnCode = (int)ErrorCodes.UnhandledException;
        }

        return LogTelemetrySummary(nameof(InfResign), exitCode: returnCode);
    }
}