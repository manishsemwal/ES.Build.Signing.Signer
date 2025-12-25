// <copyright file="AlgorithmType.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Data.Enums;

/// <summary>
/// An enumerated type representing signature algorithm types.
/// </summary>
public enum AlgorithmType
{
    /// <summary>
    /// The SHA1 algorithm.
    /// </summary>
    [Obsolete(
    "This enum is used to describe signature algorithm types. " +
    "HashAlgorithmName should be used to specify a specific hash algorithm.")]
    Sha1 = 0,

    /// <summary>
    /// The SHA2 algorithm.
    /// </summary>
    [Obsolete(
    "This enum is used to describe signature algorithm types. " +
    "HashAlgorithmName should be used to specify a specific hash algorithm.")]
    Sha2,

    /// <summary>
    /// Both SHA1 and SHA2 algorithms.
    /// </summary>
    [Obsolete(
    "This enum is used to describe signature algorithm types. " +
    "HashAlgorithmName should be used to specify a specific hash algorithm.")]
    Sha1And2,

    /// <summary>
    /// The SHA384 algorithm.
    /// </summary>
    [Obsolete(
    "This enum is used to describe signature algorithm types. " +
    "HashAlgorithmName should be used to specify hash algorithms.")]
    Sha384,

    /// <summary>
    /// Represents the RSA algorithm type.
    /// </summary>
    RSA,

    /// <summary>
    /// Elliptical Curve Cryptography algorithm type.
    /// </summary>
    Ecc,

    /// <summary>
    /// Represents the MLDsa44 algorithm type.
    /// </summary>
    MLDsa44,

    /// <summary>
    /// Represents the MLDsa65 algorithm type.
    /// </summary>
    MLDsa65,

    /// <summary>
    /// Represents the MLDsa65 algorithm type.
    /// </summary>
    MLDsa87
}