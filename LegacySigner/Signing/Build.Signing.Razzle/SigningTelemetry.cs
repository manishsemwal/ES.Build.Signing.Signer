// ----------------------------------------------------------------------------------------
// <copyright file="SigningTelemetry.cs" company="Microsoft">
//      Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Signing.Razzle
{
    using Internal.Windows.Tools.Build.Utilities;
    using System;
    using System.Collections.Generic;
    using System.Diagnostics.Tracing;
    using System.Globalization;
    using System.Linq;

    /// <summary>
    /// A class defining a SigningTelemetry writer
    /// </summary>
    public sealed class SigningTelemetry : ISigningTelemetry, IDisposable
    {
        private const string SigningOperationEventName = "SigningOperation";
        private const string SigningToolInvocationEventName = "SigningToolInvocation";
        private const string CertificateExpirationEventName = "CertificateExpiration";
        private const string ThumbprintMismatchEventName = "ThumbprintMismatch";
        private const string DatetimeStringFormat = "MM/dd/yyyy hh:mm:ss.fff";
        private const string ToolUsageEventName = "ToolUsage";
        private const uint MaxLengthOfAggregatedFiles = 30000;

        private readonly string BranchName;
        private readonly EventSource EventSource;
        private readonly EventSourceRootedActivity RootActivity;

        public SigningTelemetry(
            IBranchNameProvider branchNameProvider)
        {
            BranchName = branchNameProvider.GetBranchName();

            Guid relatedId = EventSourceRootedActivity.GetRelatedActivityId();
            EventSource = new EventSource(typeof(SigningTelemetry).ToString(), EventSourceSettings.EtwSelfDescribingEventFormat);
            RootActivity = new EventSourceRootedActivity(EventSource, EventSourceRootedActivity.MeasuresDataOptions(), relatedId);
        }

        public void Dispose()
        {
            EventSource.Dispose();
            RootActivity.Dispose();
        }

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
        public void WriteSigningToolInvocationTelemetry(SigningTool tool, SigningType signingType, bool succeeded, int? returnCode, TimeSpan runTime, int fileNum, int currentAttempt, int maximumAttempts, TimeSpan backoffTime)
        {
            SigningToolInvocationFields fields = new SigningToolInvocationFields()
            {
                BranchName = this.BranchName,
                SigningType = signingType.ToString(),
                SigningTool = tool.ToString(),
                FileNum = fileNum,
                Succeeded = succeeded,
                ReturnCode = returnCode ?? int.MinValue,
                RunTime = (int)runTime.TotalMilliseconds,
                CurrentAttempt = currentAttempt,
                MaximumAttempts = maximumAttempts,
                BackoffTime = (int)backoffTime.TotalMilliseconds
            };

            WriteTelemetry<SigningToolInvocationFields>(SigningToolInvocationEventName, fields);
        }

        /// <summary>
        /// Emits telemetry about a signing operation
        /// </summary>
        /// <param name="filePaths">Files signed</param>
        /// <param name="scenarioName">Signing scenario used</param>
        /// <param name="succeeded">Whether or not the operation succeded</param>
        /// <param name="runTime">Runtime of the operation</param>
        public void WriteSigningOperationTelemetry(List<string> filePaths, SigningType signingType, string scenarioName, bool succeeded, TimeSpan runTime)
        {
            List<string> files = new List<string>();
            int filesLengthCount = 0;

            foreach (string file in filePaths)
            {
                if (filesLengthCount + file.Length > MaxLengthOfAggregatedFiles)
                {
                    this.WriteSigningOperationTelemetryHelper(files, signingType, scenarioName, succeeded, runTime);
                    filesLengthCount = 0;
                    files.Clear();
                }

                filesLengthCount += file.Length + 1;
                files.Add(file);
            }

            if (filesLengthCount > 0)
            {
                this.WriteSigningOperationTelemetryHelper(files, signingType, scenarioName, succeeded, runTime);
            }
        }

        /// <summary>
        /// Emits telemetry on the expiration days of certificates
        /// </summary>
        public void WriteCertificateExpirationTelemetry(string certName, DateTime notAfter)
        {
            CertificateExpirationFields fields = new CertificateExpirationFields()
            {
                BranchName = this.BranchName,
                CertificateName = certName,
                NotAfter = notAfter.ToString(DatetimeStringFormat, CultureInfo.InvariantCulture)
            };

            WriteTelemetry<CertificateExpirationFields>(CertificateExpirationEventName, fields);
        }

        /// <summary>
        /// Writes the given object to the EventSource

        /// Emits telemetry of a tool run
        /// </summary>
        /// <param name="toolName">The tool that was run</param>
        /// <param name="runTime">How long it took to load all certificates</param>
        /// <param name="success">If the load from AKVTool was successful</param>
        public void WriteToolUsageTelemetry(string toolName, TimeSpan runTime, bool success)
        {
            ToolUsageFields fields = new ToolUsageFields()
            {
                ToolName = toolName,
                Runtime = runTime,
                Success = success
            };

            WriteTelemetry<ToolUsageFields>(ToolUsageEventName, fields);
        }

        /// <summary>
        /// Emits telemetry about thumbprint mismatch
        /// </summary>
        /// <param name="fileToBeSigned">File to be signed</param>
        /// <param name="scenarioName">Signing scenario used</param>
        /// <param name="certFile">Checked-in cert file path</param>
        /// <param name="foundThumbprint">Thumbprint fetched from store</param>
        /// <param name="expectedThumbprint">Thumbprint from checked-in cert file</param>
        public void WriteThumbprintMismatchTelemetry(string fileToBeSigned, string scenarioName, string certFile, string foundThumbprint, string expectedThumbprint)
        {
            ThumbprintMismatchFields fields = new ThumbprintMismatchFields()
            {
                BranchName = this.BranchName,
                FileToBeSigned = fileToBeSigned,
                ScenarioName = scenarioName,
                CertFile = certFile,
                FoundThumbprint = foundThumbprint,
                ExpectedThumbprint = expectedThumbprint
            };

            WriteTelemetry<ThumbprintMismatchFields>(ThumbprintMismatchEventName, fields);
        }

        /// <summary>
        /// Writes the given object to the EventSource
        /// </summary>
        private void WriteTelemetry<T> (string eventName, object toWrite)
        {
            RootActivity.Write(eventName, (T)toWrite);
        }

        /// <summary>
        /// Emits telemetry about a signing operation
        /// </summary>
        /// <param name="filePaths">Files signed</param>
        /// <param name="scenarioName">Signing scenario used</param>
        /// <param name="succeeded">Whether or not the operation succeded</param>
        /// <param name="runTime">Runtime of the operation</param>
        private void WriteSigningOperationTelemetryHelper(List<string> filePaths, SigningType signingType, string scenarioName, bool succeeded, TimeSpan runTime)
        {
            SigningOperationFields fields = new SigningOperationFields()
            {
                BranchName = this.BranchName,
                SigningType = signingType.ToString(),
                FilePaths = String.Join(";", filePaths),
                ScenarioName = scenarioName,
                Succeeded = succeeded,
                RunTime = (int)runTime.TotalMilliseconds
            };

            WriteTelemetry<SigningOperationFields>(SigningOperationEventName, fields);
        }
    }

    [EventData]
    public class SigningOperationFields
    {
        public SigningOperationFields() { }

        /// <summary>
        /// Name of the branch
        /// </summary>
        public string BranchName { get; set; }

        /// <summary>
        /// Type of signing used for the operation
        /// </summary>
        public string SigningType { get; set; }

        /// <summary>
        /// Files signed
        /// </summary>
        public string FilePaths { get; set; }

        /// <summary>
        /// Signing scenario used
        /// </summary>
        public string ScenarioName { get; set; }

        /// <summary>
        /// Whether or not the operation succeded
        /// </summary>
        public bool Succeeded { get; set; }

        /// <summary>
        /// Runtime of the operation in milliseconds
        /// </summary>
        public int RunTime { get; set; }

        public override string ToString()
        {
            return string.Format(CultureInfo.InvariantCulture,
                                    "BranchName: {0} | SigningType: {1} | FilePaths: {2} | ScenarioName: {3} | Succeeded: {4} | RunTime(Milliseconds): {5}",
                                        BranchName, SigningType.ToString(), FilePaths, ScenarioName, Succeeded, RunTime);
        }
    }

    [EventData]
    public class SigningToolInvocationFields
    {
        public SigningToolInvocationFields(){ }

        /// <summary>
        /// Name of the branch
        /// </summary>
        public string BranchName { get; set; }

        /// <summary>
        /// Tool used
        /// </summary>
        public string SigningTool { get; set; }

        /// <summary>
        /// Type of signing used
        /// </summary>
        public string SigningType { get; set; }

        /// <summary>
        /// Number of files signed
        /// </summary>
        public int FileNum { get; set; }

        /// <summary>
        /// Whether or not the tool succeded
        /// </summary>
        public bool Succeeded { get; set; }

        /// <summary>
        /// The return code of the tool
        /// </summary>
        public int ReturnCode { get; set; }

        /// <summary>
        /// Runtime of the tool
        /// </summary>
        public int RunTime { get; set; }

        /// <summary>
        /// The attempt number of this invocation
        /// </summary>
        public int CurrentAttempt { get; set; }

        /// <summary>
        /// The maximum number of attempts before failing out
        /// </summary>
        public int MaximumAttempts { get; set; }

        /// <summary>
        /// Amount of time before the next attempt is made
        /// </summary>
        public int BackoffTime { get; set; }

        public override string ToString()
        {
            return string.Format(CultureInfo.InvariantCulture,
                                    "BranchName: {0} | SigningTool: {1} | NumOfFiles: {2} | Succeeded: {3} | RunTime(Milliseconds): {4} | CurrentAttempt: {5} | MaximumAttempts: {6} | BackoffTime(Milliseconds): {7}",
                                        BranchName, SigningTool.ToString(), FileNum, Succeeded, RunTime, CurrentAttempt, MaximumAttempts, BackoffTime);
        }
    }

    [EventData]
    public class ToolUsageFields
    {
        public ToolUsageFields() { }
        
        /// <summary>
        /// The name of the tool used
        /// </summary>
        public string ToolName { get; set; }

        /// <summary>
        /// How long it took to get all the certificates
        /// </summary>
        public TimeSpan Runtime { get; set; }

        /// <summary>
        /// Whether or not AKVCertificateTool was successful in retrieving the certificates
        /// </summary>
        public bool Success { get; set; }
    }

    [EventData]
    public class CertificateExpirationFields
    {
        public CertificateExpirationFields() { }

        /// <summary>
        /// Name of the branch
        /// </summary>
        public string BranchName { get; set; }

        /// <summary>
        /// Name of the certificate
        /// </summary>
        public string CertificateName { get; set; }

        /// <summary>
        /// The date that the certificate expires on
        /// </summary>
        public string NotAfter { get; set; }

        public override string ToString()
        {
            return string.Format(CultureInfo.InvariantCulture,
                                    "BranchName: {0} | CertificateName: {1} | NotAfter: {2}",
                                        BranchName, CertificateName, NotAfter);
        }
    }

    [EventData]
    public class ThumbprintMismatchFields
    {
        public ThumbprintMismatchFields() { }

        /// <summary>
        /// Name of the branch
        /// </summary>
        public string BranchName { get; set; }

        /// <summary>
        /// File to be signed
        /// </summary>
        public string FileToBeSigned { get; set; }

        /// <summary>
        /// Signing scenario used
        /// </summary>
        public string ScenarioName { get; set; }

        /// <summary>
        /// Checked-in cert file path
        /// </summary>
        public string CertFile { get; set; }

        /// <summary>
        /// Thumbprint fetched from store
        /// </summary>
        public string FoundThumbprint { get; set; }

        /// <summary>
        /// Thumbprint found in checked-in cert file
        /// </summary>
        public string ExpectedThumbprint { get; set; }

        public override string ToString()
        {
            return string.Format(CultureInfo.InvariantCulture,
                                    "BranchName: {0} | FileToBeSigned: {1} | ScenarioName: {2} | CertFile: {3} | FoundThumbprint: {4} | ExpeectedThumbprint: {5}",
                                        BranchName, FileToBeSigned, ScenarioName, CertFile, FoundThumbprint, ExpectedThumbprint);
        }
    }

}