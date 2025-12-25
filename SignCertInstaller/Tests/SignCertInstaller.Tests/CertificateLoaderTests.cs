// <copyright file="CertificateLoaderTests.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>


namespace ES.Build.Signing.SignCertInstaller.Tests;

using System;
using System.Collections.Generic;
using System.Security.Cryptography.X509Certificates;
using System.Threading.Tasks;
using Autofac.Extras.Moq;
using Azure.Security.KeyVault.Secrets;
using ES.Build.Signing.SignCertInstaller.Implementations;
using ES.Build.Signing.SignCertInstaller.Interfaces;
using ES.Build.Signing.SignCertInstaller.Library.Types;
using global::Azure;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using TDK;
using TDK.Implemented;
using TDK.Tests.Fake;

[TestClass]
public sealed class CertificateLoaderTests
{
    [TestMethod]
    public void StaticProperties_AreCorrect()
    {
        Assert.AreEqual(nameof(StoreName.Root), CertificateLoader.RootStorePair.StoreName);
        Assert.AreEqual(StoreLocation.LocalMachine, CertificateLoader.RootStorePair.StoreLocation);
        Assert.AreEqual("CA", CertificateLoader.IntermediateStorePair.StoreName);
        Assert.AreEqual(StoreLocation.CurrentUser, CertificateLoader.IntermediateStorePair.StoreLocation);

        Assert.AreEqual("CertificateType", CertificateLoader.CertTypeTagKey);
    }

    [TestMethod]
    public async Task LoadCertificatesAsync_ProviderFails()
    {
        using AutoMock mock = AutoMock.GetLoose();

        // TDK
        FakeTelemetryLogger logger = AddITelemetryContext(mock);

        mock.Mock<ICertificateProvider>()
            .Setup(x => x.DownloadCertificatesByVaultSetAsync(It.IsAny<Uri[]>(), It.IsAny<Uri?>()))
            // ERROR CASE
            .Throws(new Exception("No Certs"));

        mock.Mock<IClientFactory>()
            .Setup(x => x.GetCertificateProvider(
                It.IsAny<AuthenticationSettings>(),
                It.IsAny<PolicyNames>(),
                It.IsAny<IClientFactory>()))
            .Returns(() => mock.Create<ICertificateProvider>());

        mock.Mock<ICertificateInstaller>()
            .Setup(x => x.InstallCertificateSecrets(
                It.IsAny<CertData[]>(),
                It.IsAny<string>(),
                It.IsAny<StoreLocation>(),
                It.IsAny<CertMatchCriteria>()))
            .Returns(new ReturnResult(ReturnCode.Success));

        CertificateLoader loader = mock.Create<CertificateLoader>();
        AzureKeyVaultToCertStore scenario = new()
        {
            Name = "TestScenario",
            KeyVaultURLs = [],
            MatchCriteria = CertMatchCriteria.Thumbprint
        };

        ReturnResult result = await loader.LoadCertificatesAsync(scenario, null)
            .ConfigureAwait(false);

        Assert.AreEqual(ReturnCode.Failure, result.ReturnCode);

        Assert.AreEqual(5, logger.Events.Count);
        Assert.AreEqual("Failed to acquire certificates from vault", logger.Events[2].Operation.Message);
        Assert.AreEqual("No Certs", (logger.Events[2].Operation as ExceptionOperation)?.Exception.Message);
    }

