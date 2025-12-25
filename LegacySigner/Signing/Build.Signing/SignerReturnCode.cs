// ----------------------------------------------------------------------------------------
// <copyright file="SignerReturnCode.cs" company="Microsoft">
//      Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Signing
{
    /// <summary>
    /// An enumerated type representing the different return codes for Signer
    /// </summary>
    public enum SignerReturnCode : int
    {
        /// <summary>
        /// Success return code
        /// </summary>
        Success = 0,

        /// <summary>
        /// Failure return code
        /// </summary>
        Failure = -1,

        /// <summary>
        /// Return code for when InstallCertificate in CertificateLoader failed because the user attempted to
        /// install certificates to the LocalMachine store while not an admin. If this happens during razzle setup,
        /// Razzle.cmd is expected to catch this and respond by rerunning the command on an elevated window
        /// </summary>
        InstallCertificateToLocalMachineAdminFailure = -2,

        /// <summary>
        /// Value to report when something prevented child tools from runing
        /// </summary>
        UnknownError = int.MinValue
    }
}