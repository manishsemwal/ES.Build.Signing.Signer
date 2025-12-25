// <copyright file="ScenarioFilter.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Data.DataModels;

/// <summary>
/// Class used for serialization of the scenario filter
/// </summary>
[Serializable()]
public sealed class ScenarioFilter
{
    /// <summary>
    /// Gets or sets the certificate algorithm type
    /// </summary>
    public string? Algorithm { get; set; }

    /// <summary>
    /// Gets or sets the branches
    /// </summary>
    [XmlElement("Branch")]
    public string[]? Branches { get; set; }

    /// <summary>
    /// Gets or sets the EKU friendly name
    /// </summary>
    public string? EkuType { get; set; }

    /// <summary>
    /// Gets or sets the file hash strategy
    /// </summary>
    public string? Hash { get; set; }

    /// <summary>
    /// Gets or sets the scenario collection that is a collection of inputs that are used to sign.
    /// This is a friendly name for a group of inputs.
    /// </summary>
    [XmlElement("Scenario")]
    public Scenario[]? Scenarios { get; set; }
}