// <copyright file="ErrorCodes.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Library;

/// <summary>
/// Unique error codes for Signing specific errors to assist the triage process in the build
/// </summary>
public enum ErrorCodes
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
    /// SGNR0001: ESRP signing error
    /// </summary>
    ESRPSigningError = 1021,

    /// <summary>
    /// Error in authenticode signing option.
    /// </summary>
    AuthenticodeSignError = 1022,

    /// <summary>
    /// Error in scenario check option.
    /// </summary>
    CheckScenarioError = 1023,

    /// <summary>
    /// Scan detected malware.
    /// </summary>
    MalwareDetected = 1024,

    /// <summary>
    /// Error in generating .signinfo file.
    /// </summary>
    SignInfoGenError = 1025,

    /// <summary>
    /// Error in strong name policy check option.
    /// </summary>
    SnPolicyCheckError = 1026,

    /// <summary>
    /// Error in strong name signing option.
    /// </summary>
    StrongNameSignError = 1027,

    /// <summary>
    /// Error in validating thumbprints option.
    /// </summary>
    ValidateThumbprintsError = 1028,

    /// <summary>
    /// Failed to find thumbprints folder.
    /// </summary>
    ThumbprintsFolderPathNotFound = 1029,

    /// <summary>
    /// Certificate thumbprint mismatch.
    /// </summary>
    CertificateThumbprintMismatch = 1030,

    /// <summary>
    /// Error in writing thumbprints option.
    /// </summary>
    WriteThumbprintsError = 1031,

    /// <summary>
    /// Error when deserializing.
    /// </summary>
    DeserializeError = 1032,

    /// <summary>
    /// Error when reading the certificate store.
    /// </summary>
    CertificateStoreReadError = 1033,

    /// <summary>
    /// Error when reading PrsID data.
    /// </summary>
    PrsIDError = 1034,

    /// <summary>
    /// General error when executing process with errors.
    /// </summary>
    ExecuteProcessError = 1035,

    /// <summary>
    /// SignTool error.
    /// </summary>
    SignToolError = 1036,

    /// <summary>
    /// AllowList error.
    /// </summary>
    AllowListError = 1037,

    /// <summary>
    /// Process executor error.
    /// </summary>
    ProcessHelperError = 1038,

    /// <summary>
    /// Error while executing handle.exe.
    /// </summary>
    HandleError = 1039,

    /// <summary>
    /// Unrecoverable error while performing parallel operation.
    /// </summary>
    ParallelOperationError = 1040,

    /// <summary>
    /// Failed to find required certificate.
    /// </summary>
    CertificateMissing = 1041,

    /// <summary>
    /// Error code for <see cref="GenerateStaticResponseFileCommand"/>
    /// </summary>
    GenerateStaticResponseFileError = 1042,

    /// <summary>
    /// Error code indicating PRS ID was null or empty.
    /// </summary>
    PrsIdInvalidError = 1044,

    /// <summary>
    /// Error when signing during write expiration date command.
    /// </summary>
    SigningWriteExpirationDateError = 1045,

    /// <summary>
    /// Error when reading expiration date.
    /// </summary>
    ReadExpirationDateError = 1046,

    /// <summary>
    /// Error when writing expiration date.
    /// </summary>
    WriteExpirationDateError = 1047,

    /// <summary>
    /// Error when writing expiration date command.
    /// </summary>
    WriteExpirationDateCommandError = 1048,

    /// <summary>
    /// Error when reading invalidate cache file.
    /// </summary>
    ReadInvalidateCacheError = 1049,

    /// <summary>
    /// Error when requesting test certificates.
    /// </summary>
    CertificateRequestError = 1050,

    /// <summary>
    /// Error when the content of the file being read is not in the correct format.
    /// </summary>
    InvalidDataFormatError = 1051,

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
    /// ESRP SubmitScan error.
    /// </summary>
    ESRPSubmitScanningError = 1056,

    /// <summary>
    /// ESRP StatusScan error.
    /// </summary>
    ESRPScanningStatusError = 1057,

    /// <summary>
    /// ESRP Scan found malware error.
    /// </summary>
    ESRPScanMalwareFoundError = 1058,

    /// <summary>
    /// ESRP Scan did not complete error.
    /// </summary>
    ESRPScanTimeoutError = 1059,

    /// <summary>
    /// ESRP Scan pending results error.
    /// </summary>
    ESRPScanPendingResults = 1060,

    /// <summary>
    /// ESRP Scan failed error, retrying will not help.
    /// </summary>
    ESRPScanFailedDoNotRetry = 1061,

    /// <summary>
    /// ESRP Scan failed error, retrying might work.
    /// </summary>
    ESRPScanFailedCanRetry = 1062,

    /// <summary>
    /// CoseSignTool error code: The payload or signature file that was read had no content.
    /// </summary>
    CoseSignEmptySourceFileError = 1895,

    /// <summary>
    /// CoseSignTool error code: No certificate could be found in the local Certificate Store to match the specified thumbprint.
    /// </summary>
    CoseSignStoreCertificateNotFoundError = 1889,

    /// <summary>
    /// CertificateRequester error code: One or more certificate operations failed.
    /// </summary>
    OneOrMoreCertificateOperationsFailed = 1896,

    /// <summary>
    /// Error code for Win32Exception:
    /// The application has failed to start because its side-by-side configuration is incorrect. See the application event log for more detail.
    /// 0x000036B1 - ERROR_SXS_CANT_GEN_ACTCTX
    /// </summary>
    WIN32_ERROR_SXS_CANT_GEN_ACTCTX = 0x000036B1,

    /// <summary>
    /// Exit code for 'The operation was canceled by the user.'
    /// https://learn.microsoft.com/en-us/windows/win32/debug/system-error-codes--1000-1299-
    /// </summary>
    ERROR_CANCELLED = 1223,

    /// <summary>
    /// Exit code for razzle unattended elevated prompt.
    /// </summary>
    RazzleUnattendedElevatedPromptError = 89
}