// <copyright file="MockResponse.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Certificates.Tests;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Azure.Core;
using Azure;

/// <summary>
/// A mock implementation of the <see cref="Response"/> class.
/// https://github.com/Azure/azure-sdk-for-net/blob/main/sdk/core/Azure.Core.TestFramework/src/MockResponse.cs
/// </summary>
public class MockResponse : Response
{
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "IDE1006:Naming Styles", Justification = "<Pending>")]
    private readonly Dictionary<string, List<string>> _headers = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Creates a new instance of the <see cref="MockResponse"/> class.
    /// </summary>
    /// <param name="status"></param>
    /// <param name="reasonPhrase"></param>
    public MockResponse(int status, string reasonPhrase = null)
    {
        Status = status;
        ReasonPhrase = reasonPhrase;
    }

    /// <inheritdoc />
    public override int Status { get; }

    /// <inheritdoc />
    public override string ReasonPhrase { get; }

    /// <inheritdoc />
    public override Stream ContentStream { get; set; }

    /// <inheritdoc />
    public override string ClientRequestId { get; set; }

    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "IDE1006:Naming Styles", Justification = "<Pending>")]
    private bool? _isError;

    /// <inheritdoc />
    public override bool IsError { get => _isError ?? base.IsError; }

    /// <summary>
    /// Sets the <see cref="IsError"/> property.
    /// </summary>
    /// <param name="value"></param>
    public void SetIsError(bool value) => _isError = value;

    /// <summary>
    /// Gets a value indicating whether the <see cref="MockResponse"/> has been disposed.
    /// </summary>
    public bool IsDisposed { get; private set; }

    /// <summary>
    /// Sets the content of the <see cref="MockResponse"/>.
    /// </summary>
    /// <param name="content"></param>
    public void SetContent(byte[] content)
    {
        ContentStream = new MemoryStream(content, 0, content.Length, false, true);
    }

    /// <summary>
    /// Sets the content of the <see cref="MockResponse"/>.
    /// </summary>
    /// <param name="content"></param>
    /// <returns></returns>
    public MockResponse SetContent(string content)
    {
        SetContent(Encoding.UTF8.GetBytes(content));
        return this;
    }

    /// <summary>
    /// Adds a header to the <see cref="MockResponse"/>.
    /// </summary>
    /// <param name="name"></param>
    /// <param name="value"></param>
    /// <returns></returns>
    public MockResponse AddHeader(string name, string value)
    {
        return AddHeader(new HttpHeader(name, value));
    }

    /// <summary>
    /// Adds a header to the <see cref="MockResponse"/>.
    /// </summary>
    /// <param name="header"></param>
    /// <returns></returns>
    public MockResponse AddHeader(HttpHeader header)
    {
        if (!_headers.TryGetValue(header.Name, out List<string> values))
        {
            _headers[header.Name] = values = new List<string>();
        }

        values.Add(header.Value);
        return this;
    }

    /// <inheritdoc />
#if HAS_INTERNALS_VISIBLE_CORE
        internal
#endif
    protected override bool TryGetHeader(string name, out string value)
    {
        if (_headers.TryGetValue(name, out List<string> values))
        {
            value = JoinHeaderValue(values);
            return true;
        }

        value = null;
        return false;
    }

    /// <inheritdoc />
#if HAS_INTERNALS_VISIBLE_CORE
        internal
#endif
    protected override bool TryGetHeaderValues(string name, out IEnumerable<string>? values)
    {
        var result = _headers.TryGetValue(name, out List<string>? valuesList);
        values = valuesList;
        return result;
    }

    /// <inheritdoc />
#if HAS_INTERNALS_VISIBLE_CORE
        internal
#endif
    protected override bool ContainsHeader(string name)
    {
        return TryGetHeaderValues(name, out _);
    }

    /// <inheritdoc />
#if HAS_INTERNALS_VISIBLE_CORE
        internal
#endif
    protected override IEnumerable<HttpHeader> EnumerateHeaders() => _headers.Select(h => new HttpHeader(h.Key, JoinHeaderValue(h.Value)));

    private static string JoinHeaderValue(IEnumerable<string> values)
    {
        return string.Join(",", values);
    }

    /// <inheritdoc />
    public override void Dispose()
    {
        IsDisposed = true;
    }

    /// <summary>
    /// Fluent API to add an <see cref="HttpHeader"/> to the <see cref="MockResponse"/>.
    /// </summary>
    /// <param name="header">The <see cref="HttpHeader"/> to add.</param>
    /// <returns>The modified <see cref="MockResponse"/>.</returns>
    /// <remarks>
    /// Add a byte stream to the <see cref="MockResponse"/>.
    /// <code><![CDATA[
    /// MockResponse response = new MockResponse(200)
    ///     .WithHeader(HttpHeader.Common.OctetStreamContentType)
    ///     .WithContent(new byte[] { 0x74, 0x65, 0x73, 0x74 });
    /// ]]></code>
    /// </remarks>
    public MockResponse WithHeader(HttpHeader header)
    {
        AddHeader(header);
        return this;
    }

    /// <summary>
    /// Fluent API to add an <see cref="HttpHeader"/> to the <see cref="MockResponse"/>.
    /// </summary>
    /// <param name="name">Name of the header to add.</param>
    /// <param name="value">Value of the header to add.</param>
    /// <returns>The modified <see cref="MockResponse"/>.</returns>
    /// <remarks>
    /// Add a byte stream to the <see cref="MockResponse"/>.
    /// <code><![CDATA[
    /// MockResponse response = new MockResponse(200)
    ///     .WithHeader("Content-Type", "application/x-octet-stream")
    ///     .WithContent(new byte[] { 0x74, 0x65, 0x73, 0x74 });
    /// ]]></code>
    /// </remarks>
    public MockResponse WithHeader(string name, string value)
    {
        AddHeader(name, value);
        return this;
    }

    /// <summary>
    /// Fluent API to add content to the <see cref="MockResponse"/>.
    /// </summary>
    /// <param name="content">The string content to add.</param>
    /// <returns>The modified <see cref="MockResponse"/>.</returns>
    /// <remarks>
    /// Add a byte stream to the <see cref="MockResponse"/>.
    /// <code><![CDATA[
    /// MockResponse response = new MockResponse(200)
    ///     .WithHeader(HttpHeader.Common.OctetStreamContentType)
    ///     .WithContent(new byte[] { 0x74, 0x65, 0x73, 0x74 });
    /// ]]></code>
    /// </remarks>
    public MockResponse WithContent(string content)
    {
        SetContent(content);
        return this;
    }

    /// <summary>
    /// Fluent API to add JSON content and content-type header to the <see cref="MockResponse"/>.
    /// </summary>
    /// <param name="json">The JSON content to add.</param>
    /// <returns>The modified <see cref="MockResponse"/>.</returns>
    /// <remarks>
    /// Add JSON to the <see cref="MockResponse"/>.
    /// <code><![CDATA[
    /// MockResponse response = new MockResponse(200)
    ///     .WithJson(@"{""foo"":""bar"",""baz"":false}");
    /// ]]></code>
    /// </remarks>
    public MockResponse WithJson(string json)
    {
        AddHeader(HttpHeader.Common.JsonContentType);
        SetContent(json);
        return this;
    }
}
