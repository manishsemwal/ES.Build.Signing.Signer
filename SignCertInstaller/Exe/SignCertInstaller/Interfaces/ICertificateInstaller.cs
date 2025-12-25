// <copyright file="ICertificateInstaller.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.SignCertInstaller.Interfaces;

/// <summary>
/// Class for installing certificates
/// </summary>
public interface ICertificateInstaller
{
    /// <summary>
    /// The AppSettings object for the current run
    /// </summary>
    AppSettings AppSettings { get; }

    /// <summary>
    /// Converts a secret, with additional Secret checks on behavior
    /// </summary>
    /// <param name="secret">The key vault secret to convert</param>
    /// <returns>The converted CertInfo</returns>
    CertData ConvertFromSecret(KeyVaultSecret secret);

    /// <summary>
    /// Install the given certificates to the given store
    /// </summary>
    /// <param name="certInfos">The certificates to install</param>
    /// <param name="storeName">The store name to install too</param>
    /// <param name="storeLocation">The store location to install too</param>
    /// <param name="criteria">The criteria to use for matching, if a match is found, the matching certs will be removed as a clean action</param>
    /// <returns>A ReturnResult with the result of each cert install action</returns>
    ReturnResult InstallCertificateSecrets(CertData[] certInfos, string storeName, StoreLocation storeLocation, CertMatchCriteria criteria = CertMatchCriteria.Thumbprint);

    /// <summary>
    /// Installs the given certificates to the given store with the specified match criteria
    /// </summary>
    /// <param name="toInstall">The name cert pair to install</param>
    /// <param name="exportable">If this is true, the cert will be installed as exportable to the store</param>
    /// <param name="storeName">The store name to install too</param>
    /// <param name="storeLocation">The store location to install too</param>
    /// <param name="criteria">The criteria to use for matching, if a match is found, the matching certs will be removed as a clean action</param>
    /// <returns>A ReturnResult with the result of each cert install action</returns>
    ReturnResult InstallCertificateCollection(Dictionary<string, X509Certificate2> toInstall, bool exportable, string storeName, StoreLocation storeLocation, CertMatchCriteria criteria = CertMatchCriteria.Thumbprint);

    /// <summary>
    /// Gets the certificate from the file system and populates the CertInfo object
    /// </summary>
    /// <param name="certInfo">The certificate info object to populate</param>
    /// <param name="secretSpecification">The information about the secret which should have the file path</param>
    /// <returns>The original <see cref="CertData"/> with the populated <see cref="X509Certificate2"/> object</returns>
    /// <exception cref="FileNotFoundException">Thrown if the secret specification's file path is not to a valid certificate</exception>
    /// <exception cref="InvalidOperationException">Thrown if the certificate can't be opened</exception>
    /// <exception cref="ArgumentNullException">Thrown if the preconditions are null</exception>   
    public CertData PopulateCertificateFromFileSystem(CertData certInfo, FileWriteSecretSpecification secretSpecification);

    /// <summary>
    /// Gets the root and intermediates for a set of leaf certificates
    /// </summary>
    /// <param name="certInfos">The leaf certificates to inspect</param>
    /// <returns>A tuple with the roots and intermediate certificates populated</returns>
    (CertData[] roots, CertData[] intermediates) GetRootsAndIntermediates(CertData[] certInfos);
}