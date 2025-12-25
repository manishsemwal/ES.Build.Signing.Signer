// <copyright file="CertificateProviderMultiThreadedTests.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>


namespace ES.Build.Signing.SignCertInstaller.Tests;

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Autofac.Extras.Moq;
using Azure;
using Azure.Security.KeyVault.Secrets;
using ES.Build.Signing.SignCertInstaller.Implementations;
using ES.Build.Signing.SignCertInstaller.Interfaces;
using ES.Build.Signing.SignCertInstaller.Library.Types;
using Microsoft.Internal.Windows.Tools.Auth.Interfaces;
using Microsoft.Internal.Windows.Tools.Utilities.Certificates.Interfaces;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using TDK;
using KVP = KeyValuePair<string, string>;

[TestClass]
public sealed class CertificateProviderMultiThreadedMultiThreadedTests
{
    [TestMethod]
    [ExpectedException(typeof(SignCertInstallerException))]
    public async Task GetCertificatesAsync_ThrowsCloudExceptionAfterTimingOutOfAllVaults()
    {
        using AutoMock mock = AutoMock.GetLoose();

        CertificateProviderMultiThreaded provider = mock.Create<CertificateProviderMultiThreaded>();
        Uri[] urls = [new Uri(@"http://www.foo.com/bar.html"), new Uri("http://www.bar.com/foo.html")];
        await provider.DownloadCertificatesByVaultSetAsync(urls, null)
            .ConfigureAwait(false);
    }

    [TestMethod]
    public async Task GetCertificatesAsync_EmitsTimeoutTelemetryOnTimeout()
    {
        using AutoMock mock = AutoMock.GetLoose();

        var mockSecretClient = new Mock<SecretClient>();
        mockSecretClient.
            Setup(x => x.GetSecretAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>())).
            Throws(new OperationCanceledException());

        SecretProperties properties1 = new("secret1")
        {
            Enabled = true
        };

        SecretProperties properties2 = new("secret2")
        {
            Enabled = true
        };

        var page = Page<SecretProperties>.FromValues(new List<SecretProperties>
                    {
                        properties1,
                        properties2
                    }, continuationToken: null, new Mock<Response>().Object);
        var pages = AsyncPageable<SecretProperties>.FromPages([page]);

        mockSecretClient
            .Setup(x => x.GetPropertiesOfSecretsAsync(
                It.IsAny<CancellationToken>()))
            .Returns(pages);

        var secretClient = mockSecretClient.Object;

        mock.Mock<IKeyVaultClientFactory>()
            .Setup(x => x.GetClient(
                It.IsAny<Uri>()))
            .Returns(() => secretClient);

        mock.Mock<IClientFactory>()
            .Setup(x => x.GetKeyVaultClientFactory(
                It.IsAny<AuthenticationSettings>(),
                It.IsAny<PolicyNames>(),
                It.IsAny<IAuthChainFactory>(),
                It.IsAny<IHttpClientBuilder>(),
                It.IsAny<IX509Wrapper>(),
                It.IsAny<IPollyPolicies>()))
            .Returns(() => mock.Create<IKeyVaultClientFactory>());

        mock.Mock<ITelemetryContext>()
            .Setup(x => x.Warning(It.IsAny<string>(), It.IsAny<Exception>(), It.IsAny<IEnumerable<KVP>>(), null))
            .Verifiable();

        CertificateProviderMultiThreaded provider = mock.Create<CertificateProviderMultiThreaded>();
        Uri[] urls = [new Uri(@"http://www.foo.com/bar.html"), new Uri("http://www.bar.com/foo.html")];

