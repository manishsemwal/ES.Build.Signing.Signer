// <copyright file="IDeferredSign.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Library;

/// <summary>
/// Filters files sent to release signing by the deferred signing logic
/// </summary>
public interface IDeferredSign
{
    /// <summary>
    /// Checks if deferred signing is enabled
    /// </summary>
    bool IsEnabled();

    /// <summary>
    /// Filters the files sent to release signing based on the deferred signing configuration
    /// </summary>
    List<SignInfo> FilterSignInfos(List<SignInfo> signInfos);
}