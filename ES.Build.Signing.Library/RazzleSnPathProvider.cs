// <copyright file="RazzleSnPathProvider.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

// Ignore Spelling: Razzle urt

namespace ES.Build.Signing.Library;

using System;

/// <summary>
/// A class providing a Razzle realization of an sn.exe path provider.
/// </summary>
public sealed class RazzleSnPathProvider : ISnPathProvider
{
    /// <summary>
    /// Gets the sn.exe path.
    /// </summary>
    /// <returns>
    /// The sn.exe path from Toolpaths.json if found; the sn.exe path from Properties.Settings otherwise.
    /// </returns>
    public string? SnToolPath() => Variables.SnToolPath;

    /// <summary>
    /// Gets the 64-bit sn.exe path.
    /// </summary>
    /// <param name="urtVersion">The URT version.</param>
    /// <returns>
    /// The sn.exe path from Toolpaths.json if found; the sn.exe path from Properties.Settings otherwise.
    /// </returns>
    public string? Sn64ToolPath() => Variables.Sn64ToolPath;
}
