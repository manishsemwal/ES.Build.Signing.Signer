// <copyright file="IHttpClientBuilder.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.SignCertInstaller.Interfaces;

/// <summary>
/// A Builder used to create an http client (alternative non-dependency injection version of HttpClientFactory)
/// </summary>
public interface IHttpClientBuilder
{
    /// <summary>
    /// Creates the http client
    /// </summary>
    /// <returns>An http client</returns>
    IHttpClient Create();

    /// <summary>
    /// Creates the http client with a polly retry policy
    /// </summary>
    /// <param name="policyName">The polly policy name</param>
    /// <returns>An http client</returns>
    /// <exception cref="ArgumentNullException">Throws if policyName is null</exception>
    IHttpClient CreateWithPolly(string? policyName);
}