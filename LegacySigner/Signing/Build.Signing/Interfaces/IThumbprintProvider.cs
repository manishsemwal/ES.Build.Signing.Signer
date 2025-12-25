// ----------------------------------------------------------------------------------------
// <copyright file="IThumbprintProvider.cs" company="Microsoft">
//      Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

using System.Collections.Generic;

namespace Microsoft.Build.Signing
{
    /// <summary>
    /// An interface defining IThumbprintProvider
    /// </summary>
    public interface IThumbprintProvider
    {
        /// <summary>
        /// Gets the thumbprint from store.
        /// </summary>
        string GetTestCertThumbprint(string subjectName, ICollection<EnhancedKeyUsage> enhancedKeyUsages, bool validOnly = true);

        /// <summary>
        /// Gets the thumbprint from a thumbprint file if available, or from store otherwise.
        /// </summary>
        /// <param name="certInfo">A CertificateInfo that defines the cert.</param>
        /// <param name="validOnly">True to ignore invalid certs in the store.</param>
        /// <returns>The thumbprint if found.</returns>
        string GetThumbprintFromObjectRootFileOrCertStore(CertificateInfo certInfo, bool validOnly);

        /// <summary>
        /// Gets the thumbprint from a thumbprint file if available, or from store otherwise.
        /// </summary>
        /// <param name="certInfo">A CertificateInfo that defines the cert.</param>
        /// <param name="filePath">The path to a thumbprint file.</param>
        /// <param name="validOnly">True to ignore invalid certs in the store.</param>
        /// <returns>The thumbprint if found.</returns>
        string GetThumbprintFromObjectRootFileOrCertStore(CertificateInfo certInfo, string filePath, bool validOnly);
    }
}