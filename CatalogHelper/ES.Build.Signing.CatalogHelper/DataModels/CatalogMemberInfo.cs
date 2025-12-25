// <copyright file="CatalogMemberInfo.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.CatalogHelper.DataModels;

/// <summary>
/// Type to store member info from a catalog file.
/// </summary>
/// <param name="referenceTag">Reference tag of the member.</param>
public class CatalogMemberInfo(string referenceTag)
{
    /// <summary>
    /// Reference tag of the member.
    /// </summary>
    public string ReferenceTag { get; } = referenceTag;

    /// <summary>
    /// Gets or sets the file path.
    /// </summary>
    public string? File { get; set; }

    /// <summary>
    /// Gets or sets the list of attributes associated with the member.
    /// </summary>
    public List<CatalogAttributeInfo> Attributes { get; set; } = [];
}