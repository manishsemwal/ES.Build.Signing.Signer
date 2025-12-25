// <copyright file="TestCertificateLoaderTests.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

using Azure.Security.KeyVault.Secrets;

namespace ES.Build.Signing.SignCertInstaller.Tests;

using System;
using System.Collections.Generic;
using System.Security.Cryptography.X509Certificates;
using System.Threading.Tasks;
using Autofac.Extras.Moq;
using ES.Build.Signing.SignCertInstaller.Implementations;
using ES.Build.Signing.SignCertInstaller.Interfaces;
using ES.Build.Signing.SignCertInstaller.Library.Types;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;

[TestClass]
public sealed class TestCertificateLoaderTests
{
    [TestMethod]
    public async Task LoadCertificatesAsync_Success()
    {
        using AutoMock mock = AutoMock.GetLoose();

        using X509Certificate2 leafCert = HelperFunctions.GenerateTestCert();
        using X509Certificate2 intermediateCertFull = HelperFunctions.GenerateTestCert();
        using X509Certificate2 rootCertFull = HelperFunctions.GenerateTestCert();
        using X509Certificate2 intermediateCert = X509CertificateLoader.LoadCertificate(intermediateCertFull.Export(X509ContentType.Cert));
        using X509Certificate2 rootCert = X509CertificateLoader.LoadCertificate(rootCertFull.Export(X509ContentType.Cert));

        KeyVaultSecret rootSecret = new("Root", "Value1");
        rootSecret.Properties.Tags[CertificateLoader.CertTypeTagKey] = nameof(CertificateType.Root);

        KeyVaultSecret intermediateSecret = new("Intermediate", "Value2");
        intermediateSecret.Properties.Tags[CertificateLoader.CertTypeTagKey] = nameof(CertificateType.Intermediate);

        KeyVaultSecret leafSecret = new("Leaf", "Value3");
        leafSecret.Properties.Tags[CertificateLoader.CertTypeTagKey] = nameof(CertificateType.Leaf);

        mock.Mock<ICertificateProvider>()
            .Setup(x => x.DownloadCertificatesByVaultSetAsync(It.IsAny<Uri[]>(), It.IsAny<Uri?>()))
            .Returns(Task.FromResult<KeyVaultSecretsResponse>(new()
            {
                KeyVault = new Uri("https://not_a_real_url.com"),
                Secrets = [rootSecret, intermediateSecret, leafSecret]
            }));

        mock.Mock<IClientFactory>()
            .Setup(x => x.GetCertificateProvider(
                It.IsAny<AuthenticationSettings>(),
                It.IsAny<PolicyNames>(),
                It.IsAny<IClientFactory>()))
            .Returns(() => mock.Create<ICertificateProvider>());

        mock.Mock<ICertificateInstaller>()
            .Setup(x => x.InstallCertificateSecrets(It.IsAny<CertData[]>(), It.IsAny<string>(), It.IsAny<StoreLocation>(), It.IsAny<CertMatchCriteria>()))
            .Returns(() =>
            {
                ReturnResult result = new(ReturnCode.Success);
                result.CertificatesInstalled["TestCert1"] = X509CertificateLoader.LoadCertificate(leafCert.Export(X509ContentType.Cert));

                return result;
            });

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

        int updateCertificatInfos = 0;
        mock.Mock<ITestCertificateInfoProvider>()
            .Setup(x => x.UpdateCertificateInfos(It.IsAny<CertData[]>()))
            .Callback(() => { updateCertificatInfos++; });

        TestCertificateLoader loader = mock.Create<TestCertificateLoader>();
        AzureKeyVaultToCertStore scenario = new()
        {
            Name = "TestScenario",
            MatchCriteria = CertMatchCriteria.Thumbprint,
            KeyVaultURLs = [],
        };

        ReturnResult result = await loader.LoadCertificatesAsync(scenario, null)
            .ConfigureAwait(false);

        Assert.AreEqual(ReturnCode.Success, result.ReturnCode);
        Assert.AreEqual(1, updateCertificatInfos);
    }