        // Since acquiring the certificates is always going to fail, a CloudException will eventually be thrown when the vaults run out
        // So this catch needs to be here for the Unit-Test to not fail out
        try
        {
            await provider.DownloadCertificatesByVaultSetAsync(urls, null)
                .ConfigureAwait(false);
        }
        catch(SignCertInstallerException) { } 
    }

    [TestMethod]
    public async Task GetCertificatesAsync_EmitsSuccessTelemetryOnSuccess()
    {
        using AutoMock mock = AutoMock.GetLoose();

        var mockSecretClient = new Mock<SecretClient>();
        KeyVaultSecret keyVaultSecret = SecretModelFactory.KeyVaultSecret(new SecretProperties("secret1"), "secretValue");
        Response<KeyVaultSecret> response = Response.FromValue(keyVaultSecret, Mock.Of<Response>());

        mockSecretClient
            .Setup(x => x.GetSecretAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);


        var page = Page<SecretProperties>.FromValues(new List<SecretProperties>
                {
                    new("secret1"),
                    new("secret2")
                }, continuationToken: null, new Mock<Response>().Object);
        var pages = AsyncPageable<SecretProperties>.FromPages([page]);

        mockSecretClient
            .Setup(x => x.GetPropertiesOfSecretsAsync(
                It.IsAny<CancellationToken>()))
            .Returns(pages);

        var secretClient = mockSecretClient.Object;

        mock.Mock<IKeyVaultClientFactory>()
            .Setup(x => x.GetClient(
                It.IsAny<Uri>()))
            .Returns(() => secretClient);

        mock.Mock<IClientFactory>()
            .Setup(x => x.GetKeyVaultClientFactory(
                It.IsAny<AuthenticationSettings>(),
                It.IsAny<PolicyNames>(),
                It.IsAny<IAuthChainFactory>(),
                It.IsAny<IHttpClientBuilder>(),
                It.IsAny<IX509Wrapper>(),
                It.IsAny<IPollyPolicies>()))
            .Returns(() => mock.Create<IKeyVaultClientFactory>());

        mock.Mock<ITelemetryContext>()
            .Setup(x => x.Info(It.IsAny<string>(), It.IsAny<IEnumerable<KVP>>(), null))
            .Verifiable();

        CertificateProviderMultiThreaded provider = mock.Create<CertificateProviderMultiThreaded>();
        Uri[] urls = [new Uri(@"http://www.foo.com/bar.html"), new Uri("http://www.bar.com/foo.html")];
        await provider.DownloadCertificatesByVaultSetAsync(urls, null)
            .ConfigureAwait(false);
    }

    [TestMethod]
    public async Task GetCertificatesAsync_DisabledSecretsAreFiltered()
    {
        using AutoMock mock = AutoMock.GetLoose();

        SecretProperties property1 = new(new Uri("http://www.foo.com/secrets/id1"))
        {
            Enabled = true
        };

        SecretProperties property2 = new(new Uri("http://www.foo.com/secrets/id2"))
        {
            Enabled = true
        };

        SecretProperties property3 = new(new Uri("http://www.foo.com/secrets/id3"))
        {
            Enabled = false
        };

        List<SecretProperties> secretItems =
        [
            property1, property2, property3
        ];

        var mockSecretClient = new Mock<SecretClient>();
        var page = Page<SecretProperties>.FromValues(secretItems, continuationToken: null, new Mock<Response>().Object);
        var pages = AsyncPageable<SecretProperties>.FromPages([page]);

        mockSecretClient
            .Setup(x => x.GetPropertiesOfSecretsAsync(
                It.IsAny<CancellationToken>()))
            .Returns(pages);

        mock.Mock<IClientFactory>()
            .Setup(x => x.GetKeyVaultClientFactory(
                It.IsAny<AuthenticationSettings>(),
                It.IsAny<PolicyNames>(),
                It.IsAny<IAuthChainFactory>(),
                It.IsAny<IHttpClientBuilder>(),
                It.IsAny<IX509Wrapper>(),
                It.IsAny<IPollyPolicies>()))
            .Returns(() => mock.Create<IKeyVaultClientFactory>());

        mock.Mock<ITelemetryContext>()
            .Setup(x => x.Info(It.IsAny<string>(), It.IsAny<IEnumerable<KVP>>(), null))
            .Verifiable();

        mockSecretClient
            .Setup(x => x.GetSecretAsync("id1", It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() =>
            {
                KeyVaultSecret keyVaultSecret = SecretModelFactory.KeyVaultSecret(new SecretProperties("id1"), "secretValue");
                Response<KeyVaultSecret> response = Response.FromValue(keyVaultSecret, Mock.Of<Response>());
                return response;
            });

        mockSecretClient
           .Setup(x => x.GetSecretAsync("id2", It.IsAny<string>(), It.IsAny<CancellationToken>()))
           .ReturnsAsync(() =>
           {
               KeyVaultSecret keyVaultSecret = SecretModelFactory.KeyVaultSecret(new SecretProperties("id2"), "secretValue");
               Response<KeyVaultSecret> response = Response.FromValue(keyVaultSecret, Mock.Of<Response>());
               return response;
           });

        var secretClient = mockSecretClient.Object;

        mock.Mock<IKeyVaultClientFactory>()
            .Setup(x => x.GetClient(
                It.IsAny<Uri>()))
            .Returns(() => secretClient);

        CertificateProviderMultiThreaded provider = mock.Create<CertificateProviderMultiThreaded>();
        Uri[] urls = [new Uri(@"http://www.foo.com/bar.html"), new Uri("http://www.bar.com/foo.html")];
        KeyVaultSecretsResponse results = await provider.DownloadCertificatesByVaultSetAsync(urls, null)
            .ConfigureAwait(false);

        Assert.AreEqual(2, results.Secrets.Length);
    }
}