// ---------------------------------------------------------------------------
// <copyright file="ExitReason.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ---------------------------------------------------------------------------

namespace Microsoft.Internal.Windows.Build.Signing.CertInstallation;

public enum ExitReason
{
    /// <summary>
    /// Exited for no reason.
    /// </summary>
    None = -1,

    /// <summary>
    /// BootstrapCerts completed successfully.
    /// </summary>
    Success = 0,

    /// <summary>
    /// No valid build configuration file could be found or loaded, or a required value was missing.
    /// </summary>
    NoValidBuildConfig = 201,

    /// <summary>
    /// A specified configuration file for user options could not be found or was invalid.
    /// </summary>
    InvalidUserConfig = 202,

    /// <summary>
    /// BootstrapCerts was run from a non-elevated command prompt.
    /// </summary>
    ErrorNotElevated = 204,

    /// <summary>
    /// SignCertInstaller was not found at the expected location.
    /// </summary>
    SCI_NotFound = 205,

    /// <summary>
    /// SignCertInstaller cannot authenticate using the default build config in the SSC environment, so skip the call
    /// </summary>
    SCC_CantRunSCIWithDefaultConfig = 206,

    /// <summary>
    /// BootstrapCerts failed when writing certificate installation evidence.
    /// </summary>
    FailedEvidenceCreation = 207,

    /// <summary>
    /// BootstrapCerts failed due to BadImageFormatException.
    /// </summary
    BadImageFormat = 208,

    /// <summary>
    /// BootstrapCerts exited when signing.policy.name was NoSigning.
    /// </summary
    PolicyNoSigning = 209,

    /// <summary>
    /// BootstrapCerts failed due to SignCertInstaller.
    /// </summary
    SCI_Error = 210,

    /// <summary>
    /// A specified configuration option could not be found or was invalid.
    /// </summary>
    InvalidBuildConfig = 211,

    /// <summary>
    /// BootstrapCerts skipped calling SCI.
    /// </summary>
    SCI_Skipped = 212,

    /// <summary>
    /// BootstrapCerts completed successfully with clean.
    /// </summary>
    CleanSuccess = 1001
}