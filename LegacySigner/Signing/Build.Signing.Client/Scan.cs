// ----------------------------------------------------------------------------------------
// <copyright file="Scan.cs" company="Microsoft">
//      Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Signing.Client
{
    using System.Diagnostics;
    using Autofac;
    using Microsoft.Build.Common.OsgTools;
    using Microsoft.Build.Signing;

    /// <summary>
    /// Command to handle scan related taks for signing.
    /// </summary>
    [Command(
        "scan",
        BriefUsage = "scan -checkstatus <groupid guid> [-bypolicy]",
        BriefDescription = "Scan support via EsrpClient",
        GeneralInformation = "Scan support via EsrpClient",
        AllowNoNameOptions = false)]
    // ReSharper disable once UnusedMember.Global - CommandLine system uses reflection to reach this class
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Performance", "CA1811:AvoidUncalledPrivateCode")]
    public sealed class Scan : Command
    {
        private const string CheckStatusOption = "checkstatus";

        private const string ByPolicyOption = "bypolicy";

        /// <summary>
        /// Gets or sets the indication if the scan should be based on branch signing policy
        /// </summary>
        [Option(Scan.ByPolicyOption, OptionValueType.NoValue,
            Description = Scan.ByPolicyOption + ": Determine if status check needs to be run based on signing policy")]
        public bool ByPolicy { get; set; }

        /// <summary>
        /// Gets or sets the correlation id to pass into scan service for status
        /// </summary>
        [Option(Scan.CheckStatusOption, OptionValueType.ValueRequired,
            Description = Scan.CheckStatusOption + ": Check Esrp scan status based on Build correlation id")]
        public string CorrelationId { get; set; }

        /// <summary>
        /// Subclasses implement this method for the run implementation.
        /// </summary>
        protected override void OnRun()
        {
            using (CommandTraceListener commandTraceListener = new CommandTraceListener(this.Output, this.Error))
            {
                try
                {
                    Trace.Listeners.Add(commandTraceListener);

                    IContainer container = ClientBuilder.GetClientContainer().Build();
                    IAuthenticodeEsrpSign esrpSign = container.Resolve<IAuthenticodeEsrpSign>();
                    if (ByPolicy)
                    {
                        IPrsIdProvider prsIdProvider = container.Resolve<IPrsIdProvider>();
                        var signingType = prsIdProvider.GetSigningTypeByPolicy();
                        if ((signingType != SigningType.FlightSignAlways) && (signingType != SigningType.FlightSignBuildConfigured))
                        {
                            Trace.TraceInformation("Signing type {0} does not allow detached scanning", signingType);
                            ReturnCode = 0;
                            return;
                        }

                        if (!esrpSign.EsrpEnabled(signingType))
                        {
                            Trace.TraceInformation("Signing type {0} not enabled for esrp client use", signingType);
                            ReturnCode = 0;
                            return;

                        }
                        Trace.TraceInformation("Scan by policy running for signing type {0}", signingType);
                    }

                    var expandedCorrelationId = System.Environment.ExpandEnvironmentVariables(CorrelationId);
                    Trace.TraceInformation("Using correlationid '{0}'", expandedCorrelationId);
                    var parsedCorrelationId = System.Guid.Parse(expandedCorrelationId);

                    if (esrpSign.ScanGroupStatus(parsedCorrelationId.ToString()))
                    {
                        Trace.TraceInformation("Scan completed with no malware detected");
                        ReturnCode = 0;
                    }
                    else
                    {
                        Trace.TraceInformation("Scan completed with malware detected");
                        ReturnCode = -1;
                    }
                }
                finally
                {
                    Trace.Flush(); // Flush the trace to ensure that the AuthenticodeSigner logging is written.
                    Trace.Listeners.Remove(commandTraceListener);
                }
            }
        }
    }
}
