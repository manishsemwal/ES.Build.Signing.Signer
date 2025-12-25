// <copyright file="ScenarioHandlerTests.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.SignCertInstaller.Tests;

using System;
using System.Collections.Generic;
using System.Security.Cryptography.X509Certificates;
using System.Threading.Tasks;
using Autofac.Extras.Moq;
using ES.Build.Signing.SignCertInstaller.Implementations;
using ES.Build.Signing.SignCertInstaller.Interfaces;
using ES.Build.Signing.SignCertInstaller.Library.Types;
using ES.Build.Signing.SignCertInstaller.Types;
using Microsoft.Internal.Windows.Tools.Utilities.Certificates.Implementations;
using Microsoft.Internal.Windows.Tools.Utilities.Certificates.Interfaces;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;

[TestClass]
public sealed class ScenarioHandlerTests
{
    private readonly AzureKeyVaultToCertStore DefaultInstall = new()
    {
        StoreName = "My",
        StoreLocation = StoreLocation.CurrentUser,
        SetCertificateType = CertificateSetType.Test,
        KeyVaultURLs = [new Uri(@"http://somewhere.com")]
    };

    [TestMethod]
    public async Task LoadCertificatesAsync_ReinstallIsSetIfStale()
    {
        using AutoMock mock = AutoMock.GetLoose();

        mock.Mock<ILastUpdateProvider>()
            .Setup(x => x.NeedsUpdate(It.IsNotNull<AzureKeyVaultToCertStore>()))
            .Returns(Task.FromResult(TokenState.Stale));

        mock.Mock<IRequestConfigLoader>()
            .Setup(x => x.GetRequestConfig())
            .Returns([new RequestConfig() { AzureKeyVaultToCertStore = [DefaultInstall] }]);

        // app settings to verify change
        AppSettings appSettings = new()
        {
            Action = CertAction.Install
        };
        mock.Provide(appSettings);

        mock.Mock<ITestCertificateLoader>()
            .Setup(x => x.LoadCertificatesAsync(It.IsAny<AzureKeyVaultToCertStore>(), It.IsAny<Uri?>()))
            .Returns(Task.FromResult(new ScenarioReturnResult(nameof(AzureKeyVaultToCertStore), ReturnCode.Success)));

        mock.Mock<ICertificateLoader>()
            .Setup(x => x.LoadCertificatesAsync(It.IsAny<AzureKeyVaultToCertStore>(), It.IsAny<Uri?>()))
            .Returns(Task.FromResult(new ScenarioReturnResult(nameof(AzureKeyVaultToCertStore), ReturnCode.Success)));

        mock.Mock<IClientFactory>()
            .Setup(x => x.GetCertificateLoader(
                It.IsAny<AuthenticationSettings>(),
                It.IsAny<IAdminCheck>(),
                It.IsAny<ICertificateFactory>(),
                It.IsAny<ICertificateInstaller>(),
                It.IsAny<IClientFactory>()))
            .Returns(() => mock.Create<ICertificateLoader>());

        mock.Mock<IClientFactory>()
            .Setup(x => x.GetTestCertificateLoader(
                It.IsAny<AuthenticationSettings>(),
                It.IsAny<AppSettings>(),
                It.IsAny<IAdminCheck>(),
                It.IsAny<ICertificateFactory>(),
                It.IsAny<ICertificateInstaller>(),
                It.IsAny<IClientFactory>(),
                It.IsAny<ITestCertificateInfoProvider>()))
            .Returns(() => mock.Create<ITestCertificateLoader>());

        var scenarioHandler = mock.Create<ScenarioHandler>();
        await scenarioHandler.Run().ConfigureAwait(false);

        Assert.AreEqual(CertAction.Reinstall, appSettings.Action);
    }

    [TestMethod]
    [ExpectedException(typeof(AssertFailedException))]
    public async Task Run_ExceptionsAreRethrown()
    {
        using AutoMock mock = AutoMock.GetLoose();

        mock.Mock<ILastUpdateProvider>()
            .Setup(x => x.NeedsUpdate(It.IsNotNull<AzureKeyVaultToCertStore>()))
            .Returns(Task.FromResult(TokenState.Fresh));

        mock.Mock<IRequestConfigLoader>()
            .Setup(x => x.GetRequestConfig())
            .Throws(new AssertFailedException("A mystery exception"));

        var scenarioHandler = mock.Create<ScenarioHandler>();
        await scenarioHandler.Run().ConfigureAwait(false);
    }

