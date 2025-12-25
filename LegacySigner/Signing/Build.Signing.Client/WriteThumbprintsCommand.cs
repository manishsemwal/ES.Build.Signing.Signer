// ----------------------------------------------------------------------------------------
// <copyright file="WriteThumbprintsCommand.cs" company="Microsoft">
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

    /// <summary>
    /// Command to write all thumbprints to %OBJECT_ROOT%\%_BuildAlt%\thumbprints.
    /// </summary>
    [Command(
        "writethumbprints",
        BriefUsage = "Gets the thumbprint for a combination of subject name and ekus\n" +
                "from the cert store. Write the thumbprint to %OSBuildToolsRoot%\\.machinedata\\thumbprints\n" +
                "Repeat above steps for all scenarios in %RazzleToolPath%\\builddata\\certificates\\scenarios.xml.",
        BriefDescription = "Writes thumbprint for a combination of subject name and ekus.",
        GeneralInformation = "Writes thumbprint for a combination of subject name and ekus.",
        AllowNoNameOptions = false)]
    // ReSharper disable once UnusedMember.Global - CommandLine system uses reflection to reach this class
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Performance", "CA1811:AvoidUncalledPrivateCode")]
    public sealed class WriteThumbprintsCommand : Command
    {
        /// <summary>
        /// The default retry milliseconds
        /// </summary>
        private const int DefaultRetryMilliseconds = 3000;

        /// <summary>
        /// The default retry timeout
        /// </summary>
        private TimeSpan DefaultRetryTimeout = TimeSpan.FromSeconds(30);

        /// <summary>
        /// Thumbprints folder path option.
        /// </summary>
        private const string ThumprintsFolderPathOption = "ThumbprintsFolderPath";

        /// <summary>
        /// Gets or sets a value for ThumbprintsFolderPath.
        /// </summary>
        [Option(WriteThumbprintsCommand.ThumprintsFolderPathOption, OptionValueType.ValueOptional, Description = WriteThumbprintsCommand.ThumprintsFolderPathOption + ": Path to write thumbprints into", DefaultValue = "%OSBuildToolsRoot%\\.machinedata\\thumbprints")]
        public string ThumbprintsFolderPath { get; set; }

        /// <summary>
        /// Initializes a new instance of the <see cref="WriteThumbprintsCommand"/> class.
        /// </summary>
        public WriteThumbprintsCommand()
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

                    this.ReturnCode = this.Writethumbprints(scenarioProvider, certificateInfoProvider, thumbprintProvider, out Exception ex) ? 0 : 1;
                    if (this.ReturnCode != 0)
                    {
                        Trace.TraceError(
                            ex != null ? $"Signer.exe failed to write thumbprints: {ex.Message}"
                            : "Signer.exe failed to write thumbprints.");
                    }
                }
                finally
                {
                    Trace.Flush();
                    Trace.Listeners.Remove(commandTraceListener);
                }
            }
        }

        // This overload is to not break existing tests
        internal bool Writethumbprints(IScenarioProvider scenarioProvider, ICertificateInfoProvider certificateInfoProvider, IThumbprintProvider thumbprintProvider)
            => Writethumbprints(scenarioProvider, certificateInfoProvider, thumbprintProvider, out _);

        internal bool Writethumbprints(IScenarioProvider scenarioProvider, ICertificateInfoProvider certificateInfoProvider, IThumbprintProvider thumbprintProvider, out Exception ex)
        {
            ex = null;
            bool returnValue = true;
            try
            {
                // Fetch all scenarios from scenarios.xml
                IEnumerable<Scenario> scenarios = scenarioProvider.GetScenarios();

                // Create thumbprints folder if it does not exist
                ThumbprintsFolderPath = Environment.ExpandEnvironmentVariables(ThumbprintsFolderPath);
                LongDirectory.CreateDirectory(ThumbprintsFolderPath);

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
                        var thumbprint = thumbprintProvider.GetTestCertThumbprint(ci.Subject.ToString(), ci.Ekus);

                        RetryHelper.Retry(DefaultRetryTimeout, DefaultRetryMilliseconds, () =>
                        {
                            if(!(LongFile.Exists(filePath) && string.Equals(thumbprint, LongFile.ReadAllText(filePath).Trim()))) 
                            {
                                LongFile.WriteAllText(filePath, thumbprint);
                            }
                        });
                    }
                }
            }
            catch(Exception e)
            {
                ex = e;
                Trace.TraceError(e.Message);
                returnValue = false;
            }
            return returnValue;                 
        }
    }
}