// ----------------------------------------------------------------------------------------
// <copyright file="ISigningTelemetry.cs" company="Microsoft">
//      Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Microsoft.Build.Signing
{
    /// <summary>
    /// An interface defining a SigningTelemetry writer
    /// </summary>
    public interface ISigningTelemetry
    {
        /// <summary>
        /// Emits telemetry about the invocation of a signing tool
        /// </summary>
        /// <param name="tool">Tool used</param>
        /// <param name="succeeded">Whether or not the tool succeded</param>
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
        /// <param name="succeeded">Whether or not the operation succeded</param>
        /// <param name="runTime">Runtime of the operation</param>
        void WriteSigningOperationTelemetry(List<string> filePaths, SigningType signingType, string scenarioName, bool succeeded, TimeSpan runTime);

        /// <summary>
        /// Emits telemetry on the expiration days of certificates
        /// </summary>
        void WriteCertificateExpirationTelemetry(string certName, DateTime notAfter);

        /// <summary>
        /// Emits telemetry of a tool run
        /// </summary>
        /// <param name="toolName">The tool that was run</param>
        /// <param name="runTime">How long it took to load all certificates</param>
        /// <param name="success">If the load from AKVTool was successful</param>
        void WriteToolUsageTelemetry(string toolName, TimeSpan runTime, bool success);

        /// <summary>
        /// Emits telemetry about thumbprint mismatch
        /// </summary>
        /// <param name="fileToBeSigned">File to be signed</param>
        /// <param name="scenarioName">Signing scenario used</param>
        /// <param name="certFile">Checked-in cert file path</param>
        /// <param name="foundThumbprint">Thumbprint fetched from store</param>
        /// <param name="expectedThumbprint">Thumbprint from checked-in cert file</param>
        void WriteThumbprintMismatchTelemetry(string fileToBeSigned, string scenarioName, string certFile, string foundThumbprint, string expectedThumbprint);
    }
}