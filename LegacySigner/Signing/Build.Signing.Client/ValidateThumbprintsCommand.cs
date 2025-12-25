// ----------------------------------------------------------------------------------------
// <copyright file="ValidateThumbprintsCommand.cs" company="Microsoft">
//      Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------
using System.Runtime.CompilerServices;

[assembly: InternalsVisibleToAttribute("Microsoft.Internal.Windows.Tools.Signing.tests_build_signing_client")]
namespace Microsoft.Build.Signing.Client
{
    using Autofac;
    using System;
    using System.Collections.Generic;
    using System.Collections.Specialized;
    using System.Diagnostics;
    using System.Linq;
    using Microsoft.Build.Common.OsgTools;
    using Microsoft.Build.Signing;
    using Microsoft.Build.Signing.Razzle;
    using Microsoft.Internal.Windows.Tools.Build.Utilities;
    using Directory = Microsoft.Internal.Windows.Tools.Build.Utilities.LongDirectory;

    /// <summary>
    /// Command to validate all thumbprints to %OBJECT_ROOT%\%_BuildAlt%\thumbprints.
    /// </summary>
    [Command(
        "validatethumbprints",
        BriefUsage = "Checks if %OSBuildToolsRoot%\\.machinedata\\thumbprints exists\n" +
                "if thumbprints are written for all scenarios\n" +
                "and if they match with thumbprints in the cert store.",
        BriefDescription = "Validates thumbprints written to %OSBuildToolsRoot%\\.machinedata\\thumbprints with thumbprints in cert store.",
        GeneralInformation = "Validates thumbprints written to %OSBuildToolsRoot%\\.machinedata\\thumbprints with thumbprints in cert store.",
        AllowNoNameOptions = false)]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Performance", "CA1811:AvoidUncalledPrivateCode")]
    public sealed class ValidateThumbprintsCommand : Command
    {
        /// <summary>
        /// Thumbprints folder path option.
        /// </summary>
        private const string ThumprintsFolderPathOption = "ThumbprintsFolderPath";

        /// <summary>
        /// Gets or sets a value for ThumbprintsFolderPath.
        /// </summary>
        [Option(ValidateThumbprintsCommand.ThumprintsFolderPathOption, OptionValueType.ValueOptional, Description = ValidateThumbprintsCommand.ThumprintsFolderPathOption + ": Path to read thumbprints from", DefaultValue = "%OSBuildToolsRoot%\\.machinedata\\thumbprints")]
        public string ThumbprintsFolderPath { get; set; }

        /// <summary>
        /// Initializes a new instance of the <see cref="ValidateThumbprintsCommand"/> class.
        /// </summary>
        public ValidateThumbprintsCommand()
        {
        }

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

                    IScenarioProvider scenarioProvider = container.Resolve<IScenarioProvider>();
                    ICertificateInfoProvider certificateInfoProvider = container.Resolve<ICertificateInfoProvider>();
                    IThumbprintProvider thumbprintProvider = container.Resolve<IThumbprintProvider>();

                    this.ReturnCode = this.validateThumbprints(scenarioProvider, certificateInfoProvider, thumbprintProvider) ? 0 : 1;
                    if (this.ReturnCode != 0)
                    {
                        Trace.TraceError("Signer.exe failed to validate thumbprints.");
                    }
                }
                finally
                {
                    Trace.Flush();
                    Trace.Listeners.Remove(commandTraceListener);
                }
            }
        }

      
        internal bool validateThumbprints(IScenarioProvider scenarioProvider, ICertificateInfoProvider certificateInfoProvider, IThumbprintProvider thumbprintProvider)
        {
            bool returnValue = true;

            ThumbprintsFolderPath = Environment.ExpandEnvironmentVariables(ThumbprintsFolderPath);
            if(!Directory.Exists(ThumbprintsFolderPath))
            {
                Trace.TraceError("{0} does not exist.", ThumbprintsFolderPath);
                return false;
            }

            try
            {
                // Fetch all scenarios from scenarios.xml
                IEnumerable<Scenario> scenarios = scenarioProvider.GetScenarios();

                foreach(Scenario scenario in scenarios)
                {
                    // Get all certificates for each scenario
                    List<CertificateInfo> certificateInfos = new List<CertificateInfo>();
                    if(scenario.CertificateInfos != null && scenario.CertificateInfos.Any())
                    {
                        certificateInfos.AddRange(scenario.CertificateInfos.Select(certificateInfoProvider.GetCertificateInfo).ToList());
                    }
                    if(scenario.ArchitectureCertificateInfos != null && scenario.ArchitectureCertificateInfos.Any())
                    {
                        certificateInfos.AddRange(scenario.ArchitectureCertificateInfos.SelectMany(x => x.Value).Select(certificateInfoProvider.GetCertificateInfo).ToList());
                    }

                    foreach(CertificateInfo ci in certificateInfos)
                    {
                        var filePath = LongPath.Combine(ThumbprintsFolderPath, SignTool.GetThumbprintFileName(ci));
                        var thumbprintCertStore = thumbprintProvider.GetTestCertThumbprint(ci.Subject.ToString(), ci.Ekus);
                        
                        if(!LongFile.Exists(filePath)) 
                        {
                            Trace.TraceError("{0} does not exist.", filePath);
                            returnValue = false;
                            continue;
                        }

                        var thumbprintFromFile = LongFile.ReadAllText(filePath).Trim();
                        if(!string.IsNullOrEmpty(thumbprintCertStore) && !string.Equals(thumbprintCertStore, thumbprintFromFile))
                        {
                            Trace.TraceError("Cert store thumbprint {0} does not match thumbprint {1} in {2}.", thumbprintCertStore, thumbprintFromFile, filePath);
                            returnValue = false;
                        }
                    }
                }
            }
            catch(Exception e)
            {
                Trace.TraceError(e.Message);
                returnValue = false;
            }
            return returnValue;                 
        }
    }
}