    [TestMethod]
    public async Task LoadCertificatesAsync_OnlyImportsCertsWithCertTypeTag()
    {
        using AutoMock mock = AutoMock.GetLoose();

        int installCallCount = 0;

        using X509Certificate2 leafCert1 = HelperFunctions.GenerateTestCert();
        using X509Certificate2 leafCert2 = HelperFunctions.GenerateTestCert();
        using X509Certificate2 leafCert3 = HelperFunctions.GenerateTestCert();

        KeyVaultSecret idwithtesttag = new("idwithtesttag", "Value1");
        idwithtesttag.Properties.Tags[CertificateLoader.CertTypeTagKey] = nameof(CertificateType.Leaf);

        KeyVaultSecret idwithouttag = new("idwithouttag", "Value2");

        KeyVaultSecret idwithunknowntagvalue = new("idwithunknowntagvalue", "Value3");
        idwithunknowntagvalue.Properties.Tags[CertificateLoader.CertTypeTagKey] = "foo";

        KeyVaultSecretsResponse secretBundle = new()
        {
            KeyVault = new Uri("https://not_a_real_url.com"),
            Secrets = [idwithtesttag, idwithouttag, idwithunknowntagvalue]
        };

        mock.Mock<ILastUpdateProvider>()
            .Setup(x => x.NeedsUpdate(It.IsNotNull<AzureKeyVaultToCertStore>()))
            .Returns(Task.FromResult(TokenState.Stale));

        mock.Mock<ICertificateInstaller>()
            .Setup(x => x.InstallCertificateSecrets(It.IsAny<CertData[]>(), It.IsAny<string>(), It.IsAny<StoreLocation>(), It.IsAny<CertMatchCriteria>()))
            .Callback(delegate (CertData[] certInfos, string storeName, StoreLocation storeLocation, CertMatchCriteria matchCriteria) { installCallCount += certInfos.Length; })
            .Returns(new ReturnResult(ReturnCode.Success));

        mock.Mock<ICertificateInstaller>()
            .Setup(x => x.ConvertFromSecret(It.IsAny<KeyVaultSecret>()))
            .Returns((KeyVaultSecret secret) =>
            {
                X509Certificate2 certificate = secret.Name switch
                {
                    "idwithtesttag" => leafCert1,
                    "idwithouttag" => leafCert2,
                    "idwithunknowntagvalue" => leafCert3,
                    _ => throw new Exception("Unknown secret"),
                };

                CertData certInfo = new(certificate, secret);

                return certInfo;
            });

        mock.Mock<ICertificateProvider>()
            .Setup(x => x.DownloadCertificatesByVaultSetAsync(It.IsAny<Uri[]>(), It.IsAny<Uri?>()))
            .Returns(RestConverters.ToTask(secretBundle));

        mock.Mock<IClientFactory>()
            .Setup(x => x.GetCertificateProvider(
                It.IsAny<AuthenticationSettings>(),
                It.IsAny<PolicyNames>(),
                It.IsAny<IClientFactory>()))
            .Returns(() => mock.Create<ICertificateProvider>());

        mock.Mock<ITestCertificateInfoProvider>()
            .Setup(x => x.UpdateCertificateInfos(It.IsAny<CertData[]>()))
            .Verifiable();

        TestCertificateLoader objectUnderTest = mock.Create<TestCertificateLoader>();
        AzureKeyVaultToCertStore keyVaultSet = new()
        {
            SetCertificateType = CertificateSetType.Test,
            Name = "Foo",
            KeyVaultURLs = [new Uri("https://not_a_real_url.com")],
        };

        await objectUnderTest.LoadCertificatesAsync(keyVaultSet, null)
            .ConfigureAwait(false);

        Assert.AreEqual(1, installCallCount);
    }

