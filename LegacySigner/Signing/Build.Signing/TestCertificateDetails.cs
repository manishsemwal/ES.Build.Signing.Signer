// ----------------------------------------------------------------------------------------
// <copyright file="TestCertificateDetails.cs" company="Microsoft">
//      Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Signing
{
    using System;
    using System.Runtime.Serialization;

    /// <summary>
    /// A class representing test certificate details.
    /// </summary>
    [DataContract]
    public sealed class TestCertificateDetails
    {
        /// <summary>
        /// Gets the name of the provider.
        /// </summary>
        /// <remarks>TODO: Check if this can have a different value.</remarks>
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Performance", "CA1822")]
        public string ProviderName
        {
            get { return "Microsoft Enhanced Cryptographic Provider v1.0"; }
        }

        /// <summary>
        /// Gets the type of the provider.
        /// </summary>
        /// <remarks>TODO: Check if this can have a different value.</remarks>
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Performance", "CA1822")]
        public int ProviderType
        {
            get { return 1; }
        }

        /// <summary>
        /// Gets or sets the thumprint of the certificate
        /// </summary>
        [DataMember(Order = 1)]
        public string Thumbprint { get; set; }

        /// <summary>
        /// Gets or sets if the certificate generates p7 files
        /// </summary>
        [DataMember(Order = 3)]
        public bool GenerateP7 { get; set; }

        /// <summary>
        /// Gets or sets the p7 OID used to identify the signed content
        /// </summary>
        [DataMember(Order = 4)]
        public string P7co { get; set; }

        /// <summary>
        /// Gets or sets the method by which the test certificate will be updated
        /// </summary>
        [DataMember(Order = 5)]
        public UpdateMethod UpdateMethod { get; set; }

        /// <summary>
        /// Gets or sets the path to the certificate file
        /// </summary>
        public string CertificateFilePath { get; set; }

        /// <summary>
        /// Determines whether the specified <see cref="System.Object" />, is equal to this instance.
        /// </summary>
        /// <param name="obj">The <see cref="System.Object" /> to compare with this instance.</param>
        /// <returns>
        ///   <c>true</c> if the specified <see cref="System.Object" /> is equal to this instance; otherwise, <c>false</c>.
        /// </returns>
        public override bool Equals(object obj)
        {
            TestCertificateDetails testCertificate = obj as TestCertificateDetails;
            return testCertificate != null &&
                this.Thumbprint.Equals(testCertificate.Thumbprint, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Returns a hash code for this instance.
        /// </summary>
        /// <returns>
        /// A hash code for this instance, suitable for use in hashing algorithms and data structures like a hash table.
        /// </returns>
        public override int GetHashCode()
        {
            return this.Thumbprint.GetHashCode() + this.GenerateP7.GetHashCode();
        }
    }
}
