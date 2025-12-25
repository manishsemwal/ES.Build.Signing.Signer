// <copyright file="ResourceConstants.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Data;

/// <summary>
/// Class containing constants for embedded resource files.
/// </summary>
public static class ResourceConstants
{
    /// <summary>
    /// Default value for ScenariosFilePath. Assigned as Embedded source.
    /// </summary>
    public const string ScenariosFilePath = "Scenarios.Scenarios.xml";

    /// <summary>
    /// Default value for EkuValuesFilePath. Assigned as Embedded source.
    /// </summary>
    public const string EkuValuesFilePath = "Scenarios.EkuValues.xml";

    /// <summary>
    /// Default value for CertificateInfoFolderPath. Assigned as Embedded source.
    /// </summary>
    public const string CertificateInfoFolderPath = "Scenarios.CertificateInfo";

    /// <summary>
    /// Default value for Sha384CertificateInfoFolderPath. Assigned as Embedded source.
    /// </summary>
    public const string Sha384CertificateInfoFolderPath = "Scenarios.CertificateInfoSha384";

    /// <summary>
    /// Default value for MLDsa44CertificateInfoFolderPath. Assigned as Embedded source.
    /// </summary>
    public const string MLDsa44CertificateInfoFolderPath = "Scenarios.CertificateInfoMLDsa44";

    /// <summary>
    /// Default value for MLDsa65CertificateInfoFolderPath. Assigned as Embedded source.
    /// </summary>
    public const string MLDsa65CertificateInfoFolderPath = "Scenarios.CertificateInfoMLDsa65";
}