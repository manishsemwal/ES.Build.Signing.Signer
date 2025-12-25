// <copyright file="ITestCertificateInfoProvider.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.SignCertInstaller.Interfaces;

/// <summary>
/// Updates CertificateInfo files with details from key vault
/// </summary>
public interface ITestCertificateInfoProvider
{
    /// <summary>
    /// Updates the Certificate Info XML file for the given cert to use the current thumbprint.
    /// If the file does not exist, or the thumbprints are the same, it does nothing.
    /// </summary>
    /// <param name="certName">The name of the incoming certificate.</param>
    /// <param name="certThumbprint">The thumbprint of the incoming certificate.</param>
    /// <returns><code>true</code> if the CertificateInfo XML was updated; <code>false</code> otherwise.</returns>
    /// <exception cref="IOException">The program is unable to update the file.</exception>
    bool UpdateCertificateInfo(string certName, string certThumbprint);

    /// <summary>
    /// Updates certificate info xml files with details from key vault secrets.
    /// File names are constructed from the names of the secrets.
    /// Only the thumbprints in the xml are changed, and only if they differ from what is in key vault.
    /// </summary>
    /// <param name="certInfos">The certificate and details from key vault.</param>
    /// <exception cref="IOException">The program fails to update a file.</exception>
    void UpdateCertificateInfos(CertData[] certInfos);

    /// <summary>
    /// Updates certificate info xml files with details from a name thumbprint mapping
    /// File names are constructed from the certificate name (key in the dictionary)
    /// Only the thumbprints in the xml are changed, and only if they differ from what is in key vault.
    /// </summary>
    /// <param name="certificateNameThumbprints">The certificate name thumbprint mapping.</param>
    /// <exception cref="IOException">The program fails to update a file.</exception>
    void UpdateCertificateInfos(Dictionary<string, string>? certificateNameThumbprints);
}
