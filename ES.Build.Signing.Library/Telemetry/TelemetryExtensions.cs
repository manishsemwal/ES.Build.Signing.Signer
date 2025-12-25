// <copyright file="TelemetryExtensions.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Extensions;

/// <summary>
/// Class used for common extension methods
/// </summary>
internal static class TelemetryExtensions
{
    /// <summary>
    /// Adds [kvp] to a collection
    /// </summary>
    /// <param name="kvp">The kvp to add to a collection</param>
    /// <returns>The collection with the kvp</returns>
    public static List<KVP> ToList(this KVP kvp)
    {
        return [kvp];
    }

    /// <summary>
    /// Adds [mvp] to a collection
    /// </summary>
    /// <param name="mvp">The mvp to add to a collection</param>
    /// <returns>The collection with the mvp</returns>
    public static List<MVP> ToList(this MVP mvp)
    {
        return [mvp];
    }
}