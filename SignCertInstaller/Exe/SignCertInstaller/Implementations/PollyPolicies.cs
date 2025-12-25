// <copyright file="PollyPolicies.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.SignCertInstaller.Implementations;

using System;
using System.IO;
using System.Net.Http;
using System.Net.Sockets;
using System.Security;
using ES.Build.Signing.SignCertInstaller.Interfaces;
using Microsoft.Identity.Client;
using Polly;
using Polly.Extensions.Http;
using Polly.Registry;

/// <summary>
/// Provides polly policies.
/// </summary>
internal sealed class PollyPolicies : IPollyPolicies
{
    /// <summary>
    /// Singleton self-building instance.
    /// </summary>
    public static PollyPolicies Instance = new();

    /// <summary>
    /// Creates the default policy names
    /// </summary>
    public static PolicyNames DefaultPolicyNames =
       new()
       {
           HttpClientName = HttpRetryPolicyName,
           MsalRetryPolicyName = BuilderMsalRetryPolicyName,
       };

    private static TimeSpan DefaultBackoff = TimeSpan.FromSeconds(BackoffInSeconds);

    internal const string HttpRetryPolicyName = "http-retry";
    internal const string BuilderMsalRetryPolicyName = "msal-retry";
    internal const string FileWriteRetryPolicyName = "file-retry";

    /// <summary>
    /// The number of times the HTTPClient will retry
    /// </summary>
    private const int MaxRetries = 3;

    /// <summary>
    /// How long the HTTPClient will back off for each retry
    /// </summary>
    private const int BackoffInSeconds = 10;

    private IReadOnlyPolicyRegistry<string> RetryPolicies { get; }

    /// <summary>
    /// Creates this object
    /// </summary>
    /// <param name="retryPolicies">(optional) A retry policy override</param>
    public PollyPolicies(IReadOnlyPolicyRegistry<string>? retryPolicies = null)
    {
        if (retryPolicies is not null)
        {
            RetryPolicies = retryPolicies;
        }
        else
        {
            PolicyRegistry registry = new()
            {
                {
                    HttpRetryPolicyName,
                    HttpPolicyExtensions.HandleTransientHttpError()
                    .Or<SocketException>()
                    .OrInner<SocketException>()
                    .OrResult(r => r.StatusCode == System.Net.HttpStatusCode.TooManyRequests)
                    .WaitAndRetryAsync(MaxRetries, i => DefaultBackoff * Math.Pow(2, i))
                },
                {
                    BuilderMsalRetryPolicyName,
                    Policy.Handle<HttpRequestException>()
                    .Or<MsalUiRequiredException>()
                    .Or<SocketException>()
                    .OrInner<SocketException>()
                    .WaitAndRetryAsync(MaxRetries, i => DefaultBackoff * Math.Pow(2, i))
                },
                {
                    FileWriteRetryPolicyName,
                    Policy.Handle<IOException>()
                    .Or<SecurityException>()
                    .Or<UnauthorizedAccessException>()
                    .WaitAndRetryAsync(MaxRetries, i => DefaultBackoff * Math.Pow(2, i))
                }
            };

            RetryPolicies = registry;
        }
    }

    /// <summary>
    /// Gets the policy
    /// </summary>
    /// <typeparam name="TPolicy">The policy type</typeparam>
    /// <param name="key">The policy name</param>
    /// <exception cref="ArgumentNullException">key is required</exception>
    /// <returns>The found policy in the registry based on the key</returns>
    public TPolicy Get<TPolicy>(string? key) where TPolicy : IsPolicy
    {
        ArgumentNullException.ThrowIfNull(key, nameof(key));

        return RetryPolicies.Get<TPolicy>(key);
    }
}
