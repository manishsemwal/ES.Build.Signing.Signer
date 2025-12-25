// <copyright file="GenericConstants.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

// Ignore Spelling: Signtool Eku Thumbprints Esrp Prs Authenticode Sha

namespace ES.Build.Signing.Library;

/// <summary>
/// Class containing generic constants.
/// </summary>
public static class GenericConstants
{
    /// <summary>
    /// Represents "SigntoolSign" operation code.
    /// </summary>
    public const string SigntoolSignOperationCode = "SigntoolSign";

    /// <summary>
    /// Represents "SigntoolSignNoVerify" operation code.
    /// </summary>
    public const string SigntoolSignNoVerifyOperationCode = "SigntoolSignNoVerify";

    /// <summary>
    /// Represents "Authenticode_SignTool_FDSHA256" operation code.
    /// </summary>
    public const string AuthenticodeSignToolOperationCode = "Authenticode_SignTool_FDSHA256";

    /// <summary>
    /// Default value for EsrpDefaultConfig.
    /// </summary>
    public const string EsrpDefaultConfig = "ESRPConfig";

    /// <summary>
    /// File to invalidate cache.
    /// </summary>
    public const string InvalidateCache = "invalidatecache";

    /// <summary>
    /// Folder to hold machine specific data.
    /// </summary>
    public const string MachineDataFolderName = ".machinedata";

    /// <summary>
    /// Folder to hold certificate thumbprints.
    /// </summary>
    public const string ThumbprintsFolderName = "thumbprints";

    /// <summary>
    /// Folder to hold certificate thumbprints.
    /// </summary>
    public const string ExpirationDateFolderName = "expirationdate";

    /// <summary>
    /// Folder to hold signer related files
    /// </summary>
    public const string Signing = "signing";

    /// <summary>
    /// Desktop signing tools folder.
    /// </summary>
    public const string DesktopSigningToolsDir = "DesktopSigningTools";

    /// <summary>
    /// Signer response file name.
    /// </summary>
    public const string SignerResponseFileName = "SigningStaticOptions.rsp";

    /// <summary>
    /// Name of the .lst file containing ESRP COPS filenames to be read from OS repo.
    /// </summary>
    public const string SignerEsrpCopsFilesOverrideListFileName = "SignerEsrpCopsFilesOverride.lst";

    /// <summary>
    /// PRS Id to skip ESRP signing.
    /// </summary>
    public const string DisabledPrsId = "disabled";

    /// <summary>
    /// PRS Id to skip ESRP signing as in policy files in OS repo.
    /// </summary>
    public const string LegacyDisabledPrsId = "000";

    /// <summary>
    /// Name of the file which contains BuildId for ADO or prime build run.
    /// </summary>
    public const string ADOBuildIdFileName = "__adobuildid_uncached__";

    /// <summary>
    /// Name of the file which contains branch name variables.
    /// </summary>
    public const string BranchFileName = "__bldbranch__";

    /// <summary>
    /// Represents the long path prefix.
    /// </summary>
    public const string LongPathPrefix = @"\\?\";

    /// <summary>
    /// ESRPClient configuration filename.
    /// </summary>
    public const string ConfigJson = "Config.json";

    /// <summary>
    /// ESRPClient configuration scan filename.
    /// </summary>
    public const string ConfigScanJson = "ConfigScan.json";

    /// <summary>
    /// ESRPClient policy filename.
    /// </summary>
    public const string PolicyJson = "Policy.json";

    /// <summary>
    /// ESRPClient scan only policy filename.
    /// </summary>
    public const string PolicyScanJson = "PolicyScanOnly.json";

    /// <summary>
    /// ESRP Scan initial scan status wait time.
    /// </summary>
    public const int ScanWaitInitialSeconds = 6;

    /// <summary>
    /// ESRP Scan Status wait time.
    /// </summary>
    public const int ScanWaitSeconds = 30;

    /// <summary>
    /// ESRPClient digest sign policy filename.
    /// </summary>
    public const string PolicyDigestSignJson = "Policy_DigestSign.json";

    /// <summary>
    /// ESRPClient digest lazy scan policy filename.
    /// </summary>
    public const string PolicyDigestLazyScanJson = "Policy_DigestLazyScan.json";

    /// <summary>
    /// ESRPClient digest only policy filename.
    /// </summary>
    public const string PolicyDigestOnlyJson = "Policy_DigestOnly.json";

    /// <summary>
    /// Tool name for Cose signing.
    /// </summary>
    public const string CoseToolName = "COSE";
}