// <copyright file="CertificateSetType.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.SignCertInstaller.Library.Types;

using System;
using System.Diagnostics.CodeAnalysis;

/// <summary>
/// The types of certificate sets
/// </summary>
[SuppressMessage("Design", "CA1027:Mark enums with FlagsAttribute", Justification = "Not flags")]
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
#pragma warning disable CA1069 // Enums values should not be duplicated
    General = 2
#pragma warning restore CA1069 // Enums values should not be duplicated
}
