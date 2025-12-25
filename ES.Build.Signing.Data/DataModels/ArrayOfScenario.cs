// <copyright file="ArrayOfScenario.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Data.DataModels;

/// <summary>
/// Class used to serialize scenario collection
/// </summary>
[SerializableAttribute()]
public sealed class ArrayOfScenario
{
    /// <summary>
    /// Gets or sets the scenario collection that is a collection of inputs that are used to sign.
    /// This is a friendly name for a group of inputs.
    /// </summary>
    [XmlElementAttribute("Scenario")]
    public Scenario[]? Scenarios { get; set; }

    /// <summary>
    /// Deserialize the [ArrayOfScenario]
    /// </summary>
    /// <param name="xml">The xml content</param>
    /// <returns>The [ArrayOfScenario]; otherwise null if the xml could not be parsed</returns>
    public static ArrayOfScenario? Deserialize(string xml)
    {
        // Determine if this file is legacy format or not by checking for a namespace
        bool legacyFormat = xml.FirstLineContainsIgnoreCase("xmlns");
        return XmlHelper.Deserialize<ArrayOfScenario>(xml, legacyFormat: legacyFormat);
    }

    /// <summary>
    /// Serialize the object into xml
    /// </summary>
    /// <returns>The xml string</returns>
    public string Serialize()
    {
        return XmlHelper.Serialize<ArrayOfScenario>(this);
    }
}