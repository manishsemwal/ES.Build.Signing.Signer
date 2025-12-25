// <copyright file="HashType.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Data.Enums;

/// <summary>
/// An enumerated type representing the hash type.
/// </summary>
public enum HashType
{
    /// <summary>
    /// The file hash.
    /// </summary>
    File,

    /// <summary>
    /// The page hash.
    /// </summary>
    Page,

    /// <summary>
    /// The block hash.
    /// </summary>
    Block
}