    [TestMethod]
    public async Task Run_NeedsUpdateIsFalse_InstallSkipped()
    {
        using AutoMock mock = AutoMock.GetLoose();

        mock.Mock<ILastUpdateProvider>()
            .Setup(x => x.NeedsUpdate(It.IsNotNull<AzureKeyVaultToCertStore>()))
            .Returns(Task.FromResult(TokenState.Fresh));

        mock.Mock<IRequestConfigLoader>()
            .Setup(x => x.GetRequestConfig())
            .Returns([new RequestConfig() { AzureKeyVaultToCertStore = [DefaultInstall] }]);

        mock.Mock<ITestCertificateLoader>()
            .Setup(x => x.LoadCertificatesAsync(It.IsAny<AzureKeyVaultToCertStore>(), It.IsAny<Uri?>()))
            .Throws(new AssertFailedException("LoadCertificatesAsync should not run."));

        mock.Mock<ITestCertificateInfoProvider>()
            .Setup(x => x.UpdateCertificateInfos(It.IsAny<Dictionary<string, string>>()));

        AppSettings appSettings = new()
        {
            Request = ["request.json"]
        };
        mock.Provide(appSettings);

        ScenarioHandler scenarioHandler = mock.Create<ScenarioHandler>();
        await scenarioHandler.Run()
            .ConfigureAwait(false);

        string path = AppDomain.CurrentDomain.BaseDirectory;
        string commandLine = $"     {path}SignCertInstaller.exe /KeyVaultSetsConfiguration=request.json /Action=Reinstall /UpdateTestCertificatesInPlace=True";
        mock.Mock<ISCILogger>()
            .Verify(x => x.Write(commandLine), Times.Once);

        mock.Mock<ITestCertificateInfoProvider>()
            .Verify(x => x.UpdateCertificateInfos(It.IsAny<Dictionary<string, string>>()), Times.Once);
    }

    [TestMethod]
    [ExpectedException(typeof(AssertFailedException))]
    public async Task Run_NeedsUpdateIsFalse_ButReinstallCertsOverrides()
    {
        using AutoMock mock = AutoMock.GetLoose();

        mock.Mock<ILastUpdateProvider>()
            .Setup(x => x.NeedsUpdate(It.IsNotNull<AzureKeyVaultToCertStore>()))
            .Returns(Task.FromResult(TokenState.Fresh));

        mock.Mock<IRequestConfigLoader>()
            .Setup(x => x.GetRequestConfig())
            .Returns([new RequestConfig() { AzureKeyVaultToCertStore = [DefaultInstall] }]);

        AppSettings appSettings = new()
        {
            Action = CertAction.Reinstall
        };
        mock.Provide(appSettings);

        mock.Mock<ITestCertificateLoader>()
            .Setup(x => x.LoadCertificatesAsync(It.IsAny<AzureKeyVaultToCertStore>(), It.IsAny<Uri?>()))
            .Throws(new AssertFailedException("Should be throw"));

        mock.Mock<IClientFactory>()
            .Setup(x => x.GetTestCertificateLoader(
                It.IsAny<AuthenticationSettings>(),
                It.IsAny<AppSettings>(),
                It.IsAny<IAdminCheck>(),
                It.IsAny<ICertificateFactory>(),
                It.IsAny<ICertificateInstaller>(),
                It.IsAny<IClientFactory>(),
                It.IsAny<ITestCertificateInfoProvider>()))
            .Returns(() => mock.Create<ITestCertificateLoader>());

        ScenarioHandler scenarioHandler = mock.Create<ScenarioHandler>();
        await scenarioHandler.Run()
            .ConfigureAwait(false);
    }

