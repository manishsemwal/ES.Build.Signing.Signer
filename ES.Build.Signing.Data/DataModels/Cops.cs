// <copyright file="Cops.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Data.DataModels;

/// <summary>
/// Class used to serialize the Cops data
/// </summary>
public sealed class Cops
{
    /// <summary>
    /// Gets or sets the fragment file used to tell ESRP how to sign a file.
    /// </summary>
    public CopsData[]? CopsData { get; set; }

    /// <summary>
    /// Deserialize the JSON
    /// </summary>
    /// <param name="contents">The string json contents to deserialize</param>
    /// <returns>The [CopsData] object if parsed; otherwise null</returns>
    public static CopsData[]? Deserialize(string contents)
    {
        return JsonSerializer.Deserialize<CopsData[]>(contents, Constants.DefaultJsonSerializerOptions);
    }
}