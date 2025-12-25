// <copyright file="ErrorCode.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Certificates.Enums;

/// <summary>
/// Unique error codes for Signing specific errors to assist the triage process in the build
/// </summary>
public enum ErrorCode
{
    /// <summary>
    /// None: Default
    /// </summary>
    None = 0,

    /// <summary>
    /// ERROR_FILE_NOT_FOUND
    /// 2 (0x2)
    /// The system cannot find the file specified.
    /// https://docs.microsoft.com/en-us/windows/win32/debug/system-error-codes--0-499-
    /// </summary>
    FileNotFound = 2,

    /// <summary>
    /// SGNR0005: File access error
    /// </summary>
    FileAccessError = 5,

    /// <summary>
    /// ERROR_BAD_ARGUMENTS
    /// 160 (0xA0)
    /// </summary>
    BadArguments = 160,

    /// <summary>
    /// The wait operation timed out.
    /// </summary>
    WaitTimeout = 258,

    /// <summary>
    /// Unhandled exception error
    /// </summary>
    UnhandledException = 1000,

    /// <summary>
    /// Options provided to run the command are not supported.
    /// </summary>
    UnsupportedOptions = 1020,

    /// <summary>
    /// CertificateRequester error code: Error when creating folder to store .req files.
    /// </summary>
    CertificateRequestFolderError = 1052,

    /// <summary>
    /// Error when locally generating certificate request and key pair.
    /// </summary>
    CertificateRequestGenerationError = 1053,

    /// <summary>
    /// Error when attempting to import a certificate to a key vault.
    /// </summary>
    AkvHelperCertifiicateImportError = 1054,

    /// <summary>
    /// Error when attempting to access the certificate store.
    /// </summary>
    CertificateStoreError = 1055,

    /// <summary>
    /// CertificateRequester error code: One or more certificate operations failed.
    /// </summary>
    OneOrMoreCertificateOperationsFailed = 1896,
}