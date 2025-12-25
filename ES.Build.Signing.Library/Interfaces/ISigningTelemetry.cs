// <copyright file="ISigningTelemetry.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Library;

/// <summary>
/// An interface defining a SigningTelemetry writer
/// </summary>
public interface ISigningTelemetry
{
    /// <summary>
    /// Emits telemetry about the invocation of a signing tool
    /// </summary>
    /// <param name="tool">Tool used</param>
    /// <param name="succeeded">Whether or not the tool succeeded</param>
    /// <param name="runTime">Runtime of the tool</param>
    /// <param name="fileNum">Number of files signed</param>
    /// <param name="currentAttempt">The attempt number of this invocation</param>
    /// <param name="maximumAttempts">The maximum number of attempts before failing out</param>
    /// <param name="backoffTime">Amount of time before the next attempt is made</param>
    void WriteSigningToolInvocationTelemetry(SigningTool tool, SigningType signingType, bool succeeded, int? returnCode, TimeSpan runTime, int fileNum, int currentAttempt, int maximumAttempts, TimeSpan backoffTime);

    /// <summary>
    /// Emits telemetry about a signing operation
    /// </summary>
    /// <param name="filePaths">Files signed</param>
    /// <param name="scenarioName">Signing scenario used</param>
    /// <param name="succeeded">Whether or not the operation succeed</param>
    /// <param name="runTime">Runtime of the operation</param>
    void WriteSigningOperationTelemetry(List<string> filePaths, SigningType signingType, string? scenarioName, TimeSpan runTime);
}