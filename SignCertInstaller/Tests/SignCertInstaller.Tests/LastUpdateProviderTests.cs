// <copyright file="LastUpdateProviderTests.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.SignCertInstaller.Tests;

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography.X509Certificates;
using System.Threading;
using System.Threading.Tasks;
using Autofac.Extras.Moq;
using ES.Build.Signing.SignCertInstaller.Implementations;
using ES.Build.Signing.SignCertInstaller.Interfaces;
using ES.Build.Signing.SignCertInstaller.Library.Types;
using Microsoft.Internal.Windows.Tools.Build.Utilities;
using Microsoft.Internal.Windows.Tools.Utilities.Certificates.Interfaces;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using Newtonsoft.Json;
using TDK;

[TestClass]
[DoNotParallelize]
public sealed class LastUpdateProviderTests
{
    private Uri KeyVaultUri = new("https://not_a_real_url.com");

    private List<string> Paths { get; } = [];

    [TestMethod]
    public async Task NeedsUpdateLastUpdateUriIsNullTrue()
    {
        using AutoMock mock = AutoMock.GetLoose();

        LastUpdateProvider provider = mock.Create<LastUpdateProvider>();

        AzureKeyVaultToCertStore scenario = new()
        {
            Name = "UnitTest"
        };

        TokenState result = await provider.NeedsUpdate(scenario).ConfigureAwait(false);

        Assert.AreEqual(TokenState.NoLastUpdateUri, result);
    }

    [TestMethod]
    public async Task NeedsUpdateNoTokenTrue()
    {
        using AutoMock mock = AutoMock.GetLoose();

        LastUpdateProvider provider = mock.Create<LastUpdateProvider>();

        AzureKeyVaultToCertStore scenario = new()
        {
            Name = "UnitTest",
            LastUpdateUri = new Uri("http://not_a_real_address.url")
        };

        TokenState result = await provider.NeedsUpdate(scenario).ConfigureAwait(false);

        Assert.AreEqual(TokenState.NotFound, result);
    }

    [TestMethod]
    public async Task NeedsUpdateVersionChangedTrue()
    {
        using AutoMock mock = AutoMock.GetLoose();

        LastUpdateProvider provider = mock.Create<LastUpdateProvider>();

        AzureKeyVaultToCertStore scenario = new()
        {
            Name = "UnitTest",
            LastUpdateUri = new Uri("http://not_a_real_address.url")
        };

        WriteToken(DateTimeOffset.Now, scenario, "not a valid version");

        TokenState result = await provider.NeedsUpdate(scenario).ConfigureAwait(false);

        Assert.AreEqual(TokenState.MismatchedVersion, result);
    }

    [TestMethod]
    public async Task NeedsUpdateUriChangedTrue()
    {
        using AutoMock mock = AutoMock.GetLoose();

        mock.Mock<IHttpClient>()
            .Setup(x => x.GetAsync(It.IsNotNull<Uri>(), It.IsAny<CancellationToken>()))
            .Returns(() =>
            {
                HttpResponseMessage message = new(HttpStatusCode.OK)
                {
                    Content = new StringContent(DateTimeOffset.Now.AddDays(-1).ToString(CultureInfo.InvariantCulture))
                };

                return Task.FromResult(message);
            });

        LastUpdateProvider provider = mock.Create<LastUpdateProvider>();

        AzureKeyVaultToCertStore scenario = new()
        {
            Name = "UnitTest",
            LastUpdateUri = new Uri("http://not_a_real_address.url")
        };

        WriteToken(DateTimeOffset.Now, scenario);

        // change Uri
        scenario.LastUpdateUri = new Uri("http://a_new_address.url");

        TokenState result = await provider.NeedsUpdate(scenario).ConfigureAwait(false);

        Assert.AreEqual(TokenState.UriChanged, result);
    }

    [TestMethod]
    public async Task NeedsUpdateUriFailsToReturnTrue()
    {
        using AutoMock mock = AutoMock.GetLoose();

        LastUpdateProvider provider = mock.Create<LastUpdateProvider>();

        AzureKeyVaultToCertStore scenario = new()
        {
            Name = "UnitTest",
            LastUpdateUri = new Uri("http://not_a_real_address.url")
        };

        WriteToken(DateTimeOffset.Now.AddDays(-1), scenario);

        TokenState result = await provider.NeedsUpdate(scenario).ConfigureAwait(false);

        Assert.AreEqual(TokenState.FailedToGetLastUpdateTime, result);
    }

