// <copyright file="IThumbprintProvider.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

// Ignore Spelling: Thumbprint

namespace ES.Build.Signing.Library;

using System.Security.Cryptography.X509Certificates;

/// <summary>
/// An interface defining IThumbprintProvider
/// </summary>
public interface IThumbprintProvider
{
    /// <summary>
    /// Gets the thumbprint from sign cert installer [LastUpdateToken] and caches for future lookups by subsequent signer calls.
    /// </summary>
    /// <param name="certificateInfo">The certificate info</param>
    /// <returns>The thumbprint if certificateInfo lookup is successful; otherwise null</returns>
    string? GetTestCertThumbprint(CertificateInfo certificateInfo);

    /// <summary>
    /// Gets the thumbprint from SignCertInstaller [LastUpdateToken] or from the local certificate store
    /// and caches for future lookups by subsequent signer calls.
    /// </summary>
    /// <param name="certificateInfo">The certificate info</param>
    /// <param name="storeName">The store name</param>
    /// <returns>The thumbprint</returns>
    string? GetTestCertThumbprint(CertificateInfo certificateInfo, string? storeName);

    /// <summary>
    /// Gets the thumbprint from SignCertInstaller [LastUpdateToken] or from the local certificate store
    /// </summary>
    /// <param name="certificateInfo">The certificate info</param>
    /// <param name="storeCerts">The certificates from the test cert store if opened</param>
    /// <param name="backupCerts">The certificates from the backup cert store if opened</param>
    /// <param name="storeName">The name of the store the current certificate was found in, if not from cache</param>
    /// <param name="expectedStoreName">The name of the store the current certificate is expected in</param>
    /// <returns>The thumbprint of the target certificate if found</returns>
    /// <exception cref="ArgumentException">The certifiacte info lacks a subject or EKUs</exception>
    /// <exception cref="CertificateException">The certificate could not be found in either store</exception>
    string GetTestCertThumbprint(CertificateInfo certificateInfo, X509Certificate2Collection? storeCerts, X509Certificate2Collection? backupCerts, out string? storeName, string? expectedStoreName = null);

    /// <summary>
    /// Gets the thumbprint and store name from in memory or disk cache if it exists
    /// </summary>
    /// <param name="certificateInfo">The certificate info</param>
    /// <returns>The thumbprint and storename if certificateInfo lookup is successful; otherwise null</returns>
    string? GetTestCertThumbprintFromCache(CertificateInfo certificateInfo, out string? storeName);

    /// <summary>
    /// Gets the test certificate thumbprint from the specified X509Certificate2Collection
    /// </summary>
    /// <param name="certificateInfo">The certificate info</param>
    /// <param name="storeCerts">A  collection of certificates to look through.</param>
    /// <returns>The thumbprint or null if not found</returns>
    /// <exception cref="ArgumentException">Certificate info FilePath or Name is invalid</exception>
    string? GetTestCertThumbprintFromCollection(CertificateInfo certificateInfo, X509Certificate2Collection? storeCerts);

    /// <summary>
    /// Gets the thumbprint from the cert store
    /// </summary>
    /// <param name="certificateInfo">The certificate info</param>
    /// <returns>The thumbprint if certificateInfo lookup is successful; otherwise null</returns>
    string? GetTestCertThumbprintFromCertStore(CertificateInfo certificateInfo);

    /// <summary>
    /// Gets the thumbprint from the cert store
    /// </summary>
    /// <param name="certificateInfo">The certificate info</param>
    /// <param name="storeName">The store name</param>
    /// <returns>The thumbprint if certificateInfo lookup is successful; otherwise null</returns>
    string? GetTestCertThumbprintFromCertStore(CertificateInfo certificateInfo, string storeName);

    /// Gets the thumbprint from SignCertInstaller [LastUpdateToken] or from the local certificate store
    /// </summary>
    /// <param name="certificateInfo">The certificate info</param>
    /// <param name="storeCerts">The certificates from the test cert store if opened</param>
    /// <param name="backupCerts">The certificates from the backup cert store if opened</param>
    /// <param name="storeName">The name of the store the current certificate was found in, if not from cache</param>
    /// <param name="expectedStoreName">The name of the store the current certificate is expected in</param>
    /// <returns>The thumbprint of the target certificate if found</returns>
    /// <exception cref="ArgumentException">The certifiacte info lacks a subject or EKUs</exception>
    /// <exception cref="CertificateException">The certificate could not be found in either store</exception>
    string GetTestCertThumbprintFromCertStore(CertificateInfo certificateInfo, X509Certificate2Collection? storeCerts, X509Certificate2Collection? backupCerts, out string? storeName, string? expectedStoreName = null);

    /// <summary>
    /// Writes the last update token thumbprint data to a disk cache
    /// Queries the SignCertInstaller LastUpdateToken data and extracts the scenario and thumbprint into small
    /// files into [Variables.ThumbprintsFolderPath] with the name of [CertificateInfoName]-[Thumbprint]
    /// </summary>
    /// <param name="certificateInfo">The certificate info</param>
    /// <exception cref="ArgumentException">certificate info is null</exception>
    void WriteToLastUpdateTokenDiskCache(CertificateInfo certificateInfo);
}