    [TestMethod]
    public async Task LoadCertificatesAsync_NeedsAdmin()
    {
        using AutoMock mock = AutoMock.GetLoose();

        using X509Certificate2 leafCert = HelperFunctions.GenerateTestCert();
        using X509Certificate2 intermediateCertFull = HelperFunctions.GenerateTestCert();
        using X509Certificate2 rootCertFull = HelperFunctions.GenerateTestCert();
        using X509Certificate2 intermediateCert = X509CertificateLoader.LoadCertificate(intermediateCertFull.Export(X509ContentType.Cert));
        using X509Certificate2 rootCert = X509CertificateLoader.LoadCertificate(rootCertFull.Export(X509ContentType.Cert));

        // TDK
        FakeTelemetryLogger logger = AddITelemetryContext(mock);

        KeyVaultSecret root = new("Root", "Root");
        root.Properties.Tags[CertificateLoader.CertTypeTagKey] = nameof(CertificateType.Root);

        KeyVaultSecret intermediate = new("Intermediate", "Intermediate");
        intermediate.Properties.Tags[CertificateLoader.CertTypeTagKey] = nameof(CertificateType.Intermediate);

        KeyVaultSecret leaf = new("Leaf", "Leaf");
        leaf.Properties.Tags[CertificateLoader.CertTypeTagKey] = nameof(CertificateType.Leaf);

        mock.Mock<ICertificateProvider>()
            .Setup(x => x.DownloadCertificatesByVaultSetAsync(It.IsAny<Uri[]>(), It.IsAny<Uri?>()))
            .Returns(Task.FromResult<KeyVaultSecretsResponse>(new()
            {
                KeyVault = new Uri("https://not_a_real_url.com"),
                Secrets = [root, intermediate, leaf],
            }));

        mock.Mock<IClientFactory>()
            .Setup(x => x.GetCertificateProvider(
                It.IsAny<AuthenticationSettings>(),
                It.IsAny<PolicyNames>(),
                It.IsAny<IClientFactory>()))
            .Returns(() => mock.Create<ICertificateProvider>());

        mock.Mock<ICertificateInstaller>()
            .Setup(x => x.ConvertFromSecret(It.IsAny<KeyVaultSecret>()))
            .Returns((KeyVaultSecret secret) =>
            {
                X509Certificate2 certificate = secret.Name switch
                {
                    "Root" => rootCert,
                    "Intermediate" => intermediateCert,
                    "Leaf" => leafCert,
                    _ => throw new Exception("Unknown secret"),
                };

                CertData certInfo = new(certificate, secret);

                return certInfo;
            });

        mock.Mock<ICertificateInstaller>()
            .Setup(x => x.InstallCertificateSecrets(
                It.IsAny<CertData[]>(),
                It.IsAny<string>(),
                It.IsAny<StoreLocation>(),
                It.IsAny<CertMatchCriteria>()))
            .Returns((CertData[] secrets, string storeName, StoreLocation storeLocation, CertMatchCriteria matchCriteria) =>
            {
                if (storeName == CertificateLoader.RootStorePair.StoreName && storeLocation == CertificateLoader.RootStorePair.StoreLocation)
                {
                    // SET TEST RETURN
                    return new ReturnResult(ReturnCode.RootCertificateNeedElevation);
                }

                // WE SHOULDN'T GET HERE
                throw new Exception("Don't try intermediates or leaves");
            });

        CertificateLoader loader = mock.Create<CertificateLoader>();
        AzureKeyVaultToCertStore scenario = new()
        {
            Name = "TestScenario",
            KeyVaultURLs = [],
            MatchCriteria = CertMatchCriteria.Thumbprint
        };

        ReturnResult result = await loader.LoadCertificatesAsync(scenario, null)
            .ConfigureAwait(false);

        Assert.AreEqual(ReturnCode.RootCertificateNeedElevation, result.ReturnCode);
    }