    [TestMethod]
    public async Task NeedsUpdateLastUpdateTimeIsNewerThanTokenTimeTrue()
    {
        using AutoMock mock = AutoMock.GetLoose();

        mock.Mock<IHttpClient>()
            .Setup(x => x.GetAsync(It.IsNotNull<Uri>(), It.IsAny<CancellationToken>()))
            .Returns(() =>
            {
                HttpResponseMessage message = new(HttpStatusCode.OK)
                {
                    Content = new StringContent(DateTimeOffset.Now.ToString(CultureInfo.InvariantCulture))
                };

                return Task.FromResult(message);
            });

        mock.Mock<IHttpClientBuilder>()
            .Setup(x => x.Create())
            .Returns(() => mock.Create<IHttpClient>());

        LastUpdateProvider provider = mock.Create<LastUpdateProvider>();

        AzureKeyVaultToCertStore scenario = new()
        {
            Name = "UnitTest",
            LastUpdateUri = new Uri("http://not_a_real_address.url")
        };

        WriteToken(DateTimeOffset.Now.AddDays(-1), scenario);

        TokenState result = await provider.NeedsUpdate(scenario).ConfigureAwait(false);

        Assert.AreEqual(TokenState.Stale, result);
    }

    [TestMethod]
    public async Task NeedsUpdateLastUpdateTimeIsOlderThanTokenTimeFalse()
    {
        using AutoMock mock = AutoMock.GetLoose();

        mock.Mock<IHttpClient>()
            .Setup(x => x.GetAsync(It.IsNotNull<Uri>(), It.IsAny<CancellationToken>()))
            .Returns(() =>
            {
                HttpResponseMessage message = new(HttpStatusCode.OK)
                {
                    Content = new StringContent(DateTimeOffset.Now.AddDays(-1).ToString(CultureInfo.InvariantCulture))
                };

                return Task.FromResult(message);
            });

        mock.Mock<IHttpClientBuilder>()
            .Setup(x => x.Create())
            .Returns(() => mock.Create<IHttpClient>());

        X509Certificate2 cert1 = HelperFunctions.GenerateTestCert(DateTimeOffset.Now.AddDays(-10), DateTimeOffset.Now.AddDays(5));
        Dictionary<string, X509Certificate2> certsThatShouldBeInstalled = new()
        {
            { "TestCert1", cert1 }
        };

        mock.Mock<IX509Wrapper>()
            .Setup(x => x.GetStoreCertificates(It.IsAny<string>(), It.IsAny<StoreLocation>()))
            .Returns(() =>
            {
                X509Certificate2Collection collection =
                [
                    // all certs exist! (and a few more)
                    cert1,
                ];

                return collection;
            });

        mock.Mock<ICertificateFactory>()
            .Setup(x => x.CreateX509Wrapper(It.IsAny<ITelemetryContext>()))
            .Returns(() => mock.Create<IX509Wrapper>());

        LastUpdateProvider provider = mock.Create<LastUpdateProvider>();

        AzureKeyVaultToCertStore scenario = new()
        {
            Name = "UnitTest",
            LastUpdateUri = new Uri("http://not_a_real_address.url")
        };

        WriteToken(DateTimeOffset.Now, scenario, certs: certsThatShouldBeInstalled);

        TokenState result = await provider.NeedsUpdate(scenario).ConfigureAwait(false);

        Assert.AreEqual(TokenState.Fresh, result);
    }

    [TestMethod]
    public async Task NeedsUpdateThumbprintsNullTrue()
    {
        using AutoMock mock = AutoMock.GetLoose();

        mock.Mock<IHttpClient>()
            .Setup(x => x.GetAsync(It.IsNotNull<Uri>(), It.IsAny<CancellationToken>()))
            .Returns(() =>
            {
                HttpResponseMessage message = new(HttpStatusCode.OK)
                {
                    Content = new StringContent(DateTimeOffset.Now.AddDays(-1).ToString(CultureInfo.InvariantCulture))
                };

                return Task.FromResult(message);
            });

        mock.Mock<IHttpClientBuilder>()
            .Setup(x => x.Create())
            .Returns(() => mock.Create<IHttpClient>());

        LastUpdateProvider provider = mock.Create<LastUpdateProvider>();

        AzureKeyVaultToCertStore scenario = new()
        {
            Name = "UnitTest",
            LastUpdateUri = new Uri("http://not_a_real_address.url")
        };

        WriteToken(DateTimeOffset.Now, scenario);

        TokenState result = await provider.NeedsUpdate(scenario).ConfigureAwait(false);

        Assert.AreEqual(TokenState.ThumbprintsEmptyOrNull, result);
    }

