// ----------------------------------------------------------------------------------------
// <copyright file="ICertificateFileAndStoreWrapper.cs" company="Microsoft">
//      Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Signing
{
    using System.Collections.Generic;
    using System.Security.Cryptography.X509Certificates;

    /// <summary>
    /// An interface defining a CertificateFileAndStoreWrapper
    /// </summary>
    public interface ICertificateFileAndStoreWrapper
    {
        /// <summary>
        /// Gets all the certificates from the given store
        /// </summary>
        /// <param name="name">Name of store</param>
        /// <param name="location">Location of store</param>
        /// <returns>All certs from that store</returns>
        X509Certificate2Collection GetCertificateCollectionFromStore(string name, StoreLocation location);

        /// <summary>
        /// Installs all given certificates to the given store
        /// </summary>
        /// <param name="collection">Certificates to install</param>
        /// <param name="name">Name of store</param>
        /// <param name="location">Location of store</param>
        void InstallCertificates(X509Certificate2Collection collection, StoreName name, StoreLocation location);

        /// <summary>
        /// Removes all given certificates from the given store.
        /// </summary>
        /// <param name="collection">Certificates to remove.</param>
        /// <param name="name">Specifies name of the certificate store to open.</param>
        /// <param name="location">Specifies location of the certificate store.</param>
        void RemoveAllCertificates(X509Certificate2Collection collection, StoreName name, StoreLocation location);

        /// <summary>
        /// Gets a single X509Certificate2 from a file (.cer or .pfx)
        /// </summary>
        /// <param name="filePath">Path to the certificate file</param>
        /// <param name="password">Password for the certificate file. Use null if the certificate is not password protected, or if it is password protected and you want to use AD authentication</param>
        /// <returns>The X509Certificate2</returns>
        X509Certificate2 GetCertificateFromFile(string filePath, string password);

        /// <summary>
        /// Gets a X509Certificate2Collection from a file (.p7b)
        /// </summary>
        /// <param name="filePath"></param>
        /// <returns>The X509Certificate2Collection</returns>
        X509Certificate2Collection GetCertificateCollectionFromFile(string filePath);

        /// <summary>
        /// Gets a cert from store that matches the supplied thumbprint if available.
        /// </summary>
        /// <param name="thumbprint">The thumprint to check for.</param>
        /// <returns>The matching certificate, if found; null otherwise</returns>
        X509Certificate2 GetMatchingCert(string thumbprint);

        /// <summary>
        /// Writes the certificate to a randomly generated temp folder and returns the file path.
        /// </summary>
        /// <param name="cert">The certificate to write.</param>
        /// <param name="password">The cert password.</param>
        /// <returns>The file path to the saved certificate.</returns>
        string WriteCertToRandomTempFolder(X509Certificate2 cert, string password);

        /// <summary>
        /// Retrieves list of certificates in the certificate chain of the given subject.
        /// </summary>
        /// <param name="subjectName">Subject name of the certificate whose chain elements are required.</param>
        /// <param name="storeName">Specifies name of the certificate store to open.</param>
        /// <param name="storeLocation">Specifies location of the certificate store to open.</param>
        /// <returns>List of certificates in the chain of the certificate with given subject name.</returns>
        IEnumerable<X509Certificate2> GetCertificateChain(string subjectName, string storeName, StoreLocation storeLocation);
    }
}