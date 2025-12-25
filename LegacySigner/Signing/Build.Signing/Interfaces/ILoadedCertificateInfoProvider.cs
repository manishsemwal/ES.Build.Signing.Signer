// ----------------------------------------------------------------------------------------
// <copyright file="ILoadedCertificateInfoProvider.cs" company="Microsoft">
//      Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Signing
{
    using System.Collections.Generic;

    /// <summary>
    /// An interface defining a LoadedCertificateInfo provider
    /// </summary>
    public interface ILoadedCertificateInfoProvider
    {
        /// <summary>
        /// Gets the LoadedCertificateInfos described by the given json file
        /// </summary>
        /// <param name="jsonFilePath">Path to the json file describing the LoadedCertificateInfos</param>
        /// <returns>The LoadedCertificateInfos described by the json</returns>
        List<LoadedCertificateInfo> GetLoadedCertificateInfos(string jsonFilePath);

        /// <summary>
        /// Gets the LoadedCertificateInfos for the root certificates
        /// </summary>
        List<LoadedCertificateInfo> GetLoadedCertificateInfosForRootCertificates();

        /// <summary>
        /// Gets the LoadedCertificateInfos for the intermediate certificates
        /// </summary>
        List<LoadedCertificateInfo> GetLoadedCertificateInfosForIntermediateCertificates();

        /// <summary>
        /// Gets the LoadedCertificateInfos for the test certificates
        /// </summary>
        List<LoadedCertificateInfo> GetLoadedCertificateInfosForTestCertificates();
    }
}