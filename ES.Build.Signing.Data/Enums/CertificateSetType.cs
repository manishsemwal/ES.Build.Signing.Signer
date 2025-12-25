// <copyright file="CertificateSetType.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Data.Enums;

/// <summary>
/// The types of certificate sets
/// </summary>
public enum CertificateSetType : int
{
    /// <summary>
    /// Values when we don't find anything on the JSON
    /// </summary>
    Unknown = 0,

    /// <summary>
    /// A set containing test certificates
    /// </summary>
    /// <remarks>
    /// Only use this when running in windows build environment and the test xml info files need updating
    /// </remarks>
    Test = 1,

    /// <summary>
    /// A set containing optional certificates
    /// </summary>
    [Obsolete("Please use General instead")]
    Optional = 2,

    /// <summary>
    /// A set containing general certificates
    /// </summary>
    General = 2
}