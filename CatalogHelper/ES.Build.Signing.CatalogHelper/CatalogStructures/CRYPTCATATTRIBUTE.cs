// <copyright file="CRYPTCATATTRIBUTE.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.CatalogHelper.CatalogStructures;

using System.Runtime.InteropServices;

/// <summary>
/// Structure defines a catalog attribute.
/// https://learn.microsoft.com/en-us/windows/win32/api/mscat/ns-mscat-cryptcatattribute
/// </summary>
[StructLayout(LayoutKind.Sequential)]
internal struct CRYPTCATATTRIBUTE
{
    /// <summary>
    /// The size, in bytes, of this structure.
    /// </summary>
    internal uint Size;

    /// <summary>
    /// Contains the reference tag value.
    /// </summary>
    [MarshalAs(UnmanagedType.LPWStr)]
    internal string ReferenceTag;

    /// <summary>
    /// Bitwise combination of flags.
    /// https://learn.microsoft.com/en-us/windows/win32/api/mscat/ns-mscat-cryptcatattribute
    /// </summary>
    internal uint AttrTypeAndAction;

    /// <summary>
    /// Size of Value in bytes.
    /// </summary>
    internal uint ValueSize;

    /// <summary>
    /// Attribute value.
    /// </summary>
    [MarshalAs(UnmanagedType.LPWStr)]
    internal string Value;

    /// <summary>
    /// Reserved; do not use.
    /// </summary>
    internal uint Reserved;
}