// <copyright file="FileWriteSecretSpecification.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.SignCertInstaller.Library.Types;

using System.IO;
using Newtonsoft.Json;

/// <summary>
/// Specifies where to download the secret to.
/// </summary>
public sealed class FileWriteSecretSpecification : SecretSpecification
{
    /// <summary>
    /// Gets or sets the name of the binary file to save the secret as, including extension but not path.
    /// </summary>
    [JsonProperty(Required = Required.Always)]
    public string? FileName { get; set; }

    /// <summary>
    /// Gets the full path to the created file.
    /// </summary>
    [JsonIgnore]
    public string? FullPath => (RestorePath is not null && FileName is not null) ? Path.Combine(RestorePath, FileName) : null;

    /// <summary>
    /// Gets or sets the IDs of one or more copies of the secret to download. Used to directly access a secret in keyvault that does not have a certificate pointing to it.
    /// Each ID is unique to an instance of the secret in a single key vault.
    /// </summary>
    [JsonProperty]
    public string[]? Ids { get; set; }

    /// <summary>
    /// Gets or sets the value indicating the certificate is in a format ready for installation.
    /// Set to true if you want to download the full cert; otherwise false to just download the secret value
    /// </summary>
    [JsonProperty]
    public bool Installable { get; set; }

    /// <summary>
    /// Gets or sets the password configuration.
    /// </summary>
    [JsonProperty]
    public InstallScenarioPassword? Password { get; set; }

    /// <summary>
    /// The path to the folder to save this secret to. Should default to the location of the JSON file this was loaded from.
    /// </summary>
    [JsonProperty(Required = Required.Always)]
    public string? RestorePath { get; set; }

    /// <summary>
    /// Overrides the Name property to default to the first ID in the Ids array if not set.
    /// </summary>
    [JsonProperty]
    public override string? Name
    {
        get => base.Name ?? this.Ids?.FirstOrDefault();
        set => base.Name = value;
    }
}