    [TestMethod]
    public async Task NeedsUpdateCertsMissingTrue()
    {
        using AutoMock mock = AutoMock.GetLoose();

        mock.Mock<IHttpClient>()
            .Setup(x => x.GetAsync(It.IsNotNull<Uri>(), It.IsAny<CancellationToken>()))
            .Returns(() =>
            {
                HttpResponseMessage message = new(HttpStatusCode.OK)
                {
                    Content = new StringContent(DateTimeOffset.Now.AddDays(-1).ToString(CultureInfo.InvariantCulture))
                };

                return Task.FromResult(message);
            });

        mock.Mock<IHttpClientBuilder>()
            .Setup(x => x.Create())
            .Returns(() => mock.Create<IHttpClient>());

        X509Certificate2 cert1 = HelperFunctions.GenerateTestCert(DateTimeOffset.Now.AddDays(-10), DateTimeOffset.Now.AddDays(5));
        X509Certificate2 cert2 = HelperFunctions.GenerateTestCert(DateTimeOffset.Now.AddDays(-10), DateTimeOffset.Now.AddDays(5));
        X509Certificate2 cert3 = HelperFunctions.GenerateTestCert(DateTimeOffset.Now.AddDays(-10), DateTimeOffset.Now.AddDays(5));
        Dictionary<string, X509Certificate2> certsThatShouldBeInstalled = new()
        {
            ["TestCert1"] = cert1,
            ["TestCert2"] = cert2,
            ["TestCert3"] = cert3
        };

        mock.Mock<IX509Wrapper>()
            .Setup(x => x.GetStoreCertificates(It.IsAny<string>(), It.IsAny<StoreLocation>()))
            .Returns(() =>
            {
                X509Certificate2Collection collection = [cert1, cert2];
                // [cert3] is missing

                return collection;
            });

        mock.Mock<ICertificateFactory>()
            .Setup(x => x.CreateX509Wrapper(It.IsAny<ITelemetryContext>()))
            .Returns(() => mock.Create<IX509Wrapper>());

        LastUpdateProvider provider = mock.Create<LastUpdateProvider>();

        AzureKeyVaultToCertStore scenario = new()
        {
            Name = "UnitTest",
            LastUpdateUri = new Uri("http://not_a_real_address.url")
        };

        WriteToken(DateTimeOffset.Now, scenario, certs: certsThatShouldBeInstalled);

        TokenState result = await provider.NeedsUpdate(scenario).ConfigureAwait(false);

        Assert.AreEqual(TokenState.CertificatesMissingFromStore, result);
    }

