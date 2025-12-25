// <copyright file="ISnPathProvider.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Library;
/// <summary>
/// An interface defining a allow list verifier.
/// </summary>
public interface ISnPathProvider
{
    /// <summary>
    /// Gets the path to sn.exe tool based on requested version.
    /// </summary>
    /// <returns>Path to tool</returns>
    string? SnToolPath();

    /// <summary>
    /// Gets the path to 64 bit sn.exe tool based on requested version.
    /// </summary>
    /// <returns>Path to tool</returns>
    string? Sn64ToolPath();
}