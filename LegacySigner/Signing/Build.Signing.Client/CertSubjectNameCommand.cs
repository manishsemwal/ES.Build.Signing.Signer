// ----------------------------------------------------------------------------------------
// <copyright file="AuthenticodeSignCommand.cs" company="Microsoft">
//      Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Signing.Client
{
    using System;
    using System.Collections.Generic;
    using System.Collections.Specialized;
    using System.Diagnostics;
    using System.Linq;
    using Autofac;
    using Microsoft.Build.Common.OsgTools;
    using Microsoft.Internal.Windows.Tools.Build.Utilities;

    /// <summary>
    /// Command to get a certificate subject name.
    /// </summary>
    [Command(
        "certsubjectname",
        BriefUsage = "Get the subject name for a signing scenario.\n" +
                "certsubjectname -s <Scenario Name>",
        BriefDescription = "Get the subject name for a signing scenario.",
        GeneralInformation = "Get the subject name for a signing scenario.",
        AllowNoNameOptions = false)]
    // ReSharper disable once UnusedMember.Global - CommandLine system uses reflection to reach this class
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Performance", "CA1811:AvoidUncalledPrivateCode")]
    public sealed class CertSubjectNameCommand : Command
    {
        /// <summary>
        /// The scenario command line option.
        /// </summary>
        private const string ScenarioOption = "s";

        /// <summary>
        /// Initializes a new instance of the <see cref="CertSubjectNameCommand"/> class.
        /// </summary>
        public CertSubjectNameCommand()
        {
        }

        /// <summary>
        /// Gets or sets the name of the scenario to retrieve certificates for.
        /// </summary>
        [Option(CertSubjectNameCommand.ScenarioOption, OptionValueType.ValueRequired, Description = CertSubjectNameCommand.ScenarioOption + ": The name of the scenario to get the cert subject for.")]
        public string ScenarioName { get; set; }

        /// <summary>
        /// Subclasses implement this method for the run implementation.
        /// </summary>
        protected override void OnRun()
        {
            var description = new ScenarioDescription(this.ScenarioName);

            IContainer container = ClientBuilder.GetClientContainer().Build();
            IScenarioHandleFactory factory = container.Resolve<IScenarioHandleFactory>();
            ScenarioHandle handle = factory.Create(description);
            var certificateInfo = handle.CertificateInfos.OrderBy(certificate => certificate.HashAlgorithm).First();

            // Scripts need to read this line, so output the line without a carriage return
            this.Output.Write(certificateInfo.Subject);
        }
    }
}