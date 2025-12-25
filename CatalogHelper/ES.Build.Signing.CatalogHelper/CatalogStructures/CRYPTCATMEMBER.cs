// <copyright file="CRYPTCATMEMBER.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.CatalogHelper.CatalogStructures;

using System;
using System.Runtime.InteropServices;

/// <summary>
/// Structure provides information about a catalog member.
/// https://learn.microsoft.com/en-us/windows/win32/api/mscat/ns-mscat-cryptcatmember
/// </summary>
[StructLayout(LayoutKind.Sequential)]
internal struct CRYPTCATMEMBER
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
    /// Contains the file name.
    /// </summary>
    [MarshalAs(UnmanagedType.LPWStr)]
    internal string FileName;

    /// <summary>
    /// GUID that identifies the subject type.
    /// </summary>
    internal Guid SubjectType;

    /// <summary>
    /// Value that specifies the member flags.
    /// </summary>
    internal uint MemberFlags;

    /// <summary>
    /// A pointer to data.
    /// </summary>
    internal IntPtr IndirectDataPtr;

    /// <summary>
    /// Value that specifies the certificate version.
    /// </summary>
    internal uint CertVersion;

    /// <summary>
    /// Reserved; do not use.
    /// </summary>
    internal uint Reserved1;

    /// <summary>
    /// Reserved; do not use.
    /// </summary>
    internal IntPtr Reserved2;

    /// <summary>
    /// A <see cref="CRYPT_ATTR_BLOB"/> structure that contains encoded indirect data.
    /// </summary>
    internal CRYPT_ATTR_BLOB EncodedIndirectData;

    /// <summary>
    /// A <see cref="CRYPT_ATTR_BLOB"/> structure that contains encoded member information.
    /// </summary>
    internal CRYPT_ATTR_BLOB EncodedMemberInfo;
}