    [TestMethod]
    public async Task Run_NeedsUpdateIsTrue_TokenCreated()
    {
        ScenarioReturnResult result = new(nameof(AzureKeyVaultToCertStore), ReturnCode.Success);
        result.MetaData[ReturnResult.KEY_SOURCE] = "http://some-test-not-real.keyvault.com";
        result.CertificatesInstalled.Add("test", null!);

        using AutoMock mock = AutoMock.GetLoose();

        mock.Mock<ILastUpdateProvider>()
            .Setup(x => x.NeedsUpdate(It.IsNotNull<AzureKeyVaultToCertStore>()))
            .Returns(Task.FromResult(TokenState.Stale));

        mock.Mock<ILastUpdateProvider>()
            .Setup(x => x.SetToken(It.IsNotNull<AzureKeyVaultToCertStore>(), It.IsAny<DateTimeOffset>(), It.IsAny<string?>(), It.IsAny<Dictionary<string, X509Certificate2>>()));

        mock.Mock<IRequestConfigLoader>()
            .Setup(x => x.GetRequestConfig())
            .Returns([new RequestConfig() { AzureKeyVaultToCertStore = [DefaultInstall] }]);

        mock.Mock<ITestCertificateLoader>()
            .Setup(x => x.LoadCertificatesAsync(It.IsAny<AzureKeyVaultToCertStore>(), It.IsAny<Uri?>()))
            .Returns(Task.FromResult(result));

        mock.Mock<ICertificateLoader>()
            .Setup(x => x.LoadCertificatesAsync(It.IsAny<AzureKeyVaultToCertStore>(), It.IsAny<Uri?>()))
            .Returns(Task.FromResult(result));

        mock.Mock<IClientFactory>()
            .Setup(x => x.GetCertificateLoader(
                It.IsAny<AuthenticationSettings>(),
                It.IsAny<IAdminCheck>(),
                It.IsAny<ICertificateFactory>(),
                It.IsAny<ICertificateInstaller>(),
                It.IsAny<IClientFactory>()))
            .Returns(() => mock.Create<ICertificateLoader>());

        mock.Mock<IClientFactory>()
            .Setup(x => x.GetTestCertificateLoader(
                It.IsAny<AuthenticationSettings>(),
                It.IsAny<AppSettings>(),
                It.IsAny<IAdminCheck>(),
                It.IsAny<ICertificateFactory>(),
                It.IsAny<ICertificateInstaller>(),
                It.IsAny<IClientFactory>(),
                It.IsAny<ITestCertificateInfoProvider>()))
            .Returns(() => mock.Create<ITestCertificateLoader>());

        ScenarioHandler scenarioHandler = mock.Create<ScenarioHandler>();
        await scenarioHandler.Run()
            .ConfigureAwait(false);

        mock.Mock<ILastUpdateProvider>()
            .Verify(x => x.SetToken(It.IsNotNull<AzureKeyVaultToCertStore>(), It.IsAny<DateTimeOffset>(), It.IsAny<string?>(), It.IsAny<Dictionary<string, X509Certificate2>>()), Times.Once);
    }

    [TestMethod]
    public async Task Run_NeedsUpdateIsFalse_TokenNotCreated()
    {
        using AutoMock mock = AutoMock.GetLoose();

        mock.Mock<ILastUpdateProvider>()
            .Setup(x => x.NeedsUpdate(It.IsNotNull<AzureKeyVaultToCertStore>()))
            .Returns(Task.FromResult(TokenState.Fresh));

        mock.Mock<ILastUpdateProvider>()
            .Setup(x => x.SetToken(It.IsNotNull<AzureKeyVaultToCertStore>(), It.IsAny<DateTimeOffset>(), It.IsAny<string?>(), It.IsAny<Dictionary<string, X509Certificate2>>()));

        mock.Mock<IRequestConfigLoader>()
            .Setup(x => x.GetRequestConfig())
            .Returns([new RequestConfig() { AzureKeyVaultToCertStore = [DefaultInstall] }]);

        AppSettings appSettings = new()
        {
            Request = ["request.json"]
        };
        mock.Provide(appSettings);

        ScenarioHandler scenarioHandler = mock.Create<ScenarioHandler>();
        await scenarioHandler.Run()
            .ConfigureAwait(false);

        mock.Mock<ILastUpdateProvider>()
            .Verify(x => x.SetToken(It.IsNotNull<AzureKeyVaultToCertStore>(), It.IsAny<DateTimeOffset>(), It.IsAny<string?>(), It.IsAny<Dictionary<string, X509Certificate2>>()), Times.Never);
    }
}