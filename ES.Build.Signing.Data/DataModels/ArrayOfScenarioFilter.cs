// <copyright file="ArrayOfScenarioFilter.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Data.DataModels;

using ES.Build.Signing.Data;

/// <summary>
/// Class used for serialization of the array of scenario filters
/// </summary>
[Serializable]
public sealed class ArrayOfScenarioFilter
{
    /// <summary>
    /// Gets or sets the filter to limit the available types of signing for branches
    /// </summary>
    [XmlElement("ScenarioFilter")]
    public ScenarioFilter[]? ScenarioFilters { get; set; }

    /// <summary>
    /// Deserialize the [ArrayOfScenarioFilter]
    /// </summary>
    /// <param name="filePath">The file path</param>
    /// <returns>The [ArrayOfScenarioFilter]; otherwise null if the xml could not be parsed</returns>
    public static ArrayOfScenarioFilter? Deserialize(string filePath)
    {
        string xml = ResourceHelper.Exists(filePath) ? ResourceHelper.ReadAllText(filePath) : RetryFileHelper.ReadAllText(filePath);
        return XmlHelper.Deserialize<ArrayOfScenarioFilter>(xml);
    }

    /// <summary>
    /// Serialize the [ArrayOfScenarioFilter]
    /// </summary>
    /// <returns>The xml string</returns>
    public string Serialize()
    {
        return XmlHelper.Serialize(this);
    }
}