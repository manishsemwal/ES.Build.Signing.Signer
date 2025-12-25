// <copyright file="SelfSignedToCertStore.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.SignCertInstaller.Library.Types;

using System.Diagnostics.CodeAnalysis;
using Newtonsoft.Json;

/// <summary>
/// Describes a scenario where self-signed certificates are generated and installed to the certificate store.
/// </summary>
[SuppressMessage("Usage", "CA2227:Collection properties should be read only", Justification = "Json document")]
public sealed class SelfSignedToCertStore : Scenario
{
    /// <summary>
    /// The set of certificates to generate and install
    /// </summary>
    [JsonProperty(Required = Required.Always)]
    public string? CertificatesInfoDir { get; set; }

    public string FriendlyNameSuffix { get; set; } = "SelfSigned";
}