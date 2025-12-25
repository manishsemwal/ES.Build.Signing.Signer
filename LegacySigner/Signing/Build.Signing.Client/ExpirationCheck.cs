// ----------------------------------------------------------------------------------------
// <copyright file="ExpirationCheckCommand.cs" company="Microsoft">
//      Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Signing.Client
{
    using System;
    using System.Diagnostics;
    using System.Collections.Generic;
    using System.Linq;
    using Microsoft.Build.Common.OsgTools;
    using Microsoft.Internal.Windows.Tools.Build.Utilities;
    using System.Collections;
    using Autofac;

    [Command(
        "expirationcheck",
        BriefUsage = "expirationcheck [-unreferencedFlightCerts]",
        BriefDescription = "Runs expiration checks for certificates",
        GeneralInformation = "Runs expiration checks for certificates",
        AllowNoNameOptions = false)]
    // ReSharper disable once UnusedMember.Global - CommandLine system uses reflection to reach this class
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Performance", "CA1811:AvoidUncalledPrivateCode")]
    class ExpirationCheckCommand : Command
    {
        private const string UnreferencedFlightCertsOption = "unreferencedFlightCerts";

        /// <summary>
        /// Gets or sets a value indicating whether the files are input files whose contents should be consumed instead.
        /// </summary>
        [Option(ExpirationCheckCommand.UnreferencedFlightCertsOption, OptionValueType.NoValue, Description = ExpirationCheckCommand.UnreferencedFlightCertsOption + ": If this is set check that all p7b files in the flight signing folder are referenced.")]
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Performance", "CA1811:AvoidUncalledPrivateCode")]
        public bool CheckUnreferencedFlightCerts { get; set; }

        protected override void OnRun()
        {
            IContainer container = ClientBuilder.GetClientContainer().Build();
            OfficialBuildBootstrapFunctions functions = container.Resolve<OfficialBuildBootstrapFunctions>();
            functions.DumpCertificateExpirationDetails();

            // Perform the unreferenced flight cert check
            if (CheckUnreferencedFlightCerts)
            {
                using (CommandTraceListener commandTraceListener = new CommandTraceListener(this.Output, this.Error))
                {
                    Trace.Listeners.Add(commandTraceListener);
                    UnreferencedFlightCertsCheck();
                    Trace.Flush();
                    Trace.Listeners.Remove(commandTraceListener);
                }
            }
        }

        /// <summary>
        /// Checks for Flight Certs not referenced by the mapping file
        /// </summary>
        private static void UnreferencedFlightCertsCheck()
        {
            Trace.TraceInformation("Finding flight certs not referenced in any Scenario document");

            IContainer container = ClientBuilder.GetClientContainer().Build();
            IFlightIDMappingProvider flightIDMappingProvider = container.Resolve<IFlightIDMappingProvider>();

            // Get the list of flight certs already referenced
            List<string> referencedFlightCertFiles = new List<string>();
            List<long> flightIdSet = flightIDMappingProvider.FlightIds.ToList();
            flightIdSet.ForEach(flightId => referencedFlightCertFiles.Add(flightIDMappingProvider.GetFile(flightId)));
            referencedFlightCertFiles = referencedFlightCertFiles.Distinct().ToList();

            // Get all the flight certificates in their directory
            string flightCertFolder = LongPath.GetDirectoryName(referencedFlightCertFiles[0]);
            List<string> allFlightCertFiles = LongDirectory.GetFiles(flightCertFolder, "*.p7b").ToList();

            // Find the unusedones and write them out
            List<string> unusedP7BFiles = allFlightCertFiles.Where(e => !referencedFlightCertFiles.Contains(e, StringComparer.OrdinalIgnoreCase)).ToList();
            foreach(string unusedP7BFile in unusedP7BFiles)
            {
                string sdxRoot = Environment.GetEnvironmentVariable("SDXROOT");
                string relativePath = TraceHelpers.GetRelativeDirectoryForTelemetry(unusedP7BFile, sdxRoot);
                Trace.TraceInformation(FormattableString.Invariant($"p7b file unreferenced by flight mappings - {relativePath}"));
            }

            Trace.TraceInformation("Completed finding flight certs not referenced in any Scenario document");
        }
    }
}
