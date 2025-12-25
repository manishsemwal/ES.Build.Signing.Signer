// <copyright file="FileToCertStore.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.SignCertInstaller.Library.Types;

using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using Newtonsoft.Json;

/// <summary>
/// A set of key vaults with certificates to install
/// </summary>
[SuppressMessage("Usage", "CA2227:Collection properties should be read only", Justification = "Json document")]
public sealed class FileToCertStore : Scenario
{
    /// <summary>
    /// Gets or sets the directory path to write the files to
    /// </summary>
    [JsonProperty]
    public string? DirectoryPath { get; set; }

    /// <summary>
    /// Gets or sets the fallback scenario in case the this one fails.
    /// </summary>
    public AzureKeyVaultToCertStore AzureKeyVaultToCertStoreFallback { get; set; }

    /// <summary>
    /// A set of specifications stating which secrets to obtain from key vault and where to save them to.
    /// </summary>
    [JsonProperty(Required = Required.Always)]
    public List<FileWriteSecretSpecification>? Secrets { get; set; }
}