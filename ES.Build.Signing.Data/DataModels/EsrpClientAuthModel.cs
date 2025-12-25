// <copyright file="EsrpClientAuthModel.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Data.DataModels;

/// <summary>
/// This class holds a set of EsrpClient authentication parameters read from an auth.json file.
/// </summary>
public sealed class EsrpClientAuthModel
{
    /// <summary>
    /// Gets or sets the auth file version.
    /// </summary>
    public string? Version { get; set; }

    /// <summary>
    /// Gets or sets the type of authentication.
    /// </summary>
    public string? AuthenticationType { get; set; }

    /// <summary>
    /// Gets or sets the client Id to use for authentication.
    /// </summary>
    public string? ClientId { get; set; }

    /// <summary>
    /// Gets or sets the deserialized authentication certificate object.
    /// </summary>
    public CertInfo? AuthCert { get; set; }

    /// <summary>
    /// Gets or sets the deserialized request signing certificate object.
    /// </summary>
    public RequestSigningCert? RequestSigningCert { get; set; }

    /// <summary>
    /// Gets or sets the certificates list in the cert chain for different certificate types defined in an auth file.
    /// </summary>
    public Dictionary<CertType, IEnumerable<X509Certificate2>> CertsChain { get; } = [];
}