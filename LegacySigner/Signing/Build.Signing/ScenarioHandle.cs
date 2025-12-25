// ----------------------------------------------------------------------------------------
// <copyright file="ScenarioHandle.cs" company="Microsoft">
//      Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Signing
{
    using System;
    using System.Collections.Generic;
    using System.Collections.ObjectModel;
    using System.Runtime.Serialization;

    /// <summary>
    /// A class representing a scenario handle.
    /// </summary>
    public sealed class ScenarioHandle
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="ScenarioHandle" /> class.
        /// </summary>
        /// <param name="scenario">The scenario.</param>
        public ScenarioHandle(Scenario scenario)
        {
            if (scenario == null)
            {
                throw new ArgumentNullException("scenario");
            }

            this.Scenario = scenario;
            this.CertificateInfos = new Collection<CertificateInfo>();
        }

        /// <summary>
        /// Gets the certificate information.
        /// </summary>
        public ICollection<CertificateInfo> CertificateInfos { get; private set; }

        /// <summary>
        /// Gets or sets a value indicating whether or not to time stamp files during signing.
        /// </summary>
        /// <value>
        ///   <c>true</c> if time stamp files; otherwise, <c>false</c>.
        /// </value>
        public bool TimeStamp { get; set; }

        /// <summary>
        /// Gets the scenario.
        /// </summary>
        public Scenario Scenario { get; private set; }

        /// <summary>
        /// Gets or sets the certificate root.
        /// </summary>
        public string CertificateRoot { get; set; }

        /// <summary>
        /// Gets or sets the architecture.
        /// </summary>
        public string Architecture { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether or not we should test sign before real signing.
        /// </summary>
        public bool SkipTest { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether or not we should skip marker checks
        /// </summary>
        public bool SkipMarkerChecks { get; set; }

        /// <summary>
        /// Gets or sets the value indicating we should skip generation of .signinfo metadata files
        /// </summary>
        public bool SkipSigninfoGeneration { get; set; }

        /// <summary>
        /// Gets or sets the hash value of BinaryId
        /// </summary>
        public string BinaryId { get; set; }

        /// <summary>
        /// Gets or sets the signing type used
        /// </summary>
        public SigningType SigningType { get; set; }

        /// <summary>
        /// Gets or sets the PrsId value for this scenario
        /// </summary>
        public PrsId PrsId { get; set; }
    }
}
