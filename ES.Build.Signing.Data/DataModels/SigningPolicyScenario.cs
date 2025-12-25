// <copyright file="SigningPolicyScenario.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Data.DataModels;

/// <summary>
/// Class used to store the signing policy scenarios
/// </summary>
[Serializable()]
public sealed class SigningPolicyScenario
{
    /// <summary>
    /// Gets or sets the signing algorithm
    /// </summary>
    [XmlAttribute()]
    public string? Alg { get; set; }

    /// <summary>
    /// Gets or sets the architecture
    /// </summary>
    [XmlAttribute()]
    public string? Arch { get; set; }

    /// <summary>
    /// Gets or sets the EKU
    /// </summary>
    [XmlAttribute()]
    public string? Eku { get; set; }

    /// <summary>
    /// Gets or sets the signing hash type
    /// </summary>
    [XmlAttribute()]
    public string? HashType { get; set; }

    /// <summary>
    /// Gets or sets the PRS ID
    /// </summary>
    public SigningPolicyPRSID? PRSID { get; set; }

    /// <summary>
    /// Gets or sets the root
    /// </summary>
    [XmlAttribute()]
    public string? Root { get; set; }
}