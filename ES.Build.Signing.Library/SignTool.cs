// <copyright file="SignTool.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

// Ignore Spelling: Authenticode Thumbprint

namespace ES.Build.Signing.Library;

using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Security.Cryptography.X509Certificates;

//using System.IO; Use Long versions of Path, Directory, and File

/// <summary>
/// The SignTool.exe test signer.
/// </summary>
public sealed class SignTool(
    IProcessHelper ProcessExec,
    ISigningTelemetry SigningTelemetry,
    IAuthenticodeEsrpSign AuthenticodeESRP,
    IThumbprintProvider ThumbProvider,
    IToolWrapperFactory ToolWrapperFactory) : IAuthenticodeTestSign, IAuthenticodeFlightSign
{
    private readonly TimeSpan SigningToolProcessTimeout = TimeSpan.FromMinutes(30);

    private enum FileInUseErrors
    {
        None,
        InUseFoundUser,
        InUseNoUserFound,
    }

    private const int SignOperationRetryDelayInMilliseconds = 250;
    private const int SignToolMaxAttempts = 2;

    /// <summary>
    /// Gets the test signing tool path.
    /// </summary>
    public string? SignToolPath { get; } = Variables.SignToolPath;

    /// <summary>
    /// Signs the specified files with the information provided in the scenario handle.
    /// </summary>
    /// <param name="scenarioHandle">The scenario handle.</param>
    /// <param name="signInfos">Data required to sign files.</param>
    /// <returns>
    /// True if the files were successfully signed, false otherwise.
    /// </returns>
    /// <remarks>This implementation will test sign the files, as this class handles both test signing and flight signing.</remarks>
    public bool AuthenticodeSign(ScenarioHandle scenarioHandle, List<SignInfo> signInfos)
    {
        // Validate inputs
        _ = scenarioHandle ?? throw new ArgumentNullException(nameof(scenarioHandle));
        _ = signInfos ?? throw new ArgumentNullException(nameof(signInfos));

        if (signInfos.Count == 0)
        {
            Log.Error(ErrorCodes.SignToolError, $"No files to sign. Please see '{LogConstants.SigningWiki}' for help.");
            return false;
        }

        List<string> nonExistantFiles = signInfos.Select(signinfo => signinfo.FileName).Where(fileName => !RetryFileHelper.FileExists(fileName)).ToList();
        if (nonExistantFiles.Count != 0)
        {
            Log.Error(ErrorCodes.FileAccessError, $"Unable to find or access the following files: {Environment.NewLine + string.Join(Environment.NewLine, nonExistantFiles)}");
            return false;
        }

        if (scenarioHandle.CertificateInfos.Count == 0)
        {
            throw new ArgumentNullException(nameof(scenarioHandle), "The provided ScenarioHandle had no CertificateInfos.");
        }

        IToolWrapper signingTool = ToolWrapperFactory.GetSigningTool(scenarioHandle, SigningTelemetry);

        bool testSignSuccessful = true;
        Stopwatch testSignStopwatch = Stopwatch.StartNew();
        IOrderedEnumerable<CertificateInfo> certificateInfos =
            scenarioHandle.CertificateInfos.OrderBy(certificate => certificate.HashAlgorithm);

        // If we need to sign the files with more than one certificate, we need to add an extra flag to subsequent
        // command lines certificates after the first.
        bool additionalSignature = false;

        string? expectedStoreName = Variables.TestCertificatesStoreName ?? CertStoreNames.Test;
        SignCertificateFileAndStoreWrapper certStoreWrapper = new();
        X509Certificate2Collection? storeCerts = null;  // These collections will be populated by ThumprintProvider if needed.
        X509Certificate2Collection? backupCerts = null;
        int fallbackCount = 0;
        foreach (CertificateInfo certificateInfo in certificateInfos)
        {
            string thumbprint = ThumbProvider.GetTestCertThumbprint(certificateInfo, storeCerts, backupCerts, out string? storeName, expectedStoreName);
            storeName ??= expectedStoreName;
            fallbackCount += !storeName.EqualsIgnoreCase(expectedStoreName) ? 1 : 0;
            if (!ExecuteCertificateInfo(thumbprint, storeName, certificateInfo, signInfos, scenarioHandle, signingTool, additionalSignature))
            {
                return false;
            }

            additionalSignature = true;
        }

        if (fallbackCount > 0)
        {
            Log.Info($"Fallback to '{CertStoreNames.My}' store for {fallbackCount} of {certificateInfos.Count()} certificates");
        }

        return testSignSuccessful;
    }

    private bool ExecuteCertificateInfo(
        string thumbprint,
        string storeName,
        CertificateInfo certificateInfo,
        List<SignInfo> signInfos,
        ScenarioHandle scenarioHandle,
        IToolWrapper signingTool,
        bool additionalSignature)
    {
        signingTool.Prepare(certificateInfo, thumbprint, storeName);

        // Process the files to sign for each CertificateInfo -- Succeeds only if the parallel loop doesn't break
        bool testSignSuccessful = Variables.FeatureFlag?.HasFeature(SigningFeature.SequentialSigning) == true
            ? ProcessAuthenticodeHelperSequential(signInfos, scenarioHandle, signingTool, additionalSignature, out bool certMissing)
            : ProcessAuthenticodeHelperParallel(signInfos, scenarioHandle, signingTool, additionalSignature, out certMissing);

        // If the certificate was not found in the specified store, retry with the My store
        if (!testSignSuccessful && certMissing && storeName != CertStoreNames.My)
        {
            Log.Info($"Certificate not found in store {storeName}. Retrying with store '{CertStoreNames.My}'.");
            testSignSuccessful = ExecuteCertificateInfo(thumbprint, storeName, certificateInfo, signInfos, scenarioHandle, signingTool, additionalSignature);
        }

        signingTool.Cleanup();
        return testSignSuccessful;
    }

    private bool ProcessAuthenticodeHelperParallel(
        List<SignInfo> signInfos,
        ScenarioHandle scenarioHandle,
        IToolWrapper signingTool,
        bool additionalSignature,
        out bool certMissing)
    {
        // Overall timeout for the authenticode command signing multiple files.
        // This helps if the hang is not in the signing tool process execution but somewhere in Parallel.ForEach itself.
        TimeSpan commandTimeout = (SigningToolProcessTimeout * SignToolMaxAttempts) + TimeSpan.FromMinutes(5);
        using CancellationTokenSource cts = new();
        cts.CancelAfter(commandTimeout);
        certMissing = false;

        ParallelLoopResult parallelLoopResult = default;
        try
        {
            bool certMissingInternal = false;
            parallelLoopResult = ParallelSafe.ForEachWithCancellation(
            signInfos,
            (signInfo, loopState) =>
            {
                if (!ProcessAuthenticodeHelperCommon(
                    signInfo,
                    scenarioHandle,
                    signingTool,
                    additionalSignature,
                    out bool cm))
                {
                    certMissingInternal = cm;
                    loopState.Break();
                }
            },
            cts.Token);
            certMissing = certMissing || certMissingInternal;
        }
        catch (OperationCanceledException e)
        {
            throw new SignerException($"Signing has exceeded timeout of {commandTimeout} and has likely hung in an unrecoverable state.", e);
        }

        return parallelLoopResult.IsCompleted;
    }

    private bool ProcessAuthenticodeHelperSequential(
        List<SignInfo> signInfos,
        ScenarioHandle scenarioHandle,
        IToolWrapper signingTool,
        bool additionalSignature,
        out bool certMissing)
    {
        bool isCompleted = true;
        certMissing = false;
        foreach (SignInfo signInfo in signInfos)
        {
            if (!ProcessAuthenticodeHelperCommon(
                signInfo,
                scenarioHandle,
                signingTool,
                additionalSignature,
                out certMissing))
            {
                isCompleted = false;
                break;
            }
        }

        return isCompleted;
    }

    private bool ProcessAuthenticodeHelperCommon(
        SignInfo signInfo,
        ScenarioHandle scenarioHandle,
        IToolWrapper signingTool,
        bool additionalSignature,
        out bool certMissing)
    {
        string fileArgument = signingTool.GenerateTestSignCommandArguments(signInfo, additionalSignature);
        int attempts = 1;
        Stopwatch stopWatch = Stopwatch.StartNew();
        ProcessHelperResult result = InvokeSigningTool(signInfo, attempts, signingTool, fileArgument);
        certMissing = false;

        while (!result.Succeeded && ++attempts <= SignToolMaxAttempts)
        {
            certMissing = signingTool.IsCertStoreError(result);
            if (certMissing)
            {
                break;
            }

            FileInUseErrors handleCheckResult = HandleCheckForFile(signInfo.FileName, result.OutputErrorLines);
            if (handleCheckResult == FileInUseErrors.InUseNoUserFound)
            {
                Thread.Sleep(SignOperationRetryDelayInMilliseconds);
                Log.Warning($"Retrying sign operation due to file in use error for {signInfo.FileName}");
                result = InvokeSigningTool(signInfo, attempts, signingTool, fileArgument);
            }
            // Retry if the process was killed due to hang or any unknown failure.
            else if (result.ReturnCode == OptionsParser.ExitCode_UnknownFailure)
            {
                Log.Warning("Retrying sign operation due to unknown failure or possible hang.",
                    [new("ReturnCode", result.ReturnCode.ToString()), new("File", signInfo.FileName)]);
                result = InvokeSigningTool(signInfo, attempts, signingTool, fileArgument);
            }
            else if (signingTool.ToolName.EqualsIgnoreCase(GenericConstants.CoseToolName) &&
                (result.ReturnCode == (int)ErrorCodes.CoseSignEmptySourceFileError || result.OutputErrorLines.Contains("The payload to sign is empty.")))
            {
                Thread.Sleep(SignOperationRetryDelayInMilliseconds);
                Log.Warning("Retrying sign operation due to payload empty error.",
                    [
                        new("ReturnCode", result.ReturnCode.ToString()),
                        new("File", signInfo.FileName),
                        new("FileLength", new FileInfo(signInfo.FileName).Length.ToString())
                    ]);
                result = InvokeSigningTool(signInfo, attempts, signingTool, fileArgument);
            }
            else if (result.ReturnCode == (int) ErrorCodes.WIN32_ERROR_SXS_CANT_GEN_ACTCTX)
            {
                Thread.Sleep(SignOperationRetryDelayInMilliseconds);
                Log.Warning("Retrying sign operation due to Win32Exception side-by-side configuration error.",
                    [
                        new("ReturnCode", result.ReturnCode.ToString()),
                        new("File", signInfo.FileName)
                    ]);
                result = InvokeSigningTool(signInfo, attempts, signingTool, fileArgument);
            }
            else
            {
                // Signing failed due to a valid reason. Break out of the retry loop.
                break;
            }
        }

        if (!result.Succeeded)
        {
            // log failed tool command first
            Log.Error(
                ErrorCodes.SignToolError,
                $"Authenticode test signing failed for '{result.ExecutablePath} {StripPasswordFromArgumentString(result.Arguments)}' {result.ReturnCode}");

            // Explain an ambiguous VsixSignTool error code if it comes up
            if (result.AllStandardOutputLines.FirstOrDefault(x => x.Contains("8051100f")) is not null)
            {
                Log.Error(
                ErrorCodes.SignToolError,
                    $"Signer was told to sign the file {signInfo.FileName} with scenario {scenarioHandle?.Scenario?.Name} but it is not a valid VSIX file.");
            }

            // Show console output from the signing tool
            if (result.AllStandardOutputLines.Count != 0)
            {
                string? allConsoleOutputLines = StripPasswordFromArgumentString(string.Join(Environment.NewLine, result.AllStandardOutputLines));
                Log.Error(ErrorCodes.SignToolError, $"{nameof(AuthenticodeSign)} console output:{Environment.NewLine}{allConsoleOutputLines}");
            }

            return false; // If we failed to sign one of the files, abort signing all of them, as it no longer matters.
        }

        stopWatch.Stop();
        Log.InfoTelemetry("TestSignFileTime", mvp: [new MVP(nameof(stopWatch.ElapsedMilliseconds), Convert.ToDouble(stopWatch.ElapsedMilliseconds))]);
        return true;
    }

    /// <summary>
    /// Thin wrapper for picking signing tooling.
    /// </summary>
    /// <param name="scenarioHandle">The scenario handle.</param>
    /// <param name="signInfos">Data required to sign files.</param>
    /// <returns>
    /// True if the files were successfully signed, false otherwise.
    /// </returns>
    public bool AuthenticodeDigestSign(ScenarioHandle scenarioHandle, List<SignInfo> signInfos)
    {
        ArgumentNullException.ThrowIfNull(scenarioHandle, nameof(scenarioHandle));
        ArgumentNullException.ThrowIfNull(signInfos, nameof(signInfos));

        return AuthenticodeESRP.AuthenticodeSign(scenarioHandle, signInfos);
    }

    /// <summary>
    /// Determines whether configured to perform flight signing.
    /// </summary>
    /// <returns>True if the environment is configured, false otherwise.</returns>
    [SuppressMessage("Microsoft.Performance", "CA1822", Justification = "Part of interface for testing")]
    public bool IsEnvironmentFlightSignConfigured()
    {
        const string EnvTrueValue = "1";
        string? windowsFlightSign = Variables.BuildSignedWithPrsFlightCert;
        return EnvTrueValue.DefinedAndEqual(windowsFlightSign);
    }

    /// <summary>
    /// For some reason Handle.exe does not produce output when run through ProcessHelper
    /// without being wrapped in a cmd.exe instance and output pipped to a temp file.
    /// </summary>
    /// <param name="fileName"></param>
    /// <param name="errorLines"></param>
    private FileInUseErrors HandleCheckForFile(string fileName, List<string> errorLines)
    {
        if (!errorLines.Any(t => t.Contains("The file is being used by another process.")))
        {
            return FileInUseErrors.None;
        }

        FileInUseErrors returnValue = FileInUseErrors.InUseNoUserFound;

        //Get the list of all files if the file is part of a group of hardlinks
        List<string> filesToScan = HardlinkSupport.HardlinkSiblings(fileName);

        if (filesToScan.Count != 1)
        {
            Log.Info($"File '{fileName}' has hardlink to the following names:'{string.Join("', '", filesToScan)}'");
        }

        foreach (string file in filesToScan)
        {
            ProcessHelperResult result = ProcessExec.Execute(
                TimeSpan.MaxValue, // TODO: Pick a reasonable timeout
                Variables.HandleExePath ?? string.Empty,
                Variables.ExpandVariables(@"/accepteula /nobanner " + file),
                Log.Info);

            if (result.AllStandardOutputLines.Count != 0)
            {
                string? allConsoleOutputLines = string.Join(Environment.NewLine, result.AllStandardOutputLines);
                Log.Info($"{nameof(HandleCheckForFile)} console output:{Environment.NewLine}{allConsoleOutputLines}");
            }

            if (result.Succeeded)
            {
                if (!result.AllStandardOutputLines.Contains("No matching handles found."))
                {
                    returnValue = FileInUseErrors.InUseFoundUser;
                }
            }
            else
            {
                Log.Error(ErrorCodes.HandleError, "Errors while running handle.exe");
            }
        }

        return returnValue;
    }

    /// <summary>
    /// Gets the name of the file where a certificate thumbprint is stored.
    /// </summary>
    /// <param name="certificateDetails">A CertificateInfo that specifies the certificate to check.</param>
    /// <returns>The file name</returns>
    public static string GetThumbprintFileName(CertificateInfo certificateDetails)
    {
        ArgumentNullException.ThrowIfNull(certificateDetails);
        ArgumentNullException.ThrowIfNull(certificateDetails.Subject, nameof(certificateDetails));

        string subject = certificateDetails.Subject?.ToString() ?? string.Empty;
        string ekus = string.Join("_", certificateDetails.Ekus.Select(eku => eku.Type).ToList());
        string fileName = string.Concat(subject, "_", ekus, ".txt");

        return fileName.ToUpperInvariant();
    }

    /// <summary>
    /// Removes the plain text password from an argument string.
    /// </summary>
    /// <param name="text">The argument string.</param>
    /// <returns>The modified string</returns>
    public static string StripPasswordFromArgumentString(string? text)
    {
        string[] parts = text?.Split(' ') ?? [];
        for (int i = 0; i < parts.Length; i++)
        {
            if (parts[i].DefinedAndEqual(@"/p"))
            {
                parts[i + 1] = @"<PASSWORD>";
            }
        }

        return string.Join(" ", parts);
    }

    private ProcessHelperResult InvokeSigningTool(
        SignInfo signInfo, int attempts, IToolWrapper signingTool, string fileArgument)
    {
        Stopwatch stopWatch = Stopwatch.StartNew();
        ProcessHelperResult result = ProcessExec.Execute(SigningToolProcessTimeout, signingTool.ToolPath, fileArgument, signingTool.TraceFunction, true, false);
        stopWatch.Stop();

        SigningTelemetry.WriteSigningToolInvocationTelemetry(
            SigningTool.SignTool,
            signInfo.SigningType,
            result.Succeeded,
            result.ReturnCode,
            stopWatch.Elapsed,
            1,
            attempts,
            SignToolMaxAttempts,
            default);

        return result;
    }
}