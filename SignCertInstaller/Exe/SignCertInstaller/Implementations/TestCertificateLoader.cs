// <copyright file="TestCertificateLoader.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

// Ignore Spelling: admin

namespace ES.Build.Signing.SignCertInstaller.Implementations;

/// <summary>
/// Class for loading Test-Certificates
/// </summary>
internal sealed class TestCertificateLoader : CertificateLoader, ITestCertificateLoader
{
    private ITestCertificateInfoProvider TestCertificateInfoProvider { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="TestCertificateLoader"/> class.
    /// </summary>
    public TestCertificateLoader(
        AuthenticationSettings? authenticationSettings,
        AppSettings? appSettings = null,
        IAdminCheck? adminCheck = null,
        ICertificateFactory? certFactory = null,
        ICertificateInstaller? installer = null,
        IClientFactory? clientFactory = null,
        ISCILogger? logger = null,
        ITelemetryContext? telemetryContext = null,
        ITestCertificateInfoProvider? testCertificateInfoProvider = null)
        : base(authenticationSettings, appSettings, adminCheck, certFactory, installer, clientFactory, logger, telemetryContext)
    {
        TestCertificateInfoProvider = testCertificateInfoProvider ?? 
            new TestCertificateInfoProvider(
                appSettings,
                certFactory,
                logger,
                telemetryContext);
    }

    internal override void PostInstallAction(CertData[] certInfos, CertificateType certificateType)
    {
        if (certificateType == CertificateType.Leaf)
        {
            TestCertificateInfoProvider.UpdateCertificateInfos(certInfos);
        }
    }
}
