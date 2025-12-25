// <copyright file="SigningTelemetry.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

// Ignore Spelling: backoff

namespace ES.Build.Signing.Library;

/// <summary>
/// A class defining a SigningTelemetry writer
/// </summary>
public sealed class SigningTelemetry : ISigningTelemetry
{
    /// <summary>
    /// Emits telemetry about the invocation of a signing tool
    /// </summary>
    /// <param name="tool">Tool used</param>
    /// <param name="signingType">Signing type</param>
    /// <param name="succeeded">Whether or not the tool succeeded</param>
    /// <param name="returnCode">The return code</param>
    /// <param name="runTime">Runtime of the tool</param>
    /// <param name="fileNum">Number of files signed</param>
    /// <param name="currentAttempt">The attempt number of this invocation</param>
    /// <param name="maximumAttempts">The maximum number of attempts before failing out</param>
    /// <param name="backoffTime">Amount of time before the next attempt is made</param>
    public void WriteSigningToolInvocationTelemetry(
        SigningTool tool,
        SigningType signingType,
        bool succeeded,
        int? returnCode,
        TimeSpan runTime,
        int fileNum,
        int currentAttempt,
        int maximumAttempts,
        TimeSpan backoffTime)
    {
        SigningToolInvocationFields fields = new()
        {
            FileNum = fileNum,
            Succeeded = succeeded,
            ReturnCode = returnCode ?? int.MinValue,
            RunTime = (int)runTime.TotalMilliseconds,
            CurrentAttempt = currentAttempt,
            MaximumAttempts = maximumAttempts,
            BackoffTime = (int)backoffTime.TotalMilliseconds
        };

        Log.UpsertToSummary(new KVP($"SigningToolInvocation", fields.ToString()));
        Log.UpsertToSummary(new KVP($"SigningApi", tool switch { SigningTool.SignTool => "Local", _ => tool.ToString() }));
        Log.UpsertToSummary(new KVP($"SigningType", fields.SigningType));
    }

    /// <summary>
    /// Emits telemetry about a signing operation
    /// </summary>
    /// <param name="filePaths">Files signed</param>
    /// <param name="signingType">The signing type</param>
    /// <param name="scenarioName">Signing scenario used</param>
    /// <param name="runTime">Runtime of the operation</param>
    public void WriteSigningOperationTelemetry(
        List<string> filePaths,
        SigningType signingType,
        string? scenarioName,
        TimeSpan runTime)
    {
        const double MB = 1024 * 1024;

        if (runTime.TotalMilliseconds != 0 && filePaths.Count != 0)
        {
            double totalMegaBytes = 0;
            int totalFoundFiles = 0;

            foreach (string filePath in filePaths)
            {
                FileInfo fileInfo = new(filePath);
                if (fileInfo.Exists)
                {
                    totalFoundFiles++;
                    totalMegaBytes += (double)fileInfo.Length / MB;
                }
            }

            const string prefix = $"SignOperation";
            Log.UpsertToSummary(new MVP($"{prefix}_TotalMegaBytes", totalMegaBytes));
            Log.UpsertToSummary(new MVP($"{prefix}_TotalFiles", totalFoundFiles));
            Log.UpsertToSummary(new MVP($"{prefix}_TotalMS", runTime.TotalMilliseconds));
            Log.UpsertToSummary(new MVP($"{prefix}_MSPerMegaByte", runTime.TotalMilliseconds / totalMegaBytes));
            Log.UpsertToSummary(new MVP($"{prefix}_MSPerFile", runTime.TotalMilliseconds / totalFoundFiles));

            Log.UpsertToSummary(new KVP($"{prefix}_FilePaths", string.Join(";", filePaths)));
        }
    }
}