    [TestMethod]
    public async Task LoadCertificatesAsync_Success()
    {
        using AutoMock mock = AutoMock.GetLoose();

        using X509Certificate2 leafCert = HelperFunctions.GenerateTestCert();
        using X509Certificate2 intermediateCertFull = HelperFunctions.GenerateTestCert();
        using X509Certificate2 rootCertFull = HelperFunctions.GenerateTestCert();
        using X509Certificate2 intermediateCert = X509CertificateLoader.LoadCertificate(intermediateCertFull.Export(X509ContentType.Cert));
        using X509Certificate2 rootCert = X509CertificateLoader.LoadCertificate(rootCertFull.Export(X509ContentType.Cert));

        // TDK
        FakeTelemetryLogger logger = AddITelemetryContext(mock);

        KeyVaultSecret root = new("Root", "Root");
        root.Properties.Tags[CertificateLoader.CertTypeTagKey] = nameof(CertificateType.Root);

        KeyVaultSecret intermediate = new("Intermediate", "Intermediate");
        intermediate.Properties.Tags[CertificateLoader.CertTypeTagKey] = nameof(CertificateType.Intermediate);

        KeyVaultSecret leaf = new("Leaf", "Leaf");
        leaf.Properties.Tags[CertificateLoader.CertTypeTagKey] = nameof(CertificateType.Leaf);

        mock.Mock<ICertificateProvider>()
            .Setup(x => x.DownloadCertificatesByVaultSetAsync(It.IsAny<Uri[]>(), It.IsAny<Uri?>()))
            .Returns(() =>
            {
                KeyVaultSecretsResponse secrets = new()
                {
                    KeyVault = new Uri("https://not_a_real_url.com"),
                    Secrets = [root, intermediate, leaf]
                };

                return Task.FromResult(secrets);
            });

        mock.Mock<IClientFactory>()
            .Setup(x => x.GetCertificateProvider(
                It.IsAny<AuthenticationSettings>(),
                It.IsAny<PolicyNames>(),
                It.IsAny<IClientFactory>()))
            .Returns(() => mock.Create<ICertificateProvider>());

        mock.Mock<ICertificateInstaller>()
            .Setup(x => x.ConvertFromSecret(It.IsAny<KeyVaultSecret>()))
            .Returns((KeyVaultSecret secret) =>
            {
                X509Certificate2 certificate = secret.Name switch
                {
                    "Root" => rootCert,
                    "Intermediate" => intermediateCert,
                    "Leaf" => leafCert,
                    _ => throw new Exception("Unknown secret"),
                };

                CertData certInfo = new(certificate, secret);

                return certInfo;
            });

        int installCertificateSecretsCount = 0;
        mock.Mock<ICertificateInstaller>()
            .Setup(x => x.InstallCertificateSecrets(It.IsAny<CertData[]>(), It.IsAny<string>(), It.IsAny<StoreLocation>(), It.IsAny<CertMatchCriteria>()))
            .Returns((CertData[] secrets, string storeName, StoreLocation storeLocation, CertMatchCriteria matchCriteria) =>
            {
                installCertificateSecretsCount++;
                ReturnResult result = new(ReturnCode.Success);
                foreach (CertData secret in secrets)
                {
                    result.CertificatesInstalled[secret.Name] = HelperFunctions.GenerateTestCert();
                }

                return result;
            });

        CertificateLoader loader = mock.Create<CertificateLoader>();
        AzureKeyVaultToCertStore scenario = new()
        {
            Name = "TestScenario",
            StoreName = "My",
            StoreLocation = StoreLocation.CurrentUser,
            KeyVaultURLs = [],
            MatchCriteria = CertMatchCriteria.Thumbprint
        };

        ReturnResult result = await loader.LoadCertificatesAsync(scenario, null)
            .ConfigureAwait(false);

        Assert.AreEqual(ReturnCode.Success, result.ReturnCode);
        Assert.AreEqual(3, result.CertificatesInstalled.Count);
    }

