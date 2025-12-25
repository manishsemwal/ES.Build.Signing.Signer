// <copyright file="CertificateKeyVaultType.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.SignCertInstaller.Library.Types;

using System.Diagnostics.CodeAnalysis;

/// <summary>
/// The types of certificates in the key vault
/// </summary>
[SuppressMessage("Design", "CA1027:Mark enums with FlagsAttribute", Justification = "Not flags")]
public enum CertificateType
{
    /// <summary>
    ///  Default, do not know the cert type
    /// </summary>
    Unknown = -1,

    /// <summary>
    /// Leaf certificates
    /// </summary>
    Leaf = 0,

    /// <summary>
    /// Test certificates
    /// </summary>
    /// <remarks>
    /// Deprecated, but supported for now.
    /// </remarks>
    [Obsolete("Use Leaf instead")]
#pragma warning disable CA1069 // Enums values should not be duplicated
    Test = 0,
#pragma warning restore CA1069 // Enums values should not be duplicated

    /// <summary>
    /// Root certificates
    /// </summary>
    Root,

    /// <summary>
    /// Intermediate certificates
    /// </summary>
    Intermediate,
}
