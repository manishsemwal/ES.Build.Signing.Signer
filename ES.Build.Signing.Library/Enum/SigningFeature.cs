// <copyright file="SigningFeature.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Library;

/// <summary>
/// Signing features that can be enabled
/// </summary>
public enum SigningFeature : int
{
    /// <summary>
    /// Default value, no feature flags
    /// </summary>
    None = 0,

    /// <summary>
    /// Disables authenticode test signing
    /// </summary>
    SequentialSigning
}