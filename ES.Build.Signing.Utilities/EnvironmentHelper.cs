// <copyright file="EnvironmentHelper.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Utilities;

/// <summary>
/// Class used to interact with the Environment.
/// </summary>
public static class EnvironmentHelper
{
    /// <summary>
    /// Returns userdomain without poisoning cache of bxl builds.
    /// </summary>
    public static string GetUserDomainName()
    {
        string? cacheFriendlyUserDomain = Environment.GetEnvironmentVariable(EnvironmentConstants.CacheFriendlyUserDomainNameEnvVar);
        return string.IsNullOrWhiteSpace(cacheFriendlyUserDomain) ? Environment.UserDomainName : cacheFriendlyUserDomain;
    }

    /// <summary>
    /// Returns username without poisoning cache of bxl builds.
    /// </summary>
    public static string GetUserName()
    {
        string? cacheFriendlyUserName = Environment.GetEnvironmentVariable(EnvironmentConstants.CacheFriendlyUserNameEnvVar);
        return string.IsNullOrWhiteSpace(cacheFriendlyUserName) ? Environment.UserName : cacheFriendlyUserName;
    }
}