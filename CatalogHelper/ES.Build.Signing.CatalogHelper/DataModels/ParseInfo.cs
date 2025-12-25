// <copyright file="ParseInfo.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.CatalogHelper.DataModels;

/// <summary>
/// Type to store parse info of a CDF file.
/// </summary>
/// <param name="inputFile"></param>
public class ParseInfo(string inputFile)
{
    /// <summary>
    /// Input file path.
    /// </summary>
    public string InputFile { get; } = inputFile;

    /// <summary>
    /// Gets additional data associated with the object that is not explicitly defined by its properties.
    /// </summary>
    public Dictionary<string, object?> AdditionalData { get; } = [];

    /// <summary>
    /// Catalog version.
    /// (0X100 = 256) for Catalog Version 1
    /// (0X200 = 512) for Catalog Version 2
    /// </summary>
    public uint CatalogVersion { get; set; }

    /// <summary>
    /// Type of message encoding used.
    /// </summary>
    public uint CatalogEncodingType { get; set; }

    /// <summary>
    /// Gets or sets collection of member info from the file.
    /// </summary>
    public List<CatalogMemberInfo> CatalogMembers { get; set; } = [];

    /// <summary>
    /// Gets or sets errors encountered while parsing the file.
    /// </summary>
    public List<string> Errors { get; set; } = [];
}