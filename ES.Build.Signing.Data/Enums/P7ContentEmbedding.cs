// <copyright file="P7ContentEmbedding.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Data.Enums;

/// <summary>
/// A enumerated type representing the PKCS7 content embedding.
/// </summary>
public enum P7ContentEmbedding
{
    /// <summary>
    /// Embeds the signed content in the PKCS7.
    /// </summary>
    Embedded = 0,

    /// <summary>
    /// Produces the signed data part of a detached PKCS7.
    /// </summary>
    /// <remarks>
    /// This standard is adopted for signing UEFI secure boot variables
    /// </remarks>
    DetachedSignedData,

    // PKCS7DetachedSignedData // not needed yet
}