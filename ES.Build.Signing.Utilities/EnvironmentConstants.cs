// <copyright file="EnvironmentConstants.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Utilities;

/// <summary>
/// Class to hold constants related to Environment.
/// </summary>
public static class EnvironmentConstants
{
    /// <summary>
    /// BuildXL cache friendly env var for Environment.UserDomainName
    /// </summary>
    public const string CacheFriendlyUserDomainNameEnvVar = "GLOBAL_USE_UNTRACKED_USERDOMAIN";

    /// <summary>
    /// BuildXL cache friendly env var for Environment.UserName
    /// </summary>
    public const string CacheFriendlyUserNameEnvVar = "GLOBAL_USE_UNTRACKED_USERNAME";
}