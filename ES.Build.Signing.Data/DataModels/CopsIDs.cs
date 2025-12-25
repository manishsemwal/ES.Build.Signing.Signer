// <copyright file="CopsIDs.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Data.DataModels;

/// <summary>
/// Class used for serialization of the CopsIDs
/// </summary>
public sealed class CopsIDs
{
    /// <summary>
    /// Gets or sets the flight id
    /// </summary>
    public string? Flight { get; set; }

    /// <summary>
    /// Gets or sets the preproduction id
    /// </summary>
    public string? Preproduction { get; set; }

    /// <summary>
    /// Gets or sets the production id
    /// </summary>
    public string? Production { get; set; }

    /// <summary>
    /// Gets or sets the Test id
    /// </summary>
    public string? Test { get; set; }
}