    [TestMethod]
    public async Task LoadCertificatesAsync_DynamicChainSuccess()
    {
        using AutoMock mock = AutoMock.GetLoose();

        using X509Certificate2 leafCert = HelperFunctions.GenerateTestCert(cn: "Leaf");
        using X509Certificate2 intermediateCertFull = HelperFunctions.GenerateTestCert(cn: "Intermediate");
        using X509Certificate2 rootCertFull = HelperFunctions.GenerateTestCert(cn: "Root");
        using X509Certificate2 intermediateCert = X509CertificateLoader.LoadCertificate(intermediateCertFull.Export(X509ContentType.Cert));
        using X509Certificate2 rootCert = X509CertificateLoader.LoadCertificate(rootCertFull.Export(X509ContentType.Cert));

        // TDK
        FakeTelemetryLogger logger = AddITelemetryContext(mock);

        KeyVaultSecret leaf = new("Leaf", "Leaf");
        leaf.Properties.Tags[CertificateLoader.CertTypeTagKey] = nameof(CertificateType.Leaf);

        mock.Mock<ICertificateProvider>()
            .Setup(x => x.DownloadCertificatesByVaultSetAsync(It.IsAny<Uri[]>(), It.IsAny<Uri?>()))
            .Returns(() =>
            {
                KeyVaultSecretsResponse secrets = new()
                {
                    KeyVault = new Uri("https://not_a_real_url.com"),
                    Secrets = [leaf]
                };

                return Task.FromResult(secrets);
            });

        mock.Mock<IClientFactory>()
            .Setup(x => x.GetCertificateProvider(
                It.IsAny<AuthenticationSettings>(),
                It.IsAny<PolicyNames>(),
                It.IsAny<IClientFactory>()))
            .Returns(() => mock.Create<ICertificateProvider>());

        mock.Mock<ICertificateInstaller>()
            .Setup(x => x.ConvertFromSecret(It.IsAny<KeyVaultSecret>()))
            .Returns((KeyVaultSecret secret) =>
            {
                X509Certificate2 certificate = secret.Name switch
                {
                    "Root" => rootCert,
                    "Intermediate" => intermediateCert,
                    "Leaf" => leafCert,
                    _ => throw new Exception("Unknown secret"),
                };

                CertData certInfo = new(certificate, secret);

                return certInfo;
            });

        int installCertificateSecretsCount = 0;
        mock.Mock<ICertificateInstaller>()
            .Setup(x => x.InstallCertificateSecrets(It.IsAny<CertData[]>(), It.IsAny<string>(), It.IsAny<StoreLocation>(), It.IsAny<CertMatchCriteria>()))
            .Returns((CertData[] certInfos, string storeName, StoreLocation storeLocation, CertMatchCriteria matchCriteria) =>
            {
                installCertificateSecretsCount++;
                ReturnResult result = new(ReturnCode.Success);
                foreach (CertData certInfo in certInfos)
                {
                    X509Certificate2 certificate = certInfo.Name switch
                    {
                        // for discovered certs, the name is the subject name
                        "CN=Root" => rootCert,
                        "CN=Intermediate" => intermediateCert,
                        // for the leaf, we got from keyvault it will be the secret name
                        "Leaf" => leafCert,
                        _ => throw new Exception("Unknown cert"),
                    };

                    result.CertificatesInstalled[certInfo.Name] = certificate;
                }

                return result;
            });

        mock.Mock<ICertificateInstaller>()
            .Setup(x => x.GetRootsAndIntermediates(It.IsAny<CertData[]>()))
            .Returns((CertData[] leafs) =>
            {
                return ([new CertData(rootCert)], [new CertData(intermediateCert)]);
            });

        CertificateLoader loader = mock.Create<CertificateLoader>();
        AzureKeyVaultToCertStore scenario = new()
        {
            Name = "TestScenario",
            StoreName = "My",
            StoreLocation = StoreLocation.CurrentUser,
            KeyVaultURLs = [],
            MatchCriteria = CertMatchCriteria.Thumbprint,
            InstallDynamicCertChains = true
        };

        ReturnResult result = await loader.LoadCertificatesAsync(scenario, null)
            .ConfigureAwait(false);

        Assert.AreEqual(ReturnCode.Success, result.ReturnCode);
        Assert.AreEqual(3, result.CertificatesInstalled.Count);
    }

