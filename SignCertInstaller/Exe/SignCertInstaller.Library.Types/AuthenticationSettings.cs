// <copyright file="AuthenticationSettings.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.SignCertInstaller.Library.Types;

using System.Security.Cryptography.X509Certificates;
using Newtonsoft.Json;

/// <summary>
/// Specifies the key vault authentication mechanism.
/// </summary>
public sealed class AuthenticationSettings
{

    /// <summary>
    /// Gets or sets boolean indicating the tool is being run in an official build environment.
    /// </summary>
    [JsonProperty]
    public bool AllowInteractive { get; set; }

    /// <summary>
    /// Gets or sets the store name of where the auth cert is located.
    /// </summary>
    [JsonProperty]
    public string? AuthCertStoreName { get; set; }

    /// <summary>
    /// Gets or sets the store location of where the auth cert is located.
    /// </summary>
    [JsonProperty]
    public StoreLocation? AuthCertStoreLocation { get; set; }

    /// <summary>
    /// Gets or sets a set of possible store locations
    /// </summary>
    [JsonProperty]
    public AuthCertLocation[]? AuthCertLocations { get; set; }

    /// <summary>
    /// Gets or sets the subject name of the auth cert.
    /// </summary>
    [JsonProperty]
    public string? AuthCertSubjectName { get; set; }

    /// <summary>
    /// Gets or sets the ClientID to use for Azure authentication.
    /// </summary>
    [JsonProperty]
    public string? ClientID { get; set; }

    /// <summary>
    /// Gets or sets Azure tenant id where the certificates are stored.
    /// </summary>
    [JsonProperty]
    public string? TenantID { get; set; }

    /// <summary>
    /// Gets or sets Azure tenant where the certificates are stored.
    /// </summary>
    [JsonProperty]
    public string? TenantName { get; set; }

    /// <summary>
    /// Gets or sets the authentication type.
    /// </summary>
    [JsonProperty]
    public AuthenticationType Type { get; set; }

    /// <summary>
    /// Gets or sets the auth sources.
    /// </summary>
    [JsonProperty]
    public string[]? AuthSources { get; set; }
}
