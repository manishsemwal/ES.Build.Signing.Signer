// <copyright file="CatalogEncodingType.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.CatalogHelper.DataModels;

/// <summary>
/// Encoding type used for the file.
/// </summary>
[Flags]
internal enum CatalogEncodingType
{
    /// <summary>
    /// ASN.1 encoding of X.509 certificate.
    /// </summary>
    X509_ASN_ENCODING = 0x00000001,

    /// <summary>
    /// ASN.1 encoding of PKCS #7 message.
    /// </summary>
    PKCS_7_ASN_ENCODING = 0x00010000
}