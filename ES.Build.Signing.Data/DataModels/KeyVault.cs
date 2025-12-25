// <copyright file="KeyVault.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Data.DataModels;

/// <summary>
/// Class used for serialization to store the key vault information
/// </summary>
public sealed class KeyVault
{
    /// <summary>
    /// Gets or sets the area path
    /// </summary>
    public string? AreaPath { get; set; }

    /// <summary>
    /// Gets or sets the incident team
    /// </summary>
    public string? IncidentTeam { get; set; }

    /// <summary>
    /// Gets or sets the install scenarios
    /// </summary>
    public InstallScenario[]? InstallScenarios { get; set; }

    /// <summary>
    /// Gets or sets the owner
    /// </summary>
    public string? Owner { get; set; }

    /// <summary>
    /// Gets or sets the version
    /// </summary>
    public string? Version { get; set; }

    /// <summary>
    /// Deserialize the JSON
    /// </summary>
    /// <param name="contents">The string json contents to deserialize</param>
    /// <returns>The [KeyVault] object if parsed; otherwise null</returns>
    public static KeyVault? Deserialize(string contents)
    {
        return JsonSerializer.Deserialize<KeyVault>(contents, Constants.DefaultJsonSerializerOptions);
    }
}