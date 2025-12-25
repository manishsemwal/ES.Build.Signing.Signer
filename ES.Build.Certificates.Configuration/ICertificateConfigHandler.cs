// <copyright file="ICertificateConfigHandler.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Certificates.Configuration;

using Azure.Core;
using ESRP.Gateway.Client.Abstractions.Interfaces;
using Microsoft.Extensions.Logging;

/// <summary>
/// Interface for getting a certificate provider based on a given config.
/// </summary>
public interface ICertificateConfigHandler
{
    /// <summary>
    /// Gets a certificate provider based on values supplied in a <see cref="CertificateSourceInfo"/>.
    /// </summary>
    /// <param name="certSourceInfo">Config used to find a certificate</param>
    /// <param name="keyVaultCredential">Token credential for Key Vault authentication</param>
    /// <param name="logger"></param>
    /// <returns>An <see cref="IClientCertificateProvider"/> for the requested certificate</returns>
    IClientCertificateProvider GetCertificateProvider(
        CertificateSourceInfo certSourceInfo,
        TokenCredential? keyVaultCredential = null,
        ILogger? logger = null);
}