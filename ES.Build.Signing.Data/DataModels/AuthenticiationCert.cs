// <copyright file="AuthenticiationCert.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Data.DataModels;

/// <summary>
/// Class used to serialize the authentication cert data
/// </summary>
public sealed class AuthenticiationCert
{
    /// <summary>
    /// Gets or sets the information needed for ESRP to lookup the certificate in our certificate store
    /// </summary>
    public CertInfo? AuthCert { get; set; }

    /// <summary>
    /// Gets or sets the flag in ESRPClient which authentication strategy to use
    /// </summary>
    public string? AuthenticationType { get; set; }

    /// <summary>
    /// Gets or sets the guid of the application ID associated with ESRP
    /// </summary>
    public string? ClientId { get; set; }

    /// <summary>
    /// Gets or sets the definition of where to find the certificate in your local certificate store
    /// </summary>
    public RequestSigningCert? RequestSigningCert { get; set; }

    /// <summary>
    /// Gets or sets the version
    /// </summary>
    public string? Version { get; set; }

    /// <summary>
    /// Deserialize the JSON
    /// </summary>
    /// <param name="contents">The string json contents to deserialize</param>
    /// <returns>The [AuthenticiationCert] object if parsed; otherwise null</returns>
    public static AuthenticiationCert? Deserialize(string contents)
    {
        return JsonSerializer.Deserialize<AuthenticiationCert>(contents, Constants.DefaultJsonSerializerOptions);
    }
}