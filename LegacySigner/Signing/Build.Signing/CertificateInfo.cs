// ----------------------------------------------------------------------------------------
// <copyright file="CertificateInfo.cs" company="Microsoft">
//      Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Signing
{
    using System.Collections.Generic;
    using System.Runtime.Serialization;

    /// <summary>
    /// A class representing certificate information.
    /// </summary>
    [DataContract]
    public class CertificateInfo
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="CertificateInfo"/> class.
        /// </summary>
        public CertificateInfo()
        {
            Ekus = new HashSet<EnhancedKeyUsage>();
            FileAllowList = new HashSet<AllowListFile>();
        }

        /// <summary>
        /// Gets or sets the description.
        /// </summary>
        [DataMember]
        public string Description { get; set; }

        /// <summary>
        /// Gets the EKUs.
        /// </summary>
        [DataMember]
        public ICollection<EnhancedKeyUsage> Ekus { get; private set; }

        /// <summary>
        /// Gets or sets the subject.
        /// </summary>
        [DataMember]
        public CertificateSubject Subject { get; set; }

        /// <summary>
        /// Gets or sets the hash algorithm.
        /// </summary>
        [DataMember]
        public HashAlgorithm HashAlgorithm { get; set; }

        /// <summary>
        /// Gets or sets the keylength to use for this certificate
        /// </summary>
        [DataMember(IsRequired=false)]
        public int KeyLength { get; set; }

        /// <summary>
        /// Gets or sets the name of the template.
        /// </summary>
        [DataMember]
        public string TemplateName { get; set; }

        /// <summary>
        /// Gets or sets the test certificate details.
        /// </summary>
        [DataMember]
        public TestCertificateDetails TestCertificateDetails { get; set; }

        /// <summary>
        /// Gets or sets the test certificate details.
        /// </summary>
        [DataMember]
        public FlightCertificateDetails FlightCertificateDetails { get; set; }

        /// <summary>
        /// Gets or sets the release certificate details.
        /// </summary>
        [DataMember]
        public ReleaseCertificateDetails ReleaseCertificateDetails { get; set; }

        /// <summary>
        /// Gets or sets the algorithm type.
        /// </summary>
        [DataMember]
        public AlgorithmType AlgorithmType { get; set; }

        /// <summary>
        /// Gets or sets the type of the EKU scenario.
        /// </summary>
        [DataMember]
        public string EkuType { get; set; }

        /// <summary>
        /// Gets or sets the architecture.
        /// </summary>
        [DataMember]
        public string Architecture { get; set; }

        /// <summary>
        /// Gets the allow list of files that are allowed to be signed with this certificate.
        /// </summary>
        [DataMember(EmitDefaultValue = false)]
        public ICollection<AllowListFile> FileAllowList { get; private set; }

        /// <summary>
        /// Gets or setst the path to the xml file that describes the CertificateInfo
        /// </summary>
        public string XMLFilePath { get; set; }
    }
}