    [TestMethod]
    public async Task LoadCertificatesToAlternateStoreIfSpecified()
    {
        using AutoMock mock = AutoMock.GetLoose();

        using X509Certificate2 leafCert = HelperFunctions.GenerateTestCert();

        // TDK
        FakeTelemetryLogger logger = AddITelemetryContext(mock);

        KeyVaultSecret leaf = new("Leaf", "Leaf");
        leaf.Properties.Tags[CertificateLoader.CertTypeTagKey] = nameof(CertificateType.Leaf);

        // Get a secret
        mock.Mock<ICertificateProvider>()
            .Setup(x => x.DownloadCertificatesByVaultSetAsync(It.IsAny<Uri[]>(), It.IsAny<Uri?>()))
            .Returns(Task.FromResult<KeyVaultSecretsResponse>(new()
            {
                KeyVault = new Uri("https://not_a_real_url.com"),
                Secrets = [leaf]
            }));

        mock.Mock<IClientFactory>()
            .Setup(x => x.GetCertificateProvider(
                It.IsAny<AuthenticationSettings>(),
                It.IsAny<PolicyNames>(),
                It.IsAny<IClientFactory>()))
            .Returns(() => mock.Create<ICertificateProvider>());

        // Throw assert if it tries to install to CurrentUser
        mock.Mock<ICertificateInstaller>()
            .Setup(x => x.InstallCertificateSecrets(It.IsAny<CertData[]>(), "My", StoreLocation.CurrentUser, It.IsAny<CertMatchCriteria>()))
            .Throws(new AssertFailedException("SignCertInstaller tried to install to CurrentUser when LocalMachine was specified."));

        // Handle the Root and Intermediate cases
        mock.Mock<ICertificateInstaller>()
            .Setup(x => x.InstallCertificateSecrets(It.IsAny<CertData[]>(), It.IsNotIn("My"), It.IsAny<StoreLocation>(), It.IsAny<CertMatchCriteria>()))
            .Returns(new ReturnResult(ReturnCode.Success));

        // Must install to LocalMachine
        mock.Mock<ICertificateInstaller>()
            .Setup(x => x.InstallCertificateSecrets(It.IsAny<CertData[]>(), "My", StoreLocation.LocalMachine, It.IsAny<CertMatchCriteria>()))
            .Returns(new ReturnResult(ReturnCode.Success))
            .Verifiable();

        mock.Mock<ICertificateInstaller>()
            .Setup(x => x.ConvertFromSecret(It.IsAny<KeyVaultSecret>()))
            .Returns((KeyVaultSecret secret) =>
            {
                X509Certificate2 certificate = secret.Name switch
                {
                    "Leaf" => leafCert,
                    _ => throw new Exception("Unknown secret"),
                };

                CertData certInfo = new(certificate, secret);

                return certInfo;
            });

        CertificateLoader loader = mock.Create<CertificateLoader>();
        AzureKeyVaultToCertStore scenario = new()
        {
            StoreName = "My",
            StoreLocation = StoreLocation.LocalMachine,
            KeyVaultURLs = [new Uri("https://not_a_real_url.com")],
        };

        _ = await loader.LoadCertificatesAsync(scenario, null)
            .ConfigureAwait(false);
    }

    [TestMethod]
    public void LoadCertificatesAsyncParsesRequestFailedExceptions()
    {
        Uri? keyvaultUri = new("http://somevault.com", UriKind.Absolute);
        Uri? certUri = new("http://somevault.com/secrets/first", UriKind.Absolute);
        string certName = "First";
        KeyVaultSecret secret = new(certName, "Rmlyc3Q=");
        RequestFailedException rfe = new(404, "Not found");
        AggregateException ae = new(rfe);
        SignCertInstallerException sce = new("Test", ae);
        Dictionary<Uri, (ReturnCode, string)> errors = new()
        {
            { certUri, (ReturnCode.SecretMissingFromKeyVault, "Not found") }
        };

        AutoMock mock = AutoMock.GetLoose();
        mock.Mock<ICertificateProvider>()
            .Setup(x => x.DownloadCertificatesByVaultSetAsync(It.IsAny<Uri[]>(), It.IsAny<Uri?>()))
            .Throws(sce);
        mock.Mock<ICertificateProvider>()
            .Setup(x => x.GetResponseErrors()).Returns(errors);
        mock.Mock<IClientFactory>()
            .Setup(x => x.GetCertificateProvider(
                It.IsAny<AuthenticationSettings>(),
                It.IsAny<PolicyNames>(),
                It.IsAny<IClientFactory>()))
            .Returns(() => mock.Create<ICertificateProvider>());

        AzureKeyVaultToCertStore scenario = new()
        {
            Name = "TestScenario",
            SecretsToInstall = [new() { Name = certName }],
            KeyVaultURLs = [keyvaultUri],
        };

        var loader = mock.Create<CertificateLoader>();
        ReturnCode result = loader.LoadCertificatesAsync(scenario, null).GetAwaiter().GetResult().ReturnCode;

        Assert.AreEqual(ReturnCode.SecretMissingFromKeyVault, result);
    }

    private static FakeTelemetryLogger AddITelemetryContext(AutoMock mock)
    {
#pragma warning disable CA2000 // Dispose objects before losing scope
        ITelemetryContext telemetryContext = TelemetryFactory.CreateSimpleTelemetryContext(Guid.NewGuid(), "Test",
        [
            FakeTelemetryLogger.BuildConstructor(EventTypes.All)
        ]);
#pragma warning restore CA2000 // Dispose objects before losing scope
        FakeTelemetryLogger logger = (telemetryContext as TelemetryLoggerProxy).Loggers.First() as FakeTelemetryLogger;

        mock.Provide(telemetryContext);

        return logger;
    }
}
