// <copyright file="CopsData.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Data.DataModels;

/// <summary>
/// Class used for serialization of the cops data
/// </summary>
public sealed class CopsData
{
    /// <summary>
    /// Gets or sets the key code that ESRP uses as a friendly name for a signing strategy
    /// </summary>
    public string? KeyCode { get; set; }

    /// <summary>
    /// Gets or sets the operation code ESRP uses to map tools to signing requests
    /// </summary>
    public string? OperationCode { get; set; }

    /// <summary>
    /// Gets or sets the parameters to use for signing
    /// </summary>
    public CopsDataParameters? Parameters { get; set; }
}