// <copyright file="CatalogAttributeInfo.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.CatalogHelper.DataModels;

/// <summary>
/// Type to store member attribute info from a catalog file.
/// </summary>
/// <param name="referenceTag">Reference tag of the attribute.</param>
/// <param name="value">Attribute value.</param>
public class CatalogAttributeInfo(string referenceTag, string value)
{
    /// <summary>
    /// Reference tag of the attribute.
    /// </summary>
    public string ReferenceTag { get; } = referenceTag;

    /// <summary>
    /// Attribute value.
    /// </summary>
    public string Value { get; } = value;

    /// <summary>
    /// Gets additional data associated with the object that is not explicitly defined by its properties.
    /// </summary>
    public Dictionary<string, object?> AdditionalData { get; } = [];
}