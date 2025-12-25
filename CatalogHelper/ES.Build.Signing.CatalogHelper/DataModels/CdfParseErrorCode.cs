// <copyright file="CdfParseErrorCode.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.CatalogHelper.DataModels;

/// <summary>
/// Type containing error codes for parsing CDF (catalog definition file).
/// https://learn.microsoft.com/en-us/windows/win32/api/mscat/nc-mscat-pfn_cdf_parse_error_callback
/// </summary>
public enum CdfParseErrorCode
{
    /// <summary>
    /// The header section of the CDF
    /// </summary>
    CRYPTCAT_E_AREA_HEADER = 0,

    /// <summary>
    /// A member file entry in the CatalogFiles section of the CDF
    /// </summary>
    CRYPTCAT_E_AREA_MEMBER = 65536,

    /// <summary>
    /// An attribute entry in the CDF
    /// </summary>
    CRYPTCAT_E_AREA_ATTRIBUTE = 131072,

    /// <summary>
    /// The function does not support the attribute.
    /// </summary>
    CRYPTCAT_E_CDF_UNSUPPORTED = 1,

    /// <summary>
    /// The file member already exists.
    /// </summary>
    CRYPTCAT_E_CDF_DUPLICATE = 2,

    /// <summary>
    /// The CatalogHeader or Name tag is missing.
    /// </summary>
    CRYPTCAT_E_CDF_TAGNOTFOUND = 4,

    /// <summary>
    /// The member file name or path is missing.
    /// </summary>
    CRYPTCAT_E_CDF_MEMBER_FILE_PATH = 65537,

    /// <summary>
    /// The function failed to create a hash of the member subject.
    /// </summary>
    CRYPTCAT_E_CDF_MEMBER_INDIRECTDATA = 65538,

    /// <summary>
    /// The function failed to find the member file.
    /// </summary>
    CRYPTCAT_E_CDF_MEMBER_FILENOTFOUND = 65540,

    /// <summary>
    /// The function failed to convert the subject string to a GUID.
    /// </summary>
    CRYPTCAT_E_CDF_BAD_GUID_CONV = 131073,

    /// <summary>
    /// The attribute line is missing one or more elements of its composition including type, object identifier (OID) or name, or value.
    /// </summary>
    CRYPTCAT_E_CDF_ATTR_TOOFEWVALUES = 131074,

    /// <summary>
    /// The attribute contains an invalid OID, or the combination of type, name or OID, and value is not valid.
    /// </summary>
    CRYPTCAT_E_CDF_ATTR_TYPECOMBO = 131076
}
