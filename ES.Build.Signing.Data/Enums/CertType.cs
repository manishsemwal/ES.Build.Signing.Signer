// <copyright file="CertType.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Data.Enums;

/// <summary>
/// Represents the different certificate types defined in an auth file.
/// </summary>
public enum CertType
{
    /// <summary>
    /// The certificate type is unknown or undefined.
    /// </summary>
    Undefined = 0,

    /// <summary>
    /// An authentication certificate, used to access a key vault or other resource.
    /// </summary>
    AuthCert = 1,

    /// <summary>
    /// A request signing certificate, used to request a flight or production signature from the signing service.
    /// </summary>
    RequestSigningCert = 2,
}