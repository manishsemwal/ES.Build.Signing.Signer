// <copyright file="HttpClientBuilder.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.SignCertInstaller.Implementations;

using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using ES.Build.Signing.SignCertInstaller.Interfaces;
using Polly.Retry;

/// <summary>
/// A Builder used to create an http client (alternative non-dependency injection version of HttpClientFactory)
/// </summary>
internal sealed class HttpClientBuilder : IHttpClientBuilder
{
    private IPollyPolicies Policies { get; }

    /// <summary>
    /// Creates the builder
    /// </summary>
    /// <param name="policies">(optional) polly retry policies</param>
    public HttpClientBuilder(IPollyPolicies? policies = null)
    {
        Policies = policies ?? PollyPolicies.Instance;
    }

    /// <inheritdoc/>
    public IHttpClient Create()
    {
        return new HttpClientInterfaced();
    }

    /// <inheritdoc/>
    public IHttpClient CreateWithPolly(string? policyName)
    {
        ArgumentNullException.ThrowIfNull(policyName, nameof(policyName));

        AsyncRetryPolicy<HttpResponseMessage> policy = Policies.Get<AsyncRetryPolicy<HttpResponseMessage>>(policyName);

#pragma warning disable CA2000 // Dispose objects before losing scope
        HttpClientInterfaced client = new(new PollyHttpMessageHandler(policy));
#pragma warning restore CA2000 // Dispose objects before losing scope
        return client;
    }

    /// <summary>
    /// A handler that executes the polly policy on send
    /// </summary>
    private class PollyHttpMessageHandler : DelegatingHandler
    {
        private AsyncRetryPolicy<HttpResponseMessage> Policy { get; }

        /// <summary>
        /// Constructs the object
        /// </summary>
        /// <param name="policy">The polly policy name</param>
        public PollyHttpMessageHandler(AsyncRetryPolicy<HttpResponseMessage> policy)
        {
            Policy = policy;
            InnerHandler = new HttpClientHandler();
        }

        /// <inheritdoc/>
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            return Task.FromResult(Send(request, cancellationToken));
        }

        /// <inheritdoc/>
        protected override HttpResponseMessage Send(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            return Policy
                .ExecuteAsync(() => Task.FromResult(base.Send(request, cancellationToken)))
                .ConfigureAwait(false)
                .GetAwaiter().GetResult();
        }
    }
}
