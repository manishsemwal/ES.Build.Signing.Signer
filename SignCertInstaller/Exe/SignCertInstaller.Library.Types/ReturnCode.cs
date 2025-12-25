// <copyright file="ReturnCode.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.SignCertInstaller.Library.Types;

/// <summary>
/// Return codes for the installer
/// </summary>
public enum ReturnCode
{
    /// <summary>
    /// Success return code
    /// </summary>
    Success = 0,

    /// <summary>
    /// Failure Return Code
    /// </summary>
    Failure = -1,

    /// <summary>
    /// Indicates that the caller needs to elevate to install root certificates
    /// </summary>
    RootCertificateNeedElevation = -2,

    /// <summary>
    /// Indicates that SigncertInstaller did not do anything because it was not enabled
    /// </summary>
    SignCertInstallerNotEnabled = -3,

    /// <summary>
    /// Indicates that permission to download certificates is forbidden
    /// </summary>
    Forbidden = -4,

    /// <summary>
    /// Indicates that a bad argument was passed
    /// </summary>
    BadCommandLine = -5,

    /// <summary>
    /// Indicates that the request file is invalid
    /// </summary>
    BadRequestFile = -6,

    /// <summary>
    /// Indicates that an authentication token could not be obtained
    /// </summary>
    NoAuthToken = -7,

    /// <summary>
    /// Indicates a time-out when all the keyvaults are in-accessible
    /// </summary>
    TimedOut = -8,

    /// <summary>
    /// Indicates that no key vault could be opened for download
    /// </summary>
    KeyVaultsUnavailable = -9,

    /// <summary>
    /// Indicates that a secret is missing from the key vault
    /// </summary>
    SecretMissingFromKeyVault = -10,

    /// <summary>
    /// Indicates that a secret was present in the key vault but could not be downloaded
    /// </summary>
    SecretDownloadFailure = -11,

    /// <summary>
    /// Indicates that a specified certificate file was not found on disk
    /// </summary>
    CertificateFileNotFound = -12,

    /// <summary>
    /// Indicates that a certificate file was found but could not be opened
    /// </summary>
    CertFileLoadFailure = -13,

    /// <summary>
    /// Indicates that there was an error accessing the local certificate store
    /// </summary>
    CertStoreOpenFailure = -14,

    /// <summary>
    /// Indicates that a downloaded certificate could not be installed to the local certificate store
    /// </summary>
    CertStoreInstallFailure = -15,

    /// <summary>
    /// Indicates that installing certificates from file to cert store failed
    /// </summary>
    FileToCertStoreInstallFailure = -16,

    /// <summary>
    /// Indicates that generating and installing certificates to the cert store failed
    /// </summary>
    SelfSignedToCertStoreInstallFailure = -17,

    /// <summary>
    /// Indicates that the system does not have enough disk space for certificate installation
    /// </summary>
    NotEnoughDiskSpace = -18,

    /// <summary>
    /// Indicates that certificates cannot be installed because the user profile is temporary
    /// </summary>
    TemporaryProfile = -19,

    /// <summary>
    /// Indicates that an unknown error occurred
    /// </summary>
    Unknown = -10000,
}