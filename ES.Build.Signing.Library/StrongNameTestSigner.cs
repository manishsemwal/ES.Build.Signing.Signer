// <copyright file="StrongNameTestSigner.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Library;

using System.Diagnostics;

/// <summary>
/// The SN strong name test signer.
/// </summary>
public sealed class StrongNameTestSigner : IStrongNameTestSign
{
    private readonly IKeyPathProvider KeyPathProvider;
    private readonly IProcessHelper ProcessHelper;
    private readonly IStrongNameTestVerifier StrongNameTestVerifier;
    private readonly ISigningTelemetry SigningTelemetry;
    private readonly ISnPathProvider SnPathProvider;

    /// <summary>
    /// Initializes a new instance of the <see cref="StrongNameTestSigner"/> class.
    /// </summary>
    /// <remarks>The signer executable does not need to be a full path, as this will be set up by the URT environment.</remarks>
    public StrongNameTestSigner(
        IKeyPathProvider pathProvider,
        IProcessHelper processHelper,
        IStrongNameTestVerifier testVerifier,
        ISigningTelemetry signingTelemetry,
        ISnPathProvider snPathProvider)
    {
        KeyPathProvider = pathProvider;
        ProcessHelper = processHelper;
        StrongNameTestVerifier = testVerifier;
        SigningTelemetry = signingTelemetry;
        SnPathProvider = snPathProvider;
    }

    /// <summary>
    /// Signs the specified files with the provided key.
    /// </summary>
    /// <param name="key">The key to sign the files with.</param>
    /// <param name="signInfos">Data required to sign files.</param>
    /// <param name="signingType">The signing level to sign with.</param>
    /// <returns>True if the files were successfully signed, false otherwise.</returns>
    /// <remarks>The key is the path to an SNK file to sign the files with.</remarks>
    public bool StrongNameSign(string key, List<SignInfo> signInfos, SigningType signingType)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            throw new ArgumentException("Key is null or whitespace.", nameof(key));
        }

        string keyPath = KeyPathProvider.GetKeyPath(key);
        if (!RetryFileHelper.FileExists(keyPath))
        {
            throw new FileNotFoundException("Unable to find key file.", keyPath);
        }

        if (signInfos.IsNullOrEmpty())
        {
            Log.Error(ErrorCodes.StrongNameSignError, $"No files to sign. Please see '{LogConstants.SigningWiki}' for help.");
            return false;
        }

        List<string> nonExistantFiles = signInfos.Select(signinfo => signinfo.FileName).Where(fileName => !RetryFileHelper.FileExists(fileName)).ToList();
        if (nonExistantFiles.Count != 0)
        {
            Log.Error(ErrorCodes.FileAccessError, $"Unable to find or access the following files: {Environment.NewLine + string.Join(Environment.NewLine, nonExistantFiles)}");
            return false;
        }

        bool isCompleted = true;
        if (Variables.FeatureFlag?.HasFeature(SigningFeature.SequentialSigning) == true)
        {
            isCompleted = StrongNameSignHelperSequential(signInfos, keyPath, signingType);
        }
        else
        {
            isCompleted = StrongNameSignHelperParallel(signInfos, keyPath, signingType);
        }

        return isCompleted;
    }

    private bool StrongNameSignHelperSequential(List<SignInfo> signInfos, string keyPath, SigningType signingType)
    {
        bool isCompleted = true;
        foreach (SignInfo signInfo in signInfos)
        {
            if (!VerifyAndSignFile(signInfo.FileName, keyPath, signingType))
            {
                isCompleted = false;
                break;
            }
        }

        return isCompleted;
    }

    private bool StrongNameSignHelperParallel(List<SignInfo> signInfos, string keyPath, SigningType signingType)
    {
        ParallelLoopResult parallelLoopResult = ParallelSafe.ForEach(
            signInfos,
            2,
            TimeSpan.FromHours(3),
            (signInfo, loopState) =>
            {
                if(!VerifyAndSignFile(signInfo.FileName, keyPath, signingType))
                {
                    loopState.Break();
                }
            });

        return parallelLoopResult.IsCompleted;
    }

    private bool VerifyAndSignFile(string fileName, string keyPath, SigningType signingType)
    {
        if (!StrongNameTestVerifier.VerifyFileSigned(fileName))
        {
            Log.Info($"Attempting to strong name sign file '{fileName}' with key '{keyPath}'...");
            if (!SignFile(keyPath, fileName, signingType))
            {
                return false;
            }
        }
        else
        {
            Log.Info($"File '{fileName}' already has a valid strong name signature. Skipping test sign.");
        }
        return true;
    }

    /// <summary>
    /// Signs the file with the specified key.
    /// </summary>
    /// <param name="key">The key.</param>
    /// <param name="file">The file.</param>
    /// <param name="currentActivity">Activity for event tracing</param>
    /// <returns>True if the file was successfully signed, false otherwise.</returns>
    private bool SignFile(string key, string file, SigningType signingType)
    {
        string? snToolPath = SnPathProvider.SnToolPath();
        if (string.IsNullOrWhiteSpace(snToolPath))
        {
            throw new InvalidOperationException("SN tool path is not defined.");
        }

        string args = $"-TS \"{file}\" \"{key}\"";

        Stopwatch stopWatch = Stopwatch.StartNew();
        // TODO: Pick a reasonable timeout
        ProcessHelperResult result = ProcessHelper.Execute(TimeSpan.MaxValue, snToolPath, args, Log.Info);
        stopWatch.Stop();

        SigningTelemetry.WriteSigningToolInvocationTelemetry(
            SigningTool.Sn,
            signingType,
            result.Succeeded,
            result.ReturnCode,
            stopWatch.Elapsed,
            1,
            1,
            1,
            default);

        if (!result.Succeeded)
        {
            if (result.AllStandardOutputLines.Count != 0)
            {
                string? allConsoleOutputLines = string.Join(Environment.NewLine, result.AllStandardOutputLines);
                Log.Error(ErrorCodes.StrongNameSignError, $"{nameof(SignFile)} console output:{Environment.NewLine}{allConsoleOutputLines}");
            }

            Log.Error(ErrorCodes.StrongNameSignError, $"StrongName test signing failed for '{result.ExecutablePath} {result.Arguments}'");
        }

        return result.Succeeded;
    }
}