    [TestMethod]
    public async Task LoadCertificatesAsync_OnlyImportsCertsWithFilter()
    {
        using AutoMock mock = AutoMock.GetLoose();

        int installCallCount = 0;

        using X509Certificate2 leafCert1 = HelperFunctions.GenerateTestCert();
        using X509Certificate2 leafCert2 = HelperFunctions.GenerateTestCert();

        KeyVaultSecret id1 = new("id1", "Value1");
        id1.Properties.Tags[CertificateLoader.CertTypeTagKey] = nameof(CertificateType.Leaf);

        KeyVaultSecret id2 = new("id2", "Value2");
        id2.Properties.Tags[CertificateLoader.CertTypeTagKey] = nameof(CertificateType.Leaf);

        KeyVaultSecretsResponse secretBundle = new()
        {
            KeyVault = new Uri("https://not_a_real_url.com"),
            Secrets = [id1, id2]
        };

        mock.Mock<ILastUpdateProvider>()
            .Setup(x => x.NeedsUpdate(It.IsNotNull<AzureKeyVaultToCertStore>()))
            .Returns(Task.FromResult(TokenState.Stale));

        mock.Mock<ICertificateInstaller>()
            .Setup(x => x.InstallCertificateSecrets(It.IsAny<CertData[]>(), It.IsAny<string>(), It.IsAny<StoreLocation>(), It.IsAny<CertMatchCriteria>()))
            .Callback(delegate (CertData[] certInfos, string storeName, StoreLocation storeLocation, CertMatchCriteria matchCriteria) { installCallCount += certInfos.Length; })
            .Returns(new ReturnResult(ReturnCode.Success));

        mock.Mock<ICertificateInstaller>()
            .Setup(x => x.ConvertFromSecret(It.IsAny<KeyVaultSecret>()))
            .Returns((KeyVaultSecret secret) =>
            {
                X509Certificate2 certificate = secret.Name switch
                {
                    "id1" => leafCert1,
                    "id2" => leafCert2,
                    _ => throw new Exception("Unknown secret"),
                };

                CertData certInfo = new(certificate, secret);

                return certInfo;
            });

        mock.Mock<ICertificateProvider>()
            .Setup(x => x.DownloadCertificatesByVaultSetAsync(It.IsAny<Uri[]>(), It.IsAny<Uri?>()))
            .Returns(RestConverters.ToTask(secretBundle));

        mock.Mock<IClientFactory>()
            .Setup(x => x.GetCertificateProvider(
                It.IsAny<AuthenticationSettings>(),
                It.IsAny<PolicyNames>(),
                It.IsAny<IClientFactory>()))
            .Returns(() => mock.Create<ICertificateProvider>());

        mock.Mock<ITestCertificateInfoProvider>()
            .Setup(x => x.UpdateCertificateInfos(It.IsAny<CertData[]>()))
            .Verifiable();

        TestCertificateLoader objectUnderTest = mock.Create<TestCertificateLoader>();
        SecretSpecification sec = new()
        {
            Name = "id1"
        };
        AzureKeyVaultToCertStore keyVaultSet = new()
        {
            SetCertificateType = CertificateSetType.Test,
            Name = "Foo",
            SecretsToInstall = [sec],
            KeyVaultURLs = [new Uri("https://not_a_real_url.com")],
        };

        await objectUnderTest.LoadCertificatesAsync(keyVaultSet, null)
            .ConfigureAwait(false);

        Assert.AreEqual(1, installCallCount);
    }

    [TestMethod]
    public async Task LoadCertificatesAsync_WithExclude()
    {
        using AutoMock mock = AutoMock.GetLoose();

        int installCallCount = 0;

        using X509Certificate2 leafCert1 = HelperFunctions.GenerateTestCert();
        using X509Certificate2 leafCert2 = HelperFunctions.GenerateTestCert();

        KeyVaultSecret id1 = new("id1", "Value1");
        id1.Properties.Tags[CertificateLoader.CertTypeTagKey] = nameof(CertificateType.Leaf);

        KeyVaultSecret id2 = new("id2", "Value2");
        id2.Properties.Tags[CertificateLoader.CertTypeTagKey] = nameof(CertificateType.Leaf);

        KeyVaultSecretsResponse secretBundle = new()
        {
            KeyVault = new Uri("https://not_a_real_url.com"),
            Secrets = [id1, id2]
        };

        mock.Mock<ILastUpdateProvider>()
            .Setup(x => x.NeedsUpdate(It.IsNotNull<AzureKeyVaultToCertStore>()))
            .Returns(Task.FromResult(TokenState.Stale));

        mock.Mock<ICertificateInstaller>()
            .Setup(x => x.InstallCertificateSecrets(It.IsAny<CertData[]>(), It.IsAny<string>(), It.IsAny<StoreLocation>(), It.IsAny<CertMatchCriteria>()))
            .Callback(delegate (CertData[] certInfos, string storeName, StoreLocation storeLocation, CertMatchCriteria matchCriteria) { installCallCount += certInfos.Length; })
            .Returns(new ReturnResult(ReturnCode.Success));

        mock.Mock<ICertificateInstaller>()
            .Setup(x => x.ConvertFromSecret(It.IsAny<KeyVaultSecret>()))
            .Returns((KeyVaultSecret secret) =>
            {
                X509Certificate2 certificate = secret.Name switch
                {
                    "id1" => leafCert1,
                    "id2" => leafCert2,
                    _ => throw new Exception("Unknown secret"),
                };

                CertData certInfo = new(certificate, secret);

                return certInfo;
            });

        mock.Mock<ICertificateProvider>()
            .Setup(x => x.DownloadCertificatesByVaultSetAsync(It.IsAny<Uri[]>(), It.IsAny<Uri?>()))
            .Returns(RestConverters.ToTask(secretBundle));

        mock.Mock<IClientFactory>()
            .Setup(x => x.GetCertificateProvider(
                It.IsAny<AuthenticationSettings>(),
                It.IsAny<PolicyNames>(),
                It.IsAny<IClientFactory>()))
            .Returns(() => mock.Create<ICertificateProvider>());

        mock.Mock<ITestCertificateInfoProvider>()
            .Setup(x => x.UpdateCertificateInfos(It.IsAny<CertData[]>()))
            .Verifiable();

        TestCertificateLoader objectUnderTest = mock.Create<TestCertificateLoader>();
        SecretSpecification sec = new()
        {
            Name = "id1"
        };
        AzureKeyVaultToCertStore keyVaultSet = new()
        {
            SetCertificateType = CertificateSetType.Test,
            Name = "Foo",
            SecretsToInstall = [sec],
            SecretsToExclude = [sec],
            KeyVaultURLs = [new Uri("https://not_a_real_url.com")],
        };

        await objectUnderTest.LoadCertificatesAsync(keyVaultSet, null)
            .ConfigureAwait(false);

        Assert.AreEqual(0, installCallCount);
    }

