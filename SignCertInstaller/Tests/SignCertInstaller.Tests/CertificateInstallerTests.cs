// <copyright file="CertificateInstallerTests.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>


namespace ES.Build.Signing.SignCertInstaller.Tests;

using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Autofac.Extras.Moq;
using Azure.Security.KeyVault.Secrets;
using ES.Build.Signing.SignCertInstaller.Implementations;
using ES.Build.Signing.SignCertInstaller.Interfaces;
using ES.Build.Signing.SignCertInstaller.Library.Types;
using ES.Build.Signing.SignCertInstaller.Types;
using Microsoft.Internal.Windows.Tools.Utilities.Certificates.Implementations;
using Microsoft.Internal.Windows.Tools.Utilities.Certificates.Interfaces;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using TDK;

[TestClass]
public sealed class CertificateInstallerTests
{
    [TestMethod]
    public void InstallCertificates_ReturnNeedElevationIfFailedToInstallRootCertificatesWhenNotAdmin()
    {
        using AutoMock mock = AutoMock.GetLoose();
        Dictionary<string, X509Certificate2> certCollection = new()
        {
            ["TestCert"] = HelperFunctions.GenerateTestCert()
        };

        AppSettings appSettings = new()
        {
            ReinstallCerts = false
        };
        mock.Provide(appSettings);

        mock.Mock<IX509Wrapper>()
            .Setup(x => x.GetStoreCertificates(
                It.IsAny<string>(),
                It.IsAny<StoreLocation>()))
            .Returns([]);

        mock.Mock<IX509Wrapper>()
            .Setup(x => x.InstallCertificatesRange(
                It.IsAny<X509Certificate2Collection>(),
                It.IsAny<bool>(),
                It.IsAny<string>(),
                It.IsAny<StoreLocation>(),
                It.IsAny<int>(),
                It.IsAny<Func<X509Certificate2Collection, X509Certificate2, X509Certificate2Collection>>(),
                It.IsAny<CertAction>(),
                It.IsAny<bool>()
                ))
            .Throws(new CryptographicException("failed, needed elevation"))
            .Verifiable();

        mock.Mock<ICertificateFactory>()
            .Setup(x => x.CreateX509Wrapper(It.IsAny<ITelemetryContext>()))
            .Returns(mock.Create<IX509Wrapper>());

        mock.Mock<IAdminCheck>()
            .Setup(x => x.RunningAsAdmin())
            .Returns(false);

        CertificateInstaller installer = mock.Create<CertificateInstaller>();
        ReturnResult result = installer.InstallCertificateCollection(certCollection, false, StoreName.Root.ToString(), StoreLocation.LocalMachine);
        Assert.AreEqual(ReturnCode.RootCertificateNeedElevation, result.ReturnCode);
    }

    [TestMethod]
    public void ConvertFromSecret_UsesTheDefaultKSPWhenSecretIsNotTagged()
    {
        using AutoMock mock = AutoMock.GetLoose();

        using X509Certificate2 testCert = HelperFunctions.GenerateTestCert();

        mock.Mock<IX509Wrapper>()
            .Setup(x => x.ConvertFromSecret(
                It.IsAny<KeyVaultSecret>()))
            .Returns((KeyVaultSecret secret) => testCert)
            .Verifiable();

        mock.Mock<ICertificateFactory>()
            .Setup(x => x.CreateX509Wrapper(It.IsAny<ITelemetryContext>()))
            .Returns(mock.Create<IX509Wrapper>());

        KeyVaultSecret testSecret = new("Secret", Convert.ToBase64String(testCert.RawData));

        CertificateInstaller installer = mock.Create<CertificateInstaller>();
        CertData result = installer.ConvertFromSecret(testSecret);
    }
}
