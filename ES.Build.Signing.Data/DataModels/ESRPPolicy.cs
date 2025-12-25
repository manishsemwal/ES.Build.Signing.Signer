// <copyright file="ESRPPolicy.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Data.DataModels;

/// <summary>
/// Class used for serialization of the ESRPPolicy files
/// </summary>
public sealed class ESRPPolicy
{
    /// <summary>
    /// Gets or sets the ESRP policy audience
    /// </summary>
    public string? Audience { get; set; }

    /// <summary>
    /// Gets or sets the content origin
    /// </summary>
    public string? ContentOrigin { get; set; }

    /// <summary>
    /// Gets or sets the content type
    /// </summary>
    public string? ContentType { get; set; }

    /// <summary>
    /// Gets or sets the intent
    /// </summary>
    public string? Intent { get; set; }

    /// <summary>
    /// Gets or sets the product state
    /// </summary>
    public string? ProductState { get; set; }

    /// <summary>
    /// Gets or sets the version
    /// </summary>
    public string? Version { get; set; }

    /// <summary>
    /// Deserialize the JSON
    /// </summary>
    /// <param name="contents">The string json contents to deserialize</param>
    /// <returns>The [ESRPPolicy] object if parsed; otherwise null</returns>
    public static ESRPPolicy? Deserialize(string contents)
    {
        return JsonSerializer.Deserialize<ESRPPolicy>(contents, Constants.DefaultJsonSerializerOptions);
    }
}