    [TestMethod]
    public async Task LoadCertificatesAsync_FilterPattern()
    {
        using AutoMock mock = AutoMock.GetLoose();

        int installCallCount = 0;

        using X509Certificate2 leafCert1 = HelperFunctions.GenerateTestCert();
        using X509Certificate2 leafCert2 = HelperFunctions.GenerateTestCert();
        using X509Certificate2 leafCert3 = HelperFunctions.GenerateTestCert();

        KeyVaultSecret id1 = new("id1", "Value1");
        id1.Properties.Tags[CertificateLoader.CertTypeTagKey] = nameof(CertificateType.Leaf);

        KeyVaultSecret id2 = new("id2", "Value2");
        id2.Properties.Tags[CertificateLoader.CertTypeTagKey] = nameof(CertificateType.Leaf);

        KeyVaultSecret id3 = new("test1", "Value3");
        id3.Properties.Tags[CertificateLoader.CertTypeTagKey] = nameof(CertificateType.Leaf);

        KeyVaultSecretsResponse secretBundle = new()
        {
            KeyVault = new Uri("https://not_a_real_url.com"),
            Secrets = [id1, id2, id3]
        };

        mock.Mock<ILastUpdateProvider>()
            .Setup(x => x.NeedsUpdate(It.IsNotNull<AzureKeyVaultToCertStore>()))
            .Returns(Task.FromResult(TokenState.Stale));

        mock.Mock<ICertificateInstaller>()
            .Setup(x => x.InstallCertificateSecrets(It.IsAny<CertData[]>(), It.IsAny<string>(), It.IsAny<StoreLocation>(), It.IsAny<CertMatchCriteria>()))
            .Callback(delegate (CertData[] certInfos, string storeName, StoreLocation storeLocation, CertMatchCriteria matchCriteria) { installCallCount += certInfos.Length; })
            .Returns(new ReturnResult(ReturnCode.Success));

        mock.Mock<ICertificateInstaller>()
            .Setup(x => x.ConvertFromSecret(It.IsAny<KeyVaultSecret>()))
            .Returns((KeyVaultSecret secret) =>
            {
                X509Certificate2 certificate = secret.Name switch
                {
                    "id1" => leafCert1,
                    "id2" => leafCert2,
                    "test1" => leafCert3,
                    _ => throw new Exception("Unknown secret"),
                };

                CertData certInfo = new(certificate, secret);

                return certInfo;
            });

        mock.Mock<ICertificateProvider>()
            .Setup(x => x.DownloadCertificatesByVaultSetAsync(It.IsAny<Uri[]>(), It.IsAny<Uri?>()))
            .Returns(RestConverters.ToTask(secretBundle));

        mock.Mock<IClientFactory>()
            .Setup(x => x.GetCertificateProvider(
                It.IsAny<AuthenticationSettings>(),
                It.IsAny<PolicyNames>(),
                It.IsAny<IClientFactory>()))
            .Returns(() => mock.Create<ICertificateProvider>());

        mock.Mock<ITestCertificateInfoProvider>()
            .Setup(x => x.UpdateCertificateInfos(It.IsAny<CertData[]>()))
            .Verifiable();

        TestCertificateLoader objectUnderTest = mock.Create<TestCertificateLoader>();
        SecretSpecification sec = new()
        {
            Name = "id*"
        };
        AzureKeyVaultToCertStore keyVaultSet = new()
        {
            SetCertificateType = CertificateSetType.Test,
            StoreName = "My",
            StoreLocation = StoreLocation.CurrentUser,
            Name = "Foo",
            SecretsToInstall = [sec],
            KeyVaultURLs = [new Uri("https://not_a_real_url.com")],
        };

        await objectUnderTest.LoadCertificatesAsync(keyVaultSet, null)
            .ConfigureAwait(false);

        Assert.AreEqual(2, installCallCount);
    }

