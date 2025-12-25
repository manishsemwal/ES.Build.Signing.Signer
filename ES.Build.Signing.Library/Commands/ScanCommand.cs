// <copyright file="ScanCommand.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Library;

using System;
using System.ComponentModel;
using ES.Build.Signing.Data.Extensions;

/// <summary>
/// Command line options to handle scan related taks for signing.
/// </summary>
[Description("Scan support via EsrpClient")]
[VerbName("scan")]
[SupportSpaceAsOptionValueSeparator]
public sealed class ScanCommand : TelemetryOptionsBase
{
    /// <summary>
    /// Gets or sets the files to scan.
    /// </summary>
    [Description("The files to scan, or input files if the /InputFile or /i option is true.")]
    [Aliases(OptionsConstants.FilesOption)]
    [Category(OptionsConstants.SummaryEvent)]
    public string[]? Files { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the files are input files whose contents should be consumed instead.
    /// </summary>
    [Description("If this is specified, the files provided in the files option contain the list of files to be scanned, one per line. These files should not be scanned themselves.")]
    [DefaultValue(false)]
    [Aliases(OptionsConstants.InputFileOption)]
    [Category(OptionsConstants.SummaryEvent)]
    public bool InputFile { get; set; }


    /// <summary>
    /// Gets or sets the type of the signing to perform.
    /// </summary>
    [Description("The type of signing to perform. Defaults to environment configuration.")]
    [DefaultValue(null)]
    [Aliases(OptionsConstants.SigningTypeOption)]
    [Category(OptionsConstants.SummaryEvent)]
    public string? SigningType { get; set; }

    /// <summary>
    /// This is the method that gets called once arguments are fully parsed.
    /// </summary>
    /// <returns>The exit code for the command - zero is success.</returns>
    protected override int Run()
    {
        Initialize(nameof(ScanCommand));
        using ITelemetryWatcher w = WatchRun();

        int returnCode = RunCommand();

        return LogTelemetrySummary(nameof(ScanCommand), exitCode: returnCode);
    }

    internal int RunCommand()
    {

        int returnCode = default;
        List<string> filesToScan = new();

        try
        {
            // Production signing is the only time when we should do scanning as its the only time we currently need EO attestations for FCIB Scans
            // Check for passed 'SigningType' option.
            SigningType? signingType = null;
            if (Enum.TryParse(SigningType, ignoreCase: true, result: out SigningType parsedSigningType))
            {
                signingType = parsedSigningType.SanitizeSigningType();
                if (signingType != Data.Enums.SigningType.ReleaseSignAlways)
                {
                    Log.Info("Skip Scan as it's performed only for production signing.");
                    return returnCode;
                }
            }

            if (!Variables.EsrpScanningEnabled)
            {
                Log.Info($"Esrp scanning not enabled for esrp client.");
                return returnCode;
            }

            if (Files is null || Files.Length == 0)
            {
                Log.Error(ErrorCodes.UnsupportedOptions, $"Cannot {nameof(ScanCommand)}. Expected {nameof(Files)}, but it was null");
                return returnCode;
            }

            if (!InputFile)
            {
                filesToScan = Files.ToList();
            }
            else
            {
                foreach (string file in Files)
                {
                    filesToScan.AddRange(RetryFileHelper.ReadAllLines(file, Log.InfoTelemetry).Where(line => !string.IsNullOrWhiteSpace(line)));
                }
            }

            for (int index = 0; index < filesToScan.Count; index++)
            {
                // Remove any prepended \\?\
                if (filesToScan[index].StartsWith(GenericConstants.LongPathPrefix, StringComparison.OrdinalIgnoreCase))
                {
                    filesToScan[index] = filesToScan[index].Remove(0, GenericConstants.LongPathPrefix.Length);
                }

                // Make sure the file paths are absolute file paths not relative paths.  MsBuild
                // entry path does this for us which is why we do it here and not in the common
                // code
                filesToScan[index] = Path.GetFullPath(filesToScan[index]);
            }

            CompositionRoot compositionRoot = new();
            compositionRoot.Initialize();

            SigningType actualType = SigningTypeResolver.ResolveSigningType(
                signingType, compositionRoot.PrsIdProvider, compositionRoot.AuthenFlightSign, compositionRoot.AuthenReleaseSign);

            // Production signing is the only time when we should do scanning as its the only time we currently need EO attestations for FCIB Scans
            // Check after resolving signing type from signing policy name.
            if (actualType != Data.Enums.SigningType.ReleaseSignAlways)
            {
                Log.Info("Skip Scan as it's performed only for production signing.");
                return returnCode;
            }

            IAuthenticodeEsrpSign esrpSign = compositionRoot.EsrpSigner;

            List<string> distinctFiles = filesToScan.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            if (distinctFiles.Count != filesToScan.Count)
            {
                Log.Info("EsrpScan::Scan files list contains duplicates");
                List<string> orderedFiles = [.. filesToScan.OrderBy(file => file)];

                for (int index = 0; index < orderedFiles.Count - 1; index++)
                {
                    if (string.Equals(
                            orderedFiles[index],
                            orderedFiles[index + 1],
                            StringComparison.OrdinalIgnoreCase))
                    {
                        // Use TraceInfomation as TraceWarning would be a build break.
                        Log.Info($"File '{orderedFiles[index]}' and '{orderedFiles[index + 1]}' seen as duplicates");
                    }
                }
            }

            if (esrpSign.EsrpScan(distinctFiles))
            {
                Log.Info("Scan completed with no malware detected");
            }
            else
            {
                Log.Info("Scan completed with potential malware detected");
                returnCode = (int)ErrorCodes.ESRPScanMalwareFoundError;
            }
        }
        catch(ScanningException scanningException)
        {
            Log.Error(scanningException.ErrorCodes, $"EsrpClient Scan returned the following error: {scanningException.ErrorCodes}");
            returnCode = (int)scanningException.ErrorCodes;
        }
        catch (Exception e)
        {
            Log.Error(ErrorCodes.UnhandledException, $"Unhandled exception when running command {nameof(ScanCommand)}");
            Log.Exception(ErrorCodes.UnhandledException, e);
            returnCode = (int)ErrorCodes.UnhandledException;
        }

        Log.Info($"Signer.exe {nameof(ScanCommand)} will return exit code '{returnCode}' for files '{string.Join(";", filesToScan.Select(f => f))}'.");
        return returnCode;
    }
}