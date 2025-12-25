// <copyright file="AzureKeyVaultToCertStore.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.SignCertInstaller.Library.Types;

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using Newtonsoft.Json;

/// <summary>
/// A set of key vaults with certificates to install
/// </summary>
[SuppressMessage("Usage", "CA2227:Collection properties should be read only", Justification = "Json document")]
public class AzureKeyVaultToCertStore : Scenario
{
    /// <summary>
    /// Gets or sets the URLs of the key vaults where these certificates will come from
    /// </summary>
    [JsonProperty(Required = Required.Always)]
    public new Uri[]? KeyVaultURLs { get; set; }

    /// <summary>
    /// Gets or sets a set of specifications stating which certificates to install from key vault
    /// </summary>
    [JsonProperty]
    public SecretSpecification[]? SecretsToInstall { get; set; }

    /// <summary>
    /// Gets or sets a set of specifications stating which certificates to exclude from installing
    /// </summary>
    [JsonProperty]
    public SecretSpecification[]? SecretsToExclude { get; set; }

    /// <summary>
    /// Gets or sets tags used to filter certificates that will be installed
    /// </summary>
    [JsonProperty]
    public Dictionary<string, string>? Tags { get; set; }
}
