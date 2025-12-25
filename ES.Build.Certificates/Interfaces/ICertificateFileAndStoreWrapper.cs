// <copyright file="ICertificateFileAndStoreWrapper.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Certificates.Interfaces;

using System.Collections.Generic;

/// <summary>
/// An interface defining a CertificateFileAndStoreWrapper
/// </summary>
public interface ICertificateFileAndStoreWrapper
{
    /// <summary>
    /// Gets all the set of certificates from the given store
    /// </summary>
    /// <param name="name">Name of the store</param>
    /// <param name="location">Location of the store</param>
    /// <returns>All certs from that store</returns>
    X509Certificate2Collection? GetCertificateCollectionFromStore(string name, StoreLocation location);

    /// <summary>
    /// Installs all the given set of certificates to the given store
    /// </summary>
    /// <param name="collection">The list of certificates to install</param>
    /// <param name="storeName">Name of the store</param>
    /// <param name="location">Location of the store</param>
    void InstallCertificates(X509Certificate2Collection collection, string storeName, StoreLocation location);

    /// <summary>
    /// Removes the set of given certificates from the given store.
    /// </summary>
    /// <param name="collection">The list of certificates to remove.</param>
    /// <param name="storeName">Specifies the name of the certificate store to open.</param>
    /// <param name="location">Specifies the location of the certificate store.</param>
    void RemoveAllCertificates(X509Certificate2Collection collection, string storeName, StoreLocation location);

    /// <summary>
    /// Gets a single X509Certificate2 from a file (.cer or .pfx)
    /// </summary>
    /// <param name="filePath">Path to the certificate file</param>
    /// <param name="password">Password for the certificate file. Use null if the certificate is not password protected, or if it is password protected and you want to use AD authentication</param>
    /// <returns>The X509Certificate2</returns>
    X509Certificate2? GetCertificateFromFile(string filePath, string password);

    /// <summary>
    /// Gets a X509Certificate2Collection from a file (.p7b)
    /// </summary>
    /// <param name="filePath"></param>
    /// <param name="password"></param>
    /// <returns>The X509Certificate2Collection</returns>
    X509Certificate2Collection? GetCertificateCollectionFromFile(string filePath, string password = "");

    /// <summary>
    /// Gets a cert from store that matches the supplied thumbprint if available.
    /// </summary>
    /// <param name="thumbprint">The thumbprint to check for.</param>
    /// <returns>The matching certificate, if found; null otherwise</returns>
    X509Certificate2? GetCertByThumbprint(string thumbprint);

    /// <summary>
    /// Gets a cert from store that matches the supplied thumbprint if available.
    /// </summary>
    /// <param name="thumbprint">The thumbprint to check for.</param>
    /// <param name="storeName">The name of the store to check.</param>
    /// <param name="location">The location of the store to check.</param>
    /// <returns>The matching certificate, if found; null otherwise</returns>
    X509Certificate2? GetCertByThumbprint(string thumbprint, string storeName = "ES_Test", StoreLocation location = StoreLocation.CurrentUser);

    /// <summary>
    /// Writes the certificate to a randomly generated temp folder and returns the file path.
    /// </summary>
    /// <param name="cert">The certificate to write.</param>
    /// <param name="password">The cert password.</param>
    /// <returns>The file path to the saved certificate.</returns>
    string WriteCertToRandomTempFolder(X509Certificate2 cert, string password);

    /// <summary>
    /// Retrieves the list of certificates in the certificate chain of the given subject.
    /// </summary>
    /// <param name="subjectName">The Subject name of the certificate whose chain elements are required.</param>
    /// <param name="storeName">Specifies name of the certificate store to open.</param>
    /// <param name="storeLocation">Specifies the location of the certificate store to open.</param>
    /// <returns>The list of certificates in the chain of the certificate with given subject name.</returns>
    List<X509Certificate2> GetCertificateChain(string subjectName, string storeName, StoreLocation storeLocation);

    /// <summary>
    /// Copies a certificate from one store to another.
    /// </summary>
    /// <param name="thumbprint"></param>
    /// <param name="sourceStoreName"></param>
    /// <param name="destStoreName"></param>
    /// <param name="sourceStoreLocation"></param>
    /// <param name="destStoreLocation"></param>
    void CopyCertificateToAlternateStore(string thumbprint, string sourceStoreName, string destStoreName, StoreLocation sourceStoreLocation = StoreLocation.CurrentUser, StoreLocation destStoreLocation = StoreLocation.CurrentUser);
}