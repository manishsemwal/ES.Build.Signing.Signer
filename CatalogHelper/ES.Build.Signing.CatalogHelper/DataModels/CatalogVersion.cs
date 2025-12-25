// <copyright file="CatalogVersion.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.CatalogHelper.DataModels;

/// <summary>
/// Version of the catalog file format.
/// </summary>
internal enum CatalogVersion
{
    /// <summary>
    /// Version 1 file format.
    /// </summary>
    CRYPTCAT_VERSION_1 = 0x100,

    /// <summary>
    /// Version 2 file format.
    /// Windows 8 and Windows Server 2012: Support for this value begins.
    /// </summary>
    CRYPTCAT_VERSION_2 = 0x200
}