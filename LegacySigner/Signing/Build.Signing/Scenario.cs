// ----------------------------------------------------------------------------------------
// <copyright file="Scenario.cs" company="Microsoft">
//      Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Signing
{
    using System;
    using System.Collections.Generic;
    using System.Runtime.Serialization;

    /// <summary>
    /// A class representing a scenario.
    /// </summary>
    [DataContract]
    public sealed class Scenario
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="Scenario"/> class.
        /// </summary>
        public Scenario()
        {
            CertificateInfos = new List<string>();
            ArchitectureCertificateInfos = new Dictionary<string, ICollection<string>>(StringComparer.OrdinalIgnoreCase);
            SignedAttributes = new List<string>();
        }

        /// <summary>
        /// Gets or sets the name of the scenario.
        /// </summary>
        [DataMember]
        public string Name { get; set; }

        /// <summary>
        /// Gets or sets the type of the EKU scenario.
        /// </summary>
        [DataMember]
        public string EkuType { get; set; }

        /// <summary>
        /// Gets or sets the algorithm.
        /// </summary>
        [DataMember]
        public AlgorithmType? Algorithm { get; set; }

        /// <summary>
        /// Gets or sets the hash.
        /// </summary>
        [DataMember]
        public HashType? Hash { get; set; }

        /// <summary>
        /// Gets or sets the SignedAttributes to add to the signatures
        /// </summary>
        [DataMember(EmitDefaultValue = false)]
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Usage", "CA2227")]
        public ICollection<string> SignedAttributes { get; set; }

        /// <summary>
        /// Gets an enumerable of default certificate information that belongs to the scenario.
        /// </summary>
        /// <remarks>This set of certificate information is used if there is not an architecture specific override.</remarks>
        [DataMember]
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Usage", "CA2227")]
        public ICollection<string> CertificateInfos { get; set; }

        /// <summary>
        /// Gets a dictionary of architecture specific certificate information, if an architecture requires a specific list that does not match the defaults.
        /// </summary>
        [DataMember(EmitDefaultValue = false)]
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Usage", "CA2227")]
        public IDictionary<string, ICollection<string>> ArchitectureCertificateInfos { get; set; }

        /// <summary>
        /// Sets the default tool for applying test certificates. Default value is "Signtool".
        /// Flight and production certificates will be applied by EsrpClient regardless.
        /// </summary>
        [DataMember]
        public string SigningTool { get; set; } = "Signtool";

        /// <summary>
        /// Determines whether the specified <see cref="System.Object" />, is equal to this instance.
        /// </summary>
        /// <param name="obj">The <see cref="System.Object" /> to compare with this instance.</param>
        /// <returns>
        ///   <c>true</c> if the specified <see cref="System.Object" /> is equal to this instance; otherwise, <c>false</c>.
        /// </returns>
        /// <remarks>Name equality always takes precedence over trio equality.</remarks>
        public override bool Equals(object obj)
        {
            Scenario scenario = obj as Scenario;
            bool areEqual = scenario != null;

            if (areEqual)
            {
                if (!string.IsNullOrWhiteSpace(scenario.Name) && !string.IsNullOrWhiteSpace(this.Name))
                {
                    areEqual = this.Name.Equals(scenario.Name, StringComparison.OrdinalIgnoreCase);
                }
                else
                {
                    areEqual = this.EkuType.Equals(scenario.EkuType, StringComparison.OrdinalIgnoreCase) &&
                                this.Algorithm.Equals(scenario.Algorithm) &&
                                this.Hash.Equals(scenario.Hash);
                }
            }

            return areEqual;
        }

        /// <summary>
        /// Returns a hash code for this instance.
        /// </summary>
        /// <returns>
        /// A hash code for this instance, suitable for use in hashing algorithms and data structures like a hash table.
        /// </returns>
        /// <remarks>Name equality always takes precedence over trio equality.</remarks>
        public override int GetHashCode()
        {
            return !string.IsNullOrWhiteSpace(this.Name) ? this.Name.GetHashCode() : this.EkuType.GetHashCode() + this.Algorithm.GetHashCode() + this.Hash.GetHashCode();
        }
    }
}
