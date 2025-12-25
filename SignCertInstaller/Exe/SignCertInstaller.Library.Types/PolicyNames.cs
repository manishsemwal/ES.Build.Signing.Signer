// <copyright file="PolicyNames.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.SignCertInstaller.Library.Types;

/// <summary>
/// The names of policies used to configure the KeyVaultClient
/// </summary>
public sealed class PolicyNames
{
    /// <summary>
    /// The name of the Msal retry policy
    /// </summary>
    public string? MsalRetryPolicyName { get; set; }

    /// <summary>
    /// The name of the Http client
    /// </summary>
    public string? HttpClientName { get; set; }
}
