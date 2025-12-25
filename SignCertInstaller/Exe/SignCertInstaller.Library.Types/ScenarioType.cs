// <copyright file="ScenarioType.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.SignCertInstaller.Library.Types;

/// <summary>
/// Specifies whether the secrets to obtain from this key vault set are trusted, untrusted, or both.
/// </summary>
public enum ScenarioType
{
    Trusted,
    Untrusted,
    All
}