    [TestMethod]
    public async Task NeedsUpdateCertsInstalledFalse()
    {
        using AutoMock mock = AutoMock.GetLoose();

        mock.Mock<IHttpClient>()
            .Setup(x => x.GetAsync(It.IsNotNull<Uri>(), It.IsAny<CancellationToken>()))
            .Returns(() =>
            {
                HttpResponseMessage message = new(HttpStatusCode.OK)
                {
                    Content = new StringContent(DateTimeOffset.Now.AddDays(-1).ToString(CultureInfo.InvariantCulture))
                };

                return Task.FromResult(message);
            });

        mock.Mock<IHttpClientBuilder>()
            .Setup(x => x.Create())
            .Returns(() => mock.Create<IHttpClient>());

        X509Certificate2 cert1 = HelperFunctions.GenerateTestCert(DateTimeOffset.Now.AddDays(-10), DateTimeOffset.Now.AddDays(5));
        X509Certificate2 cert2 = HelperFunctions.GenerateTestCert(DateTimeOffset.Now.AddDays(-10), DateTimeOffset.Now.AddDays(5));
        X509Certificate2 cert3 = HelperFunctions.GenerateTestCert(DateTimeOffset.Now.AddDays(-10), DateTimeOffset.Now.AddDays(5));
        Dictionary<string, X509Certificate2> certsThatShouldBeInstalled = new()
        {
            { "TestCert1", cert1 },
            { "TestCert2", cert2 },
            { "TestCert3", cert3 }
        };

        mock.Mock<IX509Wrapper>()
            .Setup(x => x.GetStoreCertificates(It.IsAny<string>(), It.IsAny<StoreLocation>()))
            .Returns(() =>
            {
                X509Certificate2Collection collection =
                [
                    // all certs exist! (and a few more)
                    cert1,
                    cert2,
                    cert3,
                    HelperFunctions.GenerateTestCert(DateTimeOffset.Now.AddDays(-10), DateTimeOffset.Now.AddDays(5)),
                    HelperFunctions.GenerateTestCert(DateTimeOffset.Now.AddDays(-10), DateTimeOffset.Now.AddDays(5)),
                    HelperFunctions.GenerateTestCert(DateTimeOffset.Now.AddDays(-10), DateTimeOffset.Now.AddDays(5)),
                ];

                return collection;
            });

        mock.Mock<ICertificateFactory>()
            .Setup(x => x.CreateX509Wrapper(It.IsAny<ITelemetryContext>()))
            .Returns(() => mock.Create<IX509Wrapper>());

        LastUpdateProvider provider = mock.Create<LastUpdateProvider>();

        AzureKeyVaultToCertStore scenario = new()
        {
            Name = "UnitTest",
            LastUpdateUri = new Uri("http://not_a_real_address.url")
        };

        WriteToken(DateTimeOffset.Now, scenario, certs: certsThatShouldBeInstalled);

        TokenState result = await provider.NeedsUpdate(scenario).ConfigureAwait(false);

        Assert.AreEqual(TokenState.Fresh, result);
    }

    [TestMethod]
    public void SetTokenNoFile()
    {
        using AutoMock mock = AutoMock.GetLoose();

        LastUpdateProvider provider = mock.Create<LastUpdateProvider>();

        AzureKeyVaultToCertStore scenario = new()
        {
            Name = "UnitTest",
        };

        DateTimeOffset expected = DateTimeOffset.Now;

        provider.SetToken(scenario, expected, KeyVaultUri.ToString(), []);

        string tokenPath = LastUpdateProvider.CreateTokenFileName(scenario);
        Paths.Add(tokenPath);

        string tokenContent = File.ReadAllText(tokenPath);
        LastUpdateToken actual = JsonConvert.DeserializeObject<LastUpdateToken>(tokenContent);

        Assert.AreEqual(expected.ToString(CultureInfo.InvariantCulture), actual.InstallTime.ToString(CultureInfo.InvariantCulture));
    }

    [TestMethod]
    public void SetTokenThumbprintsAreSaved()
    {
        using AutoMock mock = AutoMock.GetLoose();

        LastUpdateProvider provider = mock.Create<LastUpdateProvider>();

        AzureKeyVaultToCertStore scenario = new()
        {
            Name = "UnitTest",
        };

        DateTimeOffset expected = DateTimeOffset.Now;

        Dictionary<string, X509Certificate2> certsThatShouldBeInstalled = new()
        {
            { "TestCert1", HelperFunctions.GenerateTestCert(DateTimeOffset.Now.AddDays(-10), DateTimeOffset.Now.AddDays(5)) },
            { "TestCert2", HelperFunctions.GenerateTestCert(DateTimeOffset.Now.AddDays(-10), DateTimeOffset.Now.AddDays(5)) },
            { "TestCert3", HelperFunctions.GenerateTestCert(DateTimeOffset.Now.AddDays(-10), DateTimeOffset.Now.AddDays(5)) }
        };

        provider.SetToken(scenario, expected, KeyVaultUri.ToString(), certsThatShouldBeInstalled);

        string tokenPath = LastUpdateProvider.CreateTokenFileName(scenario);
        Paths.Add(tokenPath);

        string tokenContent = File.ReadAllText(tokenPath);
        LastUpdateToken actual = JsonConvert.DeserializeObject<LastUpdateToken>(tokenContent);

        Assert.AreEqual(certsThatShouldBeInstalled.Count, actual.CertNameThumbprints.Count);

        Dictionary<string, string> expectedCertNameThumbprints = certsThatShouldBeInstalled
            .ToDictionary(kvp => kvp.Key, kvp => kvp.Value.Thumbprint);
        foreach (var kvp in expectedCertNameThumbprints)
        {
            bool anyFound = actual.CertNameThumbprints.Any(x => x.Equals(kvp));
            Assert.IsTrue(anyFound);
        }

        Assert.AreEqual(expected.ToString(CultureInfo.InvariantCulture), actual.InstallTime.ToString(CultureInfo.InvariantCulture));
    }

