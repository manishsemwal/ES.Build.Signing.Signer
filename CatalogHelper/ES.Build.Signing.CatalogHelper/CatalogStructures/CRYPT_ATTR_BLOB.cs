// <copyright file="CRYPT_ATTR_BLOB.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.CatalogHelper.CatalogStructures;

using System;
using System.Runtime.InteropServices;

/// <summary>
/// Structure containing an arbitrary array of bytes.
/// </summary>
[StructLayout(LayoutKind.Sequential)]
internal struct CRYPT_ATTR_BLOB
{
    /// <summary>
    /// Length of data in bytes.
    /// </summary>
    internal uint Length;

    /// <summary>
    /// A pointer to the data buffer.
    /// </summary>
    internal IntPtr Data;
}