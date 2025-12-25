// <copyright file="AuthenticationSettings.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Data.DataModels;

/// <summary>
/// Class used for storing the key vault authentication settings
/// </summary>
public class AuthenticationSettings
{
    /// <summary>
    /// Gets or sets a whether the tool should run with user interaction.
    /// </summary>
    public string? AllowInteractive { get; set; }

    /// <summary>
    /// Gets or sets the store name of where the auth cert is located
    /// </summary>
    public string? AuthCertStoreName { get; set; }

    /// <summary>
    /// Gets or sets the store location of where the auth cert is located
    /// </summary>
    public string? AuthCertStoreLocation { get; set; }

    /// <summary>
    /// Gets or sets the subject name of the auth cert
    /// </summary>
    public string? AuthCertSubjectName { get; set; }

    /// <summary>
    /// Gets or sets the ClientID to use for Azure authentication
    /// </summary>
    public string? ClientID { get; set; }

    /// <summary>
    /// Get or sets the tenant name
    /// </summary>
    /// <example>pme</example>
    public string? TenantName { get; set; }

    /// <summary>
    /// Gets or sets the type
    /// </summary>
    /// <example>Certificate</example>
    public string? Type { get; set; }
}