// <copyright file="IClientFactory.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.SignCertInstaller.Interfaces;

using ES.Build.Signing.SignCertInstaller.Types;
using Microsoft.Internal.Windows.Tools.Auth.Interfaces;
using Microsoft.Internal.Windows.Tools.Utilities.Certificates.Interfaces;

/// <summary>
/// An interface for a ClientFactory
/// </summary>
public interface IClientFactory
{
    /// <summary>
    /// Gets ICertificateLoader for loading certificates on to machine.
    /// </summary>
    /// <param name="authenticationSettings">Specifies the key vault authentication mechanism.</param>
    /// <returns>ICertificateLoader for loading certificates on to machine.</returns>
    ICertificateLoader GetCertificateLoader(
        AuthenticationSettings? authenticationSettings,
        IAdminCheck? adminCheck = null,
        ICertificateFactory? certFactory = null,
        ICertificateInstaller? installer = null,
        IClientFactory? clientFactory = null);

    /// <summary>
    /// Gets ICertificateProvider for getting certificate from key vaults.
    /// </summary>
    /// <param name="authenticationSettings">Specifies the key vault authentication mechanism.</param>
    /// <returns>ICertificateProvider for getting certificate from key vaults.</returns>
    ICertificateProvider GetCertificateProvider(
        AuthenticationSettings? authenticationSettings,
        PolicyNames? names = null,
        IClientFactory? clientFactory = null);

    /// <summary>
    /// Gets IKeyVaultClientFactory for getting certificates from the key vault.
    /// </summary>
    /// <param name="authenticationSettings">Specifies the key vault authentication mechanism.</param>
    /// <returns>IKeyVaultClientFactory for getting certificates from the key vault.</returns>
    IKeyVaultClientFactory GetKeyVaultClientFactory(
        AuthenticationSettings? authenticationSettings,
        PolicyNames? names = null,
        IAuthChainFactory? authChainFactory = null,
        IHttpClientBuilder? builder = null,
        IX509Wrapper? x509Wrapper = null,
        IPollyPolicies? policies = null);

    /// <summary>
    /// Gets ISecretDownloader for downloading secrets from the key vault.
    /// </summary>
    /// <param name="authenticationSettings">Specifies the key vault authentication mechanism.</param>
    /// <returns>ISecretDownloader for downloading secrets from the key vault.</returns>
    ISecretDownloader GetSecretDownloader(
        AuthenticationSettings? authenticationSettings,
        AppSettings? appSettings = null,
        IClientFactory? clientFactory = null,
        IFileWriter? writer = null);

    /// <summary>
    /// Gets ITestCertificateLoader for loading test certificates on to the machine.
    /// <param name="authenticationSettings">Specifies the key vault authentication mechanism.</param>
    /// <returns>ITestCertificateLoader for loading test certificates on to the machine.</returns>
    ITestCertificateLoader GetTestCertificateLoader(
        AuthenticationSettings? authenticationSettings,
        AppSettings? appSettings = null,
        IAdminCheck? adminCheck = null,
        ICertificateFactory? certFactory = null,
        ICertificateInstaller? installer = null,
        IClientFactory? clientFactory = null,
        ITestCertificateInfoProvider? testCertificateInfoProvider = null);
}