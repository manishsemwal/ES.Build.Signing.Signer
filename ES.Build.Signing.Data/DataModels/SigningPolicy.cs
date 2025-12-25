// <copyright file="SigningPolicy.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Data.DataModels;

/// <summary>
/// Classed used for serialization for the signing policy
/// </summary>
[Serializable()]
public sealed class SigningPolicy
{
    /// <summary>
    /// Gets or sets the signing scenario collection
    /// </summary>
    [XmlElement("SigningScenario")]
    public SigningPolicyScenario[]? SigningScenarioCollection { get; set; }

    /// <summary>
    /// Deserialize the [SigningPolicy]
    /// </summary>
    /// <param name="filePath">The file path</param>
    /// <returns>The [SigningPolicy]; otherwise null if the xml could not be parsed</returns>
    public static SigningPolicy? Deserialize(string filePath)
    {
        // Determine if this file is legacy format or not by checking for a namespace
        string xml = ResourceHelper.Exists(filePath) ? ResourceHelper.ReadAllText(filePath) : RetryFileHelper.ReadAllText(filePath);
        SigningPolicy signingPolicy = XmlHelper.Deserialize<SigningPolicy>(xml, legacyFormat: false);
        return signingPolicy;
    }
}