    [TestMethod]
    public async Task LoadCertificatesAsync_FilterTags()
    {
        using AutoMock mock = AutoMock.GetLoose();

        int installCallCount = 0;

        using X509Certificate2 leafCert1 = HelperFunctions.GenerateTestCert();
        using X509Certificate2 leafCert2 = HelperFunctions.GenerateTestCert();
        using X509Certificate2 leafCert3 = HelperFunctions.GenerateTestCert();

        KeyVaultSecret id1 = new("id1", "Value1");
        id1.Properties.Tags[CertificateLoader.CertTypeTagKey] = nameof(CertificateType.Leaf);
        id1.Properties.Tags["Key1"] = "Value1";
        id1.Properties.Tags["Key2"] = "Value2";

        KeyVaultSecret id2 = new("id2", "Value2");
        id2.Properties.Tags[CertificateLoader.CertTypeTagKey] = nameof(CertificateType.Leaf);
        id2.Properties.Tags["Key1"] = "Value1";

        KeyVaultSecret id3 = new("test1", "Value3");
        id3.Properties.Tags[CertificateLoader.CertTypeTagKey] = nameof(CertificateType.Leaf);

        KeyVaultSecretsResponse secretBundle = new()
        {
            KeyVault = new Uri("https://not_a_real_url.com"),
            Secrets = [id1, id2, id3]
        };

        mock.Mock<ILastUpdateProvider>()
            .Setup(x => x.NeedsUpdate(It.IsNotNull<AzureKeyVaultToCertStore>()))
            .Returns(Task.FromResult(TokenState.Stale));

        mock.Mock<ICertificateInstaller>()
            .Setup(x => x.InstallCertificateSecrets(It.IsAny<CertData[]>(), It.IsAny<string>(), It.IsAny<StoreLocation>(), It.IsAny<CertMatchCriteria>()))
            .Callback(delegate (CertData[] certInfos, string storeName, StoreLocation storeLocation, CertMatchCriteria matchCriteria) { installCallCount += certInfos.Length; })
            .Returns(new ReturnResult(ReturnCode.Success));

        mock.Mock<ICertificateInstaller>()
            .Setup(x => x.ConvertFromSecret(It.IsAny<KeyVaultSecret>()))
            .Returns((KeyVaultSecret secret) =>
            {
                X509Certificate2 certificate = secret.Name switch
                {
                    "id1" => leafCert1,
                    "id2" => leafCert2,
                    "test1" => leafCert3,
                    _ => throw new Exception("Unknown secret"),
                };

                CertData certInfo = new(certificate, secret);

                return certInfo;
            });

        mock.Mock<ICertificateProvider>()
            .Setup(x => x.DownloadCertificatesByVaultSetAsync(It.IsAny<Uri[]>(), It.IsAny<Uri?>()))
            .Returns(RestConverters.ToTask(secretBundle));

        mock.Mock<IClientFactory>()
            .Setup(x => x.GetCertificateProvider(
                It.IsAny<AuthenticationSettings>(),
                It.IsAny<PolicyNames>(),
                It.IsAny<IClientFactory>()))
            .Returns(() => mock.Create<ICertificateProvider>());

        mock.Mock<ITestCertificateInfoProvider>()
            .Setup(x => x.UpdateCertificateInfos(It.IsAny<CertData[]>()))
            .Verifiable();

        TestCertificateLoader objectUnderTest = mock.Create<TestCertificateLoader>();
        Dictionary<string, string> tags = new() { { "Key1", "Value1" }, { "Key2", "Value2" } };
        AzureKeyVaultToCertStore keyVaultSet = new()
        {
            SetCertificateType = CertificateSetType.Test,
            Name = "Foo",
            Tags = tags,
            KeyVaultURLs = [new Uri("https://not_a_real_url.com")],
        };

        await objectUnderTest.LoadCertificatesAsync(keyVaultSet, null)
            .ConfigureAwait(false);

        Assert.AreEqual(1, installCallCount);
    }