    [TestMethod]
    public void SetTokenFileAlreadyExists()
    {
        using AutoMock mock = AutoMock.GetLoose();

        LastUpdateProvider provider = mock.Create<LastUpdateProvider>();

        AzureKeyVaultToCertStore scenario = new()
        {
            Name = "UnitTest",
        };

        WriteToken(DateTimeOffset.Now.AddDays(-1), scenario);

        DateTimeOffset expected = DateTimeOffset.Now;

        provider.SetToken(scenario, expected, KeyVaultUri.ToString(), []);

        string tokenPath = LastUpdateProvider.CreateTokenFileName(scenario);
        Paths.Add(tokenPath);

        string tokenContent = File.ReadAllText(tokenPath);
        LastUpdateToken actual = JsonConvert.DeserializeObject<LastUpdateToken>(tokenContent);

        Assert.AreEqual(expected.ToString(CultureInfo.InvariantCulture), actual.InstallTime.ToString(CultureInfo.InvariantCulture));
    }

    [TestMethod]
    public void SetTokenLastUpdateTokenUriIsEmpty()
    {
        using AutoMock mock = AutoMock.GetLoose();

        LastUpdateProvider provider = mock.Create<LastUpdateProvider>();

        AzureKeyVaultToCertStore scenario = new()
        {
            Name = "UnitTest"
        };

        provider.SetToken(scenario, DateTimeOffset.UtcNow, KeyVaultUri.ToString(), []);

        // no exception
    }

    [TestMethod()]
    public void RemoveTokenTokenExists()
    {
        using AutoMock mock = AutoMock.GetLoose();

        LastUpdateProvider provider = mock.Create<LastUpdateProvider>();

        AzureKeyVaultToCertStore scenario = new()
        {
            Name = "UnitTest"
        };

        DateTimeOffset expected = DateTimeOffset.Now;

        provider.SetToken(scenario, expected, KeyVaultUri.ToString(), []);

        string tokenPath = LastUpdateProvider.CreateTokenFileName(scenario);
        Paths.Add(tokenPath);

        provider.RemoveToken(scenario);

        Assert.IsFalse(LongFile.Exists(tokenPath));
    }

    [TestInitialize]
    public void InitializeClearTokenList()
    {
        Paths.Clear();
    }

    [TestCleanup]
    public void CleanupRemoveLastUpdateFiles()
    {
        Paths
            .ForEach(file =>
            {
                File.Delete(file);
            });
    }

    private void WriteToken(DateTimeOffset tokenTime, AzureKeyVaultToCertStore scenario, string version = null, Dictionary<string, X509Certificate2> certs = null)
    {
        LastUpdateToken token = new()
        {
            Version = version ?? LastUpdateToken.CurrentVersion,
            InstallTime = tokenTime,
            LastUsedUri = KeyVaultUri.ToString(),
            SetName = scenario.SetName,
            SetType = scenario.SetCertificateType,
            LastUpdateUri = scenario.LastUpdateUri?.ToString(),
            StoreName = scenario.StoreName,
            StoreLocation = scenario.StoreLocation ?? StoreLocation.CurrentUser,
            CertNameThumbprints = certs?.ToDictionary(kvp => kvp.Key, kvp => kvp.Value.Thumbprint)
        };

        string fileName = LastUpdateProvider.CreateTokenFileName(scenario);
        string directory = Path.GetDirectoryName(fileName);

        if (!Directory.Exists(directory))
        {
            Directory.CreateDirectory(directory);
        }

        File.WriteAllText(fileName, JsonConvert.SerializeObject(token));

        Paths.Add(fileName);
    }
}
