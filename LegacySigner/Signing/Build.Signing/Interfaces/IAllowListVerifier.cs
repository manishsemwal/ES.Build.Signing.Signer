// ----------------------------------------------------------------------------------------
// <copyright file="IAllowListVerifier.cs" company="Microsoft">
//      Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Signing
{
    using System.Collections.Generic;

    /// <summary>
    /// An interface defining a allow list verifier.
    /// </summary>
    public interface IAllowListVerifier
    {
        /// <summary>
        /// Verifies the the files match the allow list of the provided certificate.
        /// </summary>
        /// <param name="certificateInfo">The certificate information.</param>
        /// <param name="files">The files.</param>
        /// <param name="testSignedBuild">Indicates if this is a test signed build.</param>
        /// <returns>True if all the files are valid, false otherwise.</returns>
        bool VerifyAllowList(CertificateInfo certificateInfo, IEnumerable<string> files, bool testSignedBuild);
    }
}
