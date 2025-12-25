// <copyright file="Scenario.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.SignCertInstaller.Library.Types;

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Security.Cryptography.X509Certificates;
using Newtonsoft.Json;

/// <summary>
/// Specifies a set of key vaults to download certificates from.
/// </summary>
[SuppressMessage("Usage", "CA2227:Collection properties should be read only", Justification = "Json document")]
public class Scenario
{
    /// <summary>
    /// Gets or sets the name of the scenario.
    /// Retained only for backward compatibility. Use "Name" instead.
    /// </summary>
    [JsonProperty]
    public string? SetName
    {
        get => Name;
        set => Name = value;
    }

    /// <summary>
    /// Gets or sets the authentication to key vault
    /// </summary>
    [JsonProperty]
    public AuthenticationSettings? AuthenticationSettings { get; set; }

    /// <summary>
    /// The name of the scenario
    /// </summary>
    [JsonProperty]
    public string? Name { get; set; }

    /// <summary>
    /// The URLs of the keyvaults where these certificates will come from
    /// </summary>
    [JsonProperty]
    public List<Uri>? KeyVaultURLs { get; set; }

    /// <summary>
    /// The criteria to match locally found certificates with certificates in key vault.
    /// Use "SubjectName" for certificate sets that auto-rotate when no two certificates share a subject name.
    /// For cert sets that may share subject names, use the default value of "Thumbprint".
    /// </summary>
    [JsonProperty]
    public CertMatchCriteria MatchCriteria { get; set; } = CertMatchCriteria.Thumbprint;

    /// <summary>
    /// Tells SignCertInstaller to exit with a non-zero return code if the certificates in this key vault set
    /// are not successfully installed. 
    /// </summary>
    [JsonProperty]
    public bool BreakOnFailure { get; set; } = true;

    /// <summary>
    /// Tells SignCertInstaller where to check for the last update location.
    /// If retrieved value is older or equal to the local token, then this set will be skipped.
    /// </summary>
    [JsonProperty]
    public Uri? LastUpdateUri { get; set; }

    /// <summary>
    /// Gets or sets the type of certificates of this set, ex. "Test", "Flight", "Prod", etc.
    /// </summary>
    [JsonProperty]
    public CertificateSetType SetCertificateType { get; set; }

    /// <summary>
    /// Gets or sets the store name where the certificates will be installed to
    /// </summary>
    [JsonProperty]
    public string? StoreName { get; set; }

    /// <summary>
    /// Gets or sets the store location where the certificates will be installed to
    /// </summary>
    [JsonProperty]
    public StoreLocation? StoreLocation { get; set; }

    /// <summary>
    /// Gets or sets the option to install the cert chains dynamically discovered on the certs
    /// </summary>
    [JsonProperty]
    public bool InstallDynamicCertChains { get; set; } = false;
}