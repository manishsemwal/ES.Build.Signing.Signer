// <copyright file="SigningFilterOptions.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Library;

/// <summary>
/// Class used to store the signing filter options
/// </summary>
public class SigningFilterOptions
{
    /// <summary>
    /// Gets or sets the exclusions
    /// </summary>
    public List<string>? Exclusions { get; set; }

    /// <summary>
    /// Gets or sets the inclusions
    /// </summary>
    public List<string>? Inclusions { get; set; }
}