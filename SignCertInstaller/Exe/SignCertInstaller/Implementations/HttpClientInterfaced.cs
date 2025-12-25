// <copyright file="HttpClientInterfaced.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.SignCertInstaller.Implementations;

using System.Net.Http;
using ES.Build.Signing.SignCertInstaller.Interfaces;

/// <summary>
/// An inherited object of HttpClient such that it can implement an interface, enabling easier dependency injection
/// </summary>
internal sealed class HttpClientInterfaced : HttpClient, IHttpClient
{
    /// <inheritdoc/>
    public HttpClientInterfaced()
        : base() { }

    /// <inheritdoc/>
    public HttpClientInterfaced(HttpMessageHandler messageHandler)
        : base(messageHandler) { }

    /// <inheritdoc/>
    public HttpClientInterfaced(HttpMessageHandler messageHandler, bool disposeHandler)
        : base(messageHandler, disposeHandler) { }
}
