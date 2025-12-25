// ----------------------------------------------------------------------------------------
// <copyright file="ICertificateInfoProvider.cs" company="Microsoft">
//      Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Signing
{
    using System.Collections.Generic;

    /// <summary>
    /// An interface defining a Certificate Info provider.
    /// </summary>
    public interface ICertificateInfoProvider
    {
        /// <summary>
        /// Gets the certificate information.
        /// </summary>
        /// <param name="certificate">The name of the certificate to retrieve information for.</param>
        /// <returns>The certificate information.</returns>
        CertificateInfo GetCertificateInfo(string certificate);

        /// <summary>
        /// Gets a list of all available CertificateInfos
        /// </summary>
        /// <returns>List of all available CertificateInfos</returns>
        List<CertificateInfo> GetAllCertificateInfos();
    }
}
