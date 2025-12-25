// ----------------------------------------------------------------------------------------
// <copyright file="ScenarioDescription.cs" company="Microsoft">
//      Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Signing
{
    using System;

    /// <summary>
    /// A class representing a scenario description.
    /// </summary>
    public sealed class ScenarioDescription
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="ScenarioDescription"/> class.
        /// </summary>
        /// <param name="scenarioName">Name of the scenario.</param>
        public ScenarioDescription(string scenarioName)
        {
            if (string.IsNullOrWhiteSpace(scenarioName))
            {
                throw new ArgumentException("Name is null or whitespace.", nameof(scenarioName));
            }

            ScenarioName = scenarioName;
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="ScenarioDescription"/> class.
        /// </summary>
        /// <param name="ekuType">Type of the EKU scenario.</param>
        /// <param name="algorithm">The algorithm.</param>
        /// <param name="hash">The hash.</param>
        public ScenarioDescription(string ekuType, AlgorithmType algorithm, HashType hash)
        {
            // Do not need to verify algorithm or hash as they cannot be null.
            if (string.IsNullOrWhiteSpace(ekuType))
            {
                throw new ArgumentException("EKU type is null or whitespace.", nameof(ekuType));
            }

            EkuType = ekuType;
            AlgorithmType = algorithm;
            HashType = hash;
        }

        /// <summary>
        /// Gets the name of the scenario.
        /// </summary>
        public string ScenarioName { get; private set; }

        /// <summary>
        /// Gets the type of the EKU scenario.
        /// </summary>
        public string EkuType { get; private set; }

        /// <summary>
        /// Gets the algorithm type.
        /// </summary>
        public AlgorithmType? AlgorithmType { get; private set; }

        /// <summary>
        /// Gets the hash type.
        /// </summary>
        public HashType? HashType { get; private set; }

        /// <summary>
        /// Gets or sets a value indicating whether or not to time stamp files during signing.
        /// </summary>
        /// <value>
        ///   <c>true</c> if time stamp files; otherwise, <c>false</c>.
        /// </value>
        public bool TimeStamp { get; set; }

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
        /// <value>
        ///   <c>true</c> if skip test signing; otherwise, <c>false</c>.
        /// </value>
        public bool SkipTest { get; set; }

        /// <summary>
        /// Gets or sets the value indicating wheather or not we should skip marker checks
        /// </summary>
        /// <value>
        ///   <c>true</c> if skip marker checks; otherwise, <c>false</c>.
        /// </value>
        public bool SkipMarkerChecks { get; set;  }

        /// <summary>
        /// Gets or sets the value indicating we should skip generation of .signinfo metadata files
        /// </summary>
        public bool SkipSigninfoGeneration { get; set; }

        /// <summary>
        /// Gets or sets the value signature metadata to be passed to signing tools
        /// </summary>
        public string BinaryId { get; set; }

        /// <summary>
        /// Gets or sets the signing type that overrides the build configured type
        /// </summary>
        public SigningType? SigningType;
    }
}