    [TestMethod]
    public async Task LoadCertificatesAsync_FilterTagsWithRegex()
    {
        using AutoMock mock = AutoMock.GetLoose();

        int installCallCount = 0;

        using X509Certificate2 leafCert1 = HelperFunctions.GenerateTestCert();
        using X509Certificate2 leafCert2 = HelperFunctions.GenerateTestCert();
        using X509Certificate2 leafCert3 = HelperFunctions.GenerateTestCert();

        KeyVaultSecret id1 = new("id1", "Value1");
        id1.Properties.Tags[CertificateLoader.CertTypeTagKey] = nameof(CertificateType.Leaf);
        id1.Properties.Tags["Key1"] = "Value1";

        KeyVaultSecret id2 = new("id2", "value2");
        id2.Properties.Tags[CertificateLoader.CertTypeTagKey] = nameof(CertificateType.Leaf);
        id2.Properties.Tags["Key1"] = "Value1";

        KeyVaultSecret id3 = new("test1", "value3");
        id3.Properties.Tags[CertificateLoader.CertTypeTagKey] = nameof(CertificateType.Leaf);

        KeyVaultSecretsResponse secretBundle = new()
        {
            KeyVault = new Uri("https://not_a_real_url.com"),
            Secrets = [id1, id2, id3]
        };

        mock.Mock<ILastUpdateProvider>()
            .Setup(x => x.NeedsUpdate(It.IsNotNull<AzureKeyVaultToCertStore>()))
            .Returns(Task.FromResult(TokenState.Stale));

        mock.Mock<ICertificateInstaller>()
            .Setup(x => x.InstallCertificateSecrets(It.IsAny<CertData[]>(), It.IsAny<string>(), It.IsAny<StoreLocation>(), It.IsAny<CertMatchCriteria>()))
            .Callback(delegate (CertData[] certInfos, string storeName, StoreLocation storeLocation, CertMatchCriteria matchCriteria) { installCallCount += certInfos.Length; })
            .Returns(new ReturnResult(ReturnCode.Success));

        mock.Mock<ICertificateInstaller>()
            .Setup(x => x.ConvertFromSecret(It.IsAny<KeyVaultSecret>()))
            .Returns((KeyVaultSecret secret) =>
            {
                X509Certificate2 certificate = secret.Name switch
                {
                    "id1" => leafCert1,
                    "id2" => leafCert2,
                    "test1" => leafCert3,
                    _ => throw new Exception("Unknown secret"),
                };

                CertData certInfo = new(certificate, secret);

                return certInfo;
            });

        mock.Mock<ICertificateProvider>()
            .Setup(x => x.DownloadCertificatesByVaultSetAsync(It.IsAny<Uri[]>(), It.IsAny<Uri?>()))
            .Returns(RestConverters.ToTask(secretBundle));

        mock.Mock<IClientFactory>()
            .Setup(x => x.GetCertificateProvider(
                It.IsAny<AuthenticationSettings>(),
                It.IsAny<PolicyNames>(),
                It.IsAny<IClientFactory>()))
            .Returns(() => mock.Create<ICertificateProvider>());

        mock.Mock<ITestCertificateInfoProvider>()
            .Setup(x => x.UpdateCertificateInfos(It.IsAny<CertData[]>()))
            .Verifiable();

        TestCertificateLoader objectUnderTest = mock.Create<TestCertificateLoader>();
        Dictionary<string, string> tags = new() { { "Key1", "Val*" } };
        AzureKeyVaultToCertStore keyVaultSet = new()
        {
            SetCertificateType = CertificateSetType.Test,
            Name = "Foo",
            Tags = tags,
            KeyVaultURLs = [new Uri("https://not_a_real_url.com")],
        };

        await objectUnderTest.LoadCertificatesAsync(keyVaultSet, null)
            .ConfigureAwait(false);

        Assert.AreEqual(2, installCallCount);
    }
}
