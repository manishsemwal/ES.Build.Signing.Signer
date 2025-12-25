// <copyright file="ClientFactory.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.SignCertInstaller.Implementations;

using System.Globalization;
using ES.Build.Signing.SignCertInstaller.Interfaces;
using ES.Build.Signing.SignCertInstaller.Types;
using Microsoft.Internal.Windows.Tools.Auth.Interfaces;
using Microsoft.Internal.Windows.Tools.Utilities.Certificates.Interfaces;
using TDK;

/// <summary>
/// A factory for certificate and secret clients.
/// </summary>
internal sealed class ClientFactory : IClientFactory
{
    private AppSettings AppSettings { get; }

    private ISCILogger Log { get; }
    private ITelemetryContext TelemetryContext { get; }

    public ClientFactory(
        AppSettings? appSettings = null,
        ISCILogger? logger = null,
        ITelemetryContext? telemetryContext = null)
    {
        AppSettings = appSettings ?? AppSettings.Instance;
        Log = logger ?? SCILogger.Instance;
        TelemetryContext = telemetryContext ?? Telemetry.TelemetryContext.Instance;
    }

    /// <inheritdoc/>
    public IKeyVaultClientFactory GetKeyVaultClientFactory(
        AuthenticationSettings? authenticationSettings,
        PolicyNames? names = null,
        IAuthChainFactory? authChainFactory = null,
        IHttpClientBuilder? builder = null,
        IX509Wrapper? x509Wrapper = null,
        IPollyPolicies? policies = null)
    {
        return new KeyVaultClientFactory(
            authenticationSettings,
            names,
            AppSettings,
            authChainFactory,
            builder,
            x509Wrapper,
            Log,
            policies,
            TelemetryContext);
    }

    /// <inheritdoc/>
    public ICertificateLoader GetCertificateLoader(
        AuthenticationSettings? authenticationSettings,
        IAdminCheck? adminCheck = null,
        ICertificateFactory? certFactory = null,
        ICertificateInstaller? installer = null,
        IClientFactory? clientFactory = null)
    {
        return new CertificateLoader(
            authenticationSettings,
            AppSettings,
            adminCheck,
            certFactory,
            installer,
            clientFactory ?? this,
            Log,
            TelemetryContext);
    }

    /// <inheritdoc/>
    public ICertificateProvider GetCertificateProvider(
        AuthenticationSettings? authenticationSettings,
        PolicyNames? names = null,
        IClientFactory? clientFactory = null)
    {
        // get containment flag
        bool useMultiThreaded = true; // default
        if (this.AppSettings.Flags.TryGetValue("CertProviderMultiThreaded", out string certProviderMultiThreadedFlag) &&
            bool.TryParse(certProviderMultiThreadedFlag, out useMultiThreaded) is false)
        {
            // if no flag is present, or fails to parse retake default
            useMultiThreaded = true;
        }

        TelemetryContext.Info("Containment Flag CertProviderMultiThreaded", [
            new KVP("Value", useMultiThreaded.ToString(CultureInfo.InvariantCulture))
        ]);

        if (useMultiThreaded)
        {
            return new CertificateProviderMultiThreaded(
                authenticationSettings,
                names,
                clientFactory: clientFactory ?? this,
                Log,
                TelemetryContext);
        }
        else
        {
            return new CertificateProvider(
                authenticationSettings,
                names,
                clientFactory: clientFactory ?? this,
                Log,
                TelemetryContext);
        }
    }

    /// <inheritdoc/>
    public ISecretDownloader GetSecretDownloader(
        AuthenticationSettings? authenticationSettings,
        AppSettings? appSettings = null,
        IClientFactory? clientFactory = null,
        IFileWriter? writer = null)
    {
        return new SecretDownloader(
            authenticationSettings,
            appSettings,
            clientFactory ?? this,
            writer,
            Log,
            TelemetryContext);
    }

    /// <inheritdoc/>
    public ITestCertificateLoader GetTestCertificateLoader(
        AuthenticationSettings? authenticationSettings,
        AppSettings? appSettings = null,
        IAdminCheck? adminCheck = null,
        ICertificateFactory? certFactory = null,
        ICertificateInstaller? installer = null,
        IClientFactory? clientFactory = null,
        ITestCertificateInfoProvider? testCertificateInfoProvider = null)
    {
        return new TestCertificateLoader(
            authenticationSettings,
            appSettings,
            adminCheck,
            certFactory,
            installer,
            clientFactory ?? this,
            Log,
            TelemetryContext,
            testCertificateInfoProvider);
    }
}
