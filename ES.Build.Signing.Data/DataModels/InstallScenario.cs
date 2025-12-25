// <copyright file="InstallScenario.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Data.DataModels;

/// <summary>
/// Class used for serialization of the key vault install scenario
/// </summary>
public sealed class InstallScenario
{
    /// <summary>
    /// Gets or sets the authentication settings
    /// </summary>
    public AuthenticationSettings? AuthenticationSettings { get; set; }

    /// <summary>
    /// Gets or sets the key vault URLs
    /// </summary>
    public string[]? KeyVaultURLs { get; set; }

    /// <summary>
    /// Gets or sets the last update URI
    /// </summary>
    public string? LastUpdateUri { get; set; }

    /// <summary>
    /// Gets or sets the install scenario name
    /// </summary>
    public string? Name { get; set; }

    /// <summary>
    /// Gets or sets the match criteria
    /// </summary>
    public string? MatchCriteria { get; set; }

    /// <summary>
    /// Gets or sets the certificate type
    /// </summary>
    public string? SetCertificateType { get; set; }

    /// <summary>
    /// Gets or sets the store name
    /// </summary>
    public string? StoreName { get; set; }

    /// <summary>
    /// Gets or sets the store location
    /// </summary>
    public string? StoreLocation { get; set; }
}