// <copyright file="ArchitectureType.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Data.DataModels;

/// <summary>
/// An enumerated type representing the algorithm type.
/// </summary>
[Serializable]
public enum ArchitectureType
{
    /// <summary>
    /// Default architecture
    /// </summary>
    any,

    /// <summary>
    /// Amd64 architecture
    /// </summary>
    amd64,

    /// <summary>
    /// x86 architecture
    /// </summary>
    x86,

    /// <summary>
    /// arm architecture
    /// </summary>
    arm,

    /// <summary>
    /// arm64 architecture
    /// </summary>
    arm64,

    /// <summary>
    /// Woa architecture
    /// </summary>
    woa,

    /// <summary>
    /// chpe architecture
    /// </summary>
    chpe
}