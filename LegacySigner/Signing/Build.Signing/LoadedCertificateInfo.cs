// ----------------------------------------------------------------------------------------
// <copyright file="LoadedCertificateInfo.cs" company="Microsoft">
//      Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Signing
{
    using System;
    using System.Runtime.Serialization;
    using System.Security.Cryptography.X509Certificates;
    using Microsoft.Internal.Windows.Tools.Build.Utilities;

    /// <summary>
    /// A class representing loaded certificate information.
    /// </summary>
    [DataContract]
    public class LoadedCertificateInfo
    {
        public LoadedCertificateInfo() { }

        /// <summary>
        /// Path to the certificate file
        /// </summary>
        [DataMember(IsRequired = true)]
        public string CertificatePath { get; set; }

        /// <summary>
        /// StoreName the certificate should be installed to
        /// </summary>
        [DataMember(IsRequired = true)]
        public StoreName StoreName { get; set; }

        /// <summary>
        /// StoreLocation the certificate should be installed to
        /// </summary>
        [DataMember(IsRequired = true)]
        public StoreLocation StoreLocation { get; set; }

        /// <summary>
        /// Thumbprint of the certificate
        /// </summary>
        [DataMember(IsRequired = true)]
        public string Thumbprint { get; set; }

        /// <summary>
        /// Password to unencrypt the certificate with
        /// </summary>
        [DataMember]
        public string Password { get; set; }

        /// <summary>
        /// Gets a Tuple representing the StoreName and StoreLocation for the certificate
        /// This tuple is made using the <cref="StoreName"/> and <see cref="StoreLocation"/> values for this certificate
        /// </summary>
        public Tuple<StoreName, StoreLocation> StorePair
        {
            get
            {
                return new Tuple<StoreName, StoreLocation>(StoreName, StoreLocation);
            }
        }

        /// <summary>
        /// Gets the indication that a certificate should have a private key associated with it
        /// </summary>
        public bool HasPrivateKey =>
            string.Equals(".pfx", LongPath.GetExtension(CertificatePath), StringComparison.OrdinalIgnoreCase);

        /// <summary>
        /// Determines whether the specified <see cref="System.Object" />, is equal to this instance.
        /// </summary>
        /// <param name="obj">The <see cref="System.Object" /> to compare with this instance.</param>
        /// <returns>
        ///   <c>true</c> if the specified <see cref="System.Object" /> is equal to this instance; otherwise, <c>false</c>.
        /// </returns>
        public override bool Equals(object obj)
        {
            LoadedCertificateInfo certInfo = obj as LoadedCertificateInfo;
            if (certInfo == null)
            {
                return false;
            }
            if (CertificatePath.Equals(certInfo.CertificatePath, StringComparison.OrdinalIgnoreCase) &&
                    StoreLocation.Equals(certInfo.StoreLocation) &&
                    StoreName.Equals(certInfo.StoreName) &&
                    Thumbprint.Equals(certInfo.Thumbprint, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
            else
            {
                return false;
            }
        }

        /// <summary>
        /// Returns a hash code for this instance.
        /// </summary>
        /// <returns>
        /// A hash code for this instance, suitable for use in hashing algorithms and data structures like a hash table.
        /// </returns>
        public override int GetHashCode()
        {
            return CertificatePath.GetHashCode() + StoreLocation.GetHashCode() + StoreName.GetHashCode() + Thumbprint.GetHashCode();
        }
    }
}