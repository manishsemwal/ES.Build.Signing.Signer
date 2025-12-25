// <copyright file="LastUpdateToken.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.SignCertInstaller.Library.Types;

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Security.Cryptography.X509Certificates;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;

/// <summary>
/// A data object to serialize the last update token
/// </summary>
[SuppressMessage("Design", "CA1056:URI-like properties should not be strings", Justification = "This is a json model")]
[SuppressMessage("Usage", "CA2227:Collection properties should be read only", Justification = "This is a json model")]
public sealed class LastUpdateToken
{
    /// <summary>
    /// Gets the expected version string
    /// </summary>
    public static readonly string CurrentVersion = "1.2";

    /// <summary>
    /// Gets the version of the last update token
    /// </summary>
    public string? Version { get; set; }

    /// <summary>
    /// The scenario set name
    /// </summary>
    public string? SetName { get; set; }

    /// <summary>
    /// The scenario set type
    /// </summary>
    [JsonConverter(typeof(StringEnumConverter))]
    public CertificateSetType SetType { get; set; }

    /// <summary>
    /// The url where we got the last update time
    /// </summary>
    public string? LastUpdateUri { get; set; }

    /// <summary>
    /// The key vault that was last used to get the certificates
    /// </summary>
    public string? LastUsedUri { get; set; }

    /// <summary>
    /// The time this was installed
    /// </summary>
    public DateTimeOffset InstallTime { get; set; }

    /// <summary>
    /// A list of named thumbprints that were installed
    /// </summary>
    public Dictionary<string, string>? CertNameThumbprints { get; set; }

    /// <summary>
    /// The store name where the certificates were installed
    /// </summary>
    public string? StoreName { get; set; }

    /// <summary>
    /// The store location where the certificates were installed
    /// </summary>
    [JsonConverter(typeof(StringEnumConverter))]
    public StoreLocation StoreLocation { get; set; }

    /// <summary>
    /// Deserialize the json to a LastUpdateToken object
    /// </summary>
    /// <param name="json">The json content</param>
    /// <returns>The LastUpdateToken if parsed; otherwise null</returns>
    public static LastUpdateToken Deserialize(string json)
    {
        return JsonConvert.DeserializeObject<LastUpdateToken>(json);
    }
}
