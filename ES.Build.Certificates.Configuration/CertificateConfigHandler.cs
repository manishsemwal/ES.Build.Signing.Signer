// <copyright file="CertificateConfigHandler.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Certificates.Configuration;
using System;
using System.Security.Cryptography.X509Certificates;
using Azure.Core;
using Azure.Identity;
using Azure.Security.KeyVault.Certificates;
using ESRP.Gateway.Client.Abstractions.Interfaces;
using ESRP.Gateway.Client.Azure;
using ESRP.Gateway.Client.Certificates;
using Microsoft.Extensions.Logging;

/// <summary>
/// Implements the logic for getting a certificate provider based on a given config.
/// </summary>
public class CertificateConfigHandler : ICertificateConfigHandler
{
    private readonly CertificateClient? KeyVaultCertificateClient = null;
    private readonly IX509Store? Store = null;

    private static readonly string InsufficientLocalCertInfoMsg =
        $"For local certificates, configuration must include " +
        $"'{nameof(CertificateSourceInfo.StoreName)}', " +
        $"'{nameof(CertificateSourceInfo.StoreLocation)}', and " +
        $"'{nameof(CertificateSourceInfo.SubjectName)}'";

    private static readonly string InsufficientAkvCertInfoMsg =
        $"For Azure Key Vault certificates, configuration must include at least " +
        $"'{nameof(CertificateSourceInfo.KeyVaultCertName)}' and " +
        $"'{nameof(CertificateSourceInfo.KeyVaultUri)}'.";

    private static readonly string InsufficientInfoMsg =
        "Insufficient information provided to fetch certificate.\n" +
        $"{InsufficientLocalCertInfoMsg}\n" +
        $"{InsufficientAkvCertInfoMsg}";

    /// <summary>
    /// Constructor for mocking purposes
    /// </summary>
    /// <param name="keyVaultCertificateClient"></param>
    /// <param name="store"></param>
    public CertificateConfigHandler(
        CertificateClient? keyVaultCertificateClient = null,
        IX509Store? store = null)
    {
        KeyVaultCertificateClient = keyVaultCertificateClient;
        Store = store;
    }

    /// <inheritdoc/>
    /// <exception cref="ArgumentException"></exception>
    /// <exception cref="ArgumentNullException"></exception>
    public IClientCertificateProvider GetCertificateProvider(
        CertificateSourceInfo certSourceInfo,
        TokenCredential? keyVaultCredential = null,
        ILogger? logger = null)
    {
        if (certSourceInfo == null)
        {
            throw new ArgumentNullException(nameof(certSourceInfo));
        }

        logger?.LogInformation($"Attempting to fetch certificate using the following configuration:\n{certSourceInfo}");

        IClientCertificateProvider? provider =
            GetLocalCertificateProvider(certSourceInfo, logger) ??
            GetKeyVaultCertificateProvider(certSourceInfo, keyVaultCredential, logger);

        return provider ??
            throw new ArgumentException(
                $"{InsufficientInfoMsg}\n" +
                $"Supplied configuration:\n" +
                $"{certSourceInfo}");
    }

    /// <summary>
    /// Gets a certificate provider for a certificate stored in the local machine's certificate store.
    /// </summary>
    /// <param name="certSourceInfo"></param>
    /// <param name="logger"></param>
    /// <returns>An <see cref="IClientCertificateProvider"/> capable of providing the requested certificate.</returns>
    /// <exception cref="ArgumentException"></exception>
    public IClientCertificateProvider? GetLocalCertificateProvider(CertificateSourceInfo certSourceInfo, ILogger? logger = null)
    {
        // Try to get the certificate from the store first
        if (certSourceInfo == null ||
            string.IsNullOrWhiteSpace(certSourceInfo?.StoreLocation) ||
            string.IsNullOrWhiteSpace(certSourceInfo?.StoreName) ||
            string.IsNullOrWhiteSpace(certSourceInfo?.SubjectName))
        {
            return null;
        }

        string msg = $"Attempting to fetch {certSourceInfo.SubjectName} from {certSourceInfo.StoreLocation}/{certSourceInfo.StoreName}";
        logger?.LogInformation(msg);

        return Enum.TryParse(certSourceInfo.StoreLocation, true, out StoreLocation loc) ?
            new X509StoreCertificateProvider(
                loc,
                certSourceInfo.StoreName,
                certSourceInfo.SubjectName,
                TimeSpan.FromMinutes(5),
                Store) :
            throw new ArgumentException($"Invalid store location: {certSourceInfo.StoreLocation}");
    }

    /// <summary>
    /// Gets a certificate provider for a certificate stored in Azure Key Vault.
    /// </summary>
    /// <param name="certSourceInfo">Config used to find a certificate</param>
    /// <param name="keyVaultCredential">Token credential for Key Vault authentication</param>
    /// <param name="logger"></param>
    /// <returns></returns>
    private IClientCertificateProvider? GetKeyVaultCertificateProvider(
        CertificateSourceInfo certSourceInfo,
        TokenCredential keyVaultCredential,
        ILogger? logger = null)
    {
        if (certSourceInfo is null ||
            string.IsNullOrWhiteSpace(certSourceInfo?.KeyVaultCertName) ||
            string.IsNullOrWhiteSpace(certSourceInfo?.KeyVaultUri))
        {
            logger?.LogError("The certificate source info is null or partially empty.");
            return null;
        }

        if (keyVaultCredential is null)
        {
            logger?.LogError("No Key Vault credential provided.");
            return null;
        }

        string msg = $"Attempting to fetch {certSourceInfo!.KeyVaultCertName} from {certSourceInfo.KeyVaultUri}";
        logger?.LogInformation(msg);

        return new AzureKeyVaultClientCertificateProvider(
            KeyVaultCertificateClient ??
            new CertificateClient(
                new Uri(certSourceInfo.KeyVaultUri),
                keyVaultCredential),
            certSourceInfo.KeyVaultCertName);
    }
}