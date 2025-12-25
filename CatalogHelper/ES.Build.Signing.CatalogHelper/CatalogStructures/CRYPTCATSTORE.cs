// <copyright file="CRYPTCATSTORE.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.CatalogHelper.CatalogStructures;

using System;
using System.Runtime.InteropServices;

/// <summary>
/// The structure represents a catalog file.
/// The CryptCATStoreFromHandle function populates this structure by using the handle returned by CryptCATOpen.
/// https://learn.microsoft.com/en-us/windows/win32/api/mscat/ns-mscat-cryptcatstore
/// </summary>
[StructLayout(LayoutKind.Sequential)]
internal struct CRYPTCATSTORE
{
    /// <summary>
    /// The size, in bytes, of this structure.
    /// </summary>
    internal uint CbStruct;

    /// <summary>
    /// A value that specifies the "PublicVersion" of the catalog file.
    /// (0X100 = 256) for Catalog Version 1
    /// (0X200 = 512) for Catalog Version 2
    /// </summary>
    internal uint DwPublicVersion;

    /// <summary>
    /// Name of the catalog file.
    /// </summary>
    [MarshalAs(UnmanagedType.LPWStr)]
    internal string PwszP7File;

    /// <summary>
    /// A handle to the cryptographic service provider (CSP).
    /// </summary>
    internal IntPtr HProv;

    /// <summary>
    /// A value that specifies the encoding type used for the file. Currently, only X509_ASN_ENCODING and PKCS_7_ASN_ENCODING are being used.
    /// For either current encoding type, use: X509_ASN_ENCODING | PKCS_7_ASN_ENCODING.
    /// </summary>
    internal uint DwEncodingType;

    /// <summary>
    /// A bitwise combination of values mentioned in https://learn.microsoft.com/en-us/windows/win32/api/mscat/ns-mscat-cryptcatstore
    /// </summary>
    internal uint FdwStoreFlags;

    /// <summary>
    /// This member is reserved and must be NULL.
    /// </summary>
    internal IntPtr HReserved;

    /// <summary>
    /// This member is reserved and must be NULL.
    /// </summary>
    internal IntPtr HAttrs;

    /// <summary>
    /// A handle to the decoded bytes.
    /// This member is only set if the file was opened with the CRYPTCAT_OPEN_NO_CONTENT_HCRYPTMSG flag set.
    /// </summary>
    internal IntPtr HCryptMsg;

    /// <summary>
    /// This member is reserved and must be NULL.
    /// </summary>
    internal IntPtr HSorted;
}