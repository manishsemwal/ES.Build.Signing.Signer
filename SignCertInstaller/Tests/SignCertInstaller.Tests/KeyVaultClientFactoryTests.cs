// <copyright file="KeyVaultClientFactoryTests.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.SignCertInstaller.Tests;

using System;
using System.Security.Cryptography.X509Certificates;
using System.Threading.Tasks;
using Autofac.Extras.Moq;
using Azure.Core;
using ES.Build.Signing.SignCertInstaller.Implementations;
using ES.Build.Signing.SignCertInstaller.Interfaces;
using ES.Build.Signing.SignCertInstaller.Library.Types;
using ES.Build.Signing.SignCertInstaller.Types;
using Microsoft.Extensions.Logging;
using Microsoft.Internal.Windows.Tools.Auth.Implementations;
using Microsoft.Internal.Windows.Tools.Auth.Interfaces;
using Microsoft.Internal.Windows.Tools.Utilities.Certificates.Interfaces;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using Polly;
using Polly.Registry;
using Polly.Retry;
using TDK;

/// <summary>
/// Most of the functionality in KeyVaultClientFactory depends on external services, machine configuration, user, and other environmental concerns.
/// These test are therefore limited to the small pieces that are testable, such as exception handling for invalid inputs.
/// </summary>
[TestClass]
public sealed class KeyVaultClientFactoryTests
{
    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void GetAccessToken_User(bool nonInteractive)
    {
        const string expectedToken = "SuccessToken";
        TokenCredential tokenCredential = new AccessTokenCredential(new(expectedToken, DateTimeOffset.MaxValue));

        AutoMock mock = AutoMock.GetLoose();

        mock.Mock<IReadOnlyPolicyRegistry<string>>()
            .Setup(x => x.Get<AsyncRetryPolicy>(It.IsAny<string>()))
            .Returns(Policy.Handle<Exception>().WaitAndRetryAsync(1, (i) => TimeSpan.FromSeconds(1)));

        mock.Mock<IPollyPolicies>()
            .Setup(x => x.Get<AsyncRetryPolicy>(It.IsAny<string>()))
            .Returns(() => mock.Create<IReadOnlyPolicyRegistry<string>>().Get<AsyncRetryPolicy>("test"));

        AppSettings appSettings = new()
        {
            ClientID = Guid.NewGuid().ToString(),
            NonInteractive = nonInteractive
        };
        mock.Provide(appSettings);

        mock.Mock<IAuthChain>()
            .Setup(x => x.GetTokenCredentialAsync(
                It.IsAny<ITelemetryContext>(),
                It.IsAny<ILogger>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.FromResult(tokenCredential));

        mock.Mock<IAuthChain>()
            .Setup(x => x.GetAccessToken(
                It.IsAny<ITelemetryContext>(),
                It.IsAny<ILogger>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.FromResult(expectedToken));

        IUserAuthChainConfiguration passedConfiguration = null;

        // success case
        mock.Mock<IAuthChainFactory>()
            .Setup(x => x.CreateAuthChain(It.Is<IAuthChainConfiguration>(acc => true == acc is IUserAuthChainConfiguration), It.IsAny<IJwtTokenValidator>()))
            .Callback((IAuthChainConfiguration configuration, IJwtTokenValidator validator) => passedConfiguration = configuration as IUserAuthChainConfiguration)
            .Returns(mock.Create<IAuthChain>());

        // fail case
        mock.Mock<IAuthChainFactory>()
            .Setup(x => x.CreateAuthChain(It.Is<IAuthChainConfiguration>(acc => false == acc is IUserAuthChainConfiguration), It.IsAny<IJwtTokenValidator>()))
            .Throws(new NotSupportedException($"It wasn't a {nameof(IUserAuthChainConfiguration)}"));

        mock.Provide(new PolicyNames()
        {
            MsalRetryPolicyName = "test-policy"
        });

        KeyVaultClientFactory factory = mock.Create<KeyVaultClientFactory>();
        factory.AuthenticationSettings = null;

        string token = factory.GetTokenCredential().GetToken(default, default).Token;

        Assert.AreEqual(expectedToken, token);

        Assert.AreEqual(appSettings.ClientID, passedConfiguration.ClientID);
        Assert.AreEqual("https://vault.azure.net/.default", passedConfiguration.AuthScope);
        Assert.AreEqual(!appSettings.NonInteractive, passedConfiguration.AllowInteractive);
        Assert.AreEqual(appSettings.TenantName, passedConfiguration.TenantName);
    }

    /// <summary>
    /// Regression test to catch:
    /// Bug 41161858: Razzle startup fails on IC machines because of bootstrap signing certificates auth.
    /// </summary>
    /// <remarks>
    /// Interactive auth is enabled, that means this unit test may cause a pop up.
    /// </remarks>
    [TestMethod]
    public void GetAccessToken_User_ActuallyCallMSAL()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("AGENT_NAME")) is false)
        {
            Assert.Inconclusive("Local Test Only: This can't run on ADO Build Agents");
            return;
        }

        AutoMock mock = AutoMock.GetLoose();

        mock.Mock<IReadOnlyPolicyRegistry<string>>()
            .Setup(x => x.Get<AsyncRetryPolicy>(It.IsAny<string>()))
            .Returns(Policy.Handle<Exception>().WaitAndRetryAsync(1, (i) => TimeSpan.FromSeconds(1)));

        mock.Mock<IPollyPolicies>()
            .Setup(x => x.Get<AsyncRetryPolicy>(It.IsAny<string>()))
            .Returns(() => mock.Create<IReadOnlyPolicyRegistry<string>>().Get<AsyncRetryPolicy>("test"));

        mock.Provide<IAuthChainFactory>(new AuthChainFactory());

        AppSettings appSettings = new()
        {
            ClientID = "872cd9fa-d31f-45e0-9eab-6e460a02d1f1",
            NonInteractive = false
        };
        mock.Provide(appSettings);

        mock.Provide(new PolicyNames()
        {
            MsalRetryPolicyName = "test-policy"
        });

        KeyVaultClientFactory factory = mock.Create<KeyVaultClientFactory>();
        factory.AuthenticationSettings = null;

        string token = factory.GetTokenCredential().GetToken(default, default).Token;

        Assert.IsFalse(string.IsNullOrWhiteSpace(token));
    }

    [TestMethod]
    [DataRow("CN=testsubjectname", "storeName", StoreLocation.LocalMachine, "microsoft")]
    [DataRow("CN=testsubjectname", "", StoreLocation.CurrentUser, "pme")]
    [DataRow("testsubjectname_withoutCN", "", StoreLocation.CurrentUser, null)]
    public void GetAccessToken_Certificate(string subjectName, string storeName, StoreLocation storeLocation, string tenantName)
    {
        const string expectedToken = "SuccessToken";
        string expectedSubjectName = (subjectName?.StartsWith("CN=", StringComparison.OrdinalIgnoreCase) is true) ? subjectName : "CN=" + subjectName;

        AutoMock mock = CreateMockForGetAccessToken_Certificate(expectedSubjectName);

        AppSettings appSettings = new()
        {
            ClientID = Guid.NewGuid().ToString(),
            AuthCertSubjectName = subjectName,
            AuthCertStoreName = storeName,
            AuthCertStoreLocation = storeLocation,
            TenantName = tenantName
        };
        mock.Provide(appSettings);

        ICertificateAuthChainConfiguration passedConfiguration = null;

        // success case
        mock.Mock<IAuthChainFactory>()
            .Setup(x => x.CreateAuthChain(It.Is<IAuthChainConfiguration>(acc => true == acc is ICertificateAuthChainConfiguration), It.IsAny<IJwtTokenValidator>()))
            .Callback((IAuthChainConfiguration configuration, IJwtTokenValidator validator) => passedConfiguration = configuration as ICertificateAuthChainConfiguration)
            .Returns(mock.Create<IAuthChain>());

        mock.Provide(new PolicyNames()
        {
            MsalRetryPolicyName = "test-policy"
        });

        KeyVaultClientFactory factory = mock.Create<KeyVaultClientFactory>();
        factory.AuthenticationSettings = null;

        string token = factory.GetTokenCredential().GetToken(default, default).Token;

        Assert.AreEqual(expectedToken, token);

        Assert.AreEqual(appSettings.ClientID, passedConfiguration.ClientID);
        Assert.AreEqual("https://vault.azure.net/.default", passedConfiguration.AuthScope);
        Assert.AreEqual(appSettings.TenantName, passedConfiguration.TenantName);
        Assert.AreEqual(expectedSubjectName, passedConfiguration.SubjectName);
        Assert.AreEqual(appSettings.AuthCertStoreName, passedConfiguration.StoreName);
        Assert.AreEqual(appSettings.AuthCertStoreLocation, passedConfiguration.StoreLocation);
    }

    [TestMethod]
    [DataRow("CN=testsubjectname", "storeName", StoreLocation.LocalMachine, "microsoft")]
    [DataRow("CN=testsubjectname", "", StoreLocation.CurrentUser, "pme")]
    [DataRow("testsubjectname_withoutCN", "", StoreLocation.CurrentUser, null)]
    public void GetAccessToken_Certificate_WithAuthSettings(string subjectName, string storeName, StoreLocation storeLocation, string tenantName)
    {
        const string expectedToken = "SuccessToken";
        string expectedSubjectName = (subjectName?.StartsWith("CN=", StringComparison.OrdinalIgnoreCase) is true) ? subjectName : "CN=" + subjectName;

        AutoMock mock = CreateMockForGetAccessToken_Certificate("SignCertInstaller.pme.microsoft.com");

        AuthenticationSettings authSettings = new()
        {
            Type = AuthenticationType.Certificate,
            AllowInteractive = false,
            AuthCertSubjectName = "SignCertInstaller.pme.microsoft.com",
            AuthCertLocations =
            [
                new AuthCertLocation
                {
                    AuthCertStoreName = "My",
                    AuthCertStoreLocation = StoreLocation.CurrentUser,
                }
            ],
            ClientID = "12345678-17e4-5678-1234-dd977ab2cc0e",
            TenantName = "pme"
        };
        mock.Provide(authSettings);

        AppSettings appSettings = new()
        {
            ClientID = Guid.NewGuid().ToString(),
            AuthCertSubjectName = subjectName,
            AuthCertStoreName = storeName,
            AuthCertStoreLocation = storeLocation,
            TenantName = tenantName
        };
        mock.Provide(appSettings);

        ICertificateAuthChainConfiguration passedConfiguration = null;

        // success case
        mock.Mock<IAuthChainFactory>()
            .Setup(x => x.CreateAuthChain(It.Is<IAuthChainConfiguration>(acc => true == acc is ICertificateAuthChainConfiguration), It.IsAny<IJwtTokenValidator>()))
            .Callback((IAuthChainConfiguration configuration, IJwtTokenValidator validator) => passedConfiguration = configuration as ICertificateAuthChainConfiguration)
            .Returns(mock.Create<IAuthChain>());

        mock.Provide(new PolicyNames()
        {
            MsalRetryPolicyName = "test-policy"
        });

        KeyVaultClientFactory factory = mock.Create<KeyVaultClientFactory>();

        string token = factory.GetTokenCredential().GetToken(default, default).Token;

        Assert.AreEqual(expectedToken, token);

        Assert.AreEqual(authSettings.ClientID, passedConfiguration.ClientID);
        Assert.AreEqual("https://vault.azure.net/.default", passedConfiguration.AuthScope);
        Assert.AreEqual(authSettings.TenantName, passedConfiguration.TenantName);
        Assert.AreEqual("CN=" + authSettings.AuthCertSubjectName, passedConfiguration.SubjectName);
        Assert.AreEqual(authSettings.AuthCertLocations[0].AuthCertStoreName, passedConfiguration.StoreName);
        Assert.AreEqual(authSettings.AuthCertLocations[0].AuthCertStoreLocation, passedConfiguration.StoreLocation);
    }

    [TestMethod]
    [DataRow("CN=testsubjectname", "storeName", StoreLocation.LocalMachine, "microsoft")]
    [DataRow("CN=testsubjectname", "", StoreLocation.CurrentUser, "pme")]
    [DataRow("testsubjectname_withoutCN", "", StoreLocation.CurrentUser, "")]
    public void GetAccessToken_Certificate_WithAuthSettingsOverride(string subjectName, string storeName, StoreLocation storeLocation, string tenantName)
    {
        const string expectedToken = "SuccessToken";
        string expectedSubjectName = (subjectName?.StartsWith("CN=", StringComparison.OrdinalIgnoreCase) ?? false) ? subjectName : "CN=" + subjectName;

        AutoMock mock = CreateMockForGetAccessToken_Certificate(subjectName);

        AuthenticationSettings authSettings = new()
        {
            Type = AuthenticationType.Certificate,
            AllowInteractive = false,
            AuthCertSubjectName = "SignCertInstaller.pme.microsoft.com",
            AuthCertLocations =
            [
                new AuthCertLocation
                {
                    AuthCertStoreName = "My",
                    AuthCertStoreLocation = StoreLocation.CurrentUser,
                }
            ],
            ClientID = "12345678-17e4-5678-1234-dd977ab2cc0e",
            TenantName = "pme"
        };
        mock.Provide(authSettings);

        AppSettings appSettings = new()
        {
            ClientID = Guid.NewGuid().ToString(),
            AuthCertSubjectName = subjectName,
            AuthCertStoreName = storeName,
            AuthCertStoreLocation = storeLocation,
            TenantName = tenantName,
            OverrideRequestConfigAuthSettings = true
        };
        mock.Provide(appSettings);

        ICertificateAuthChainConfiguration passedConfiguration = null;

        // success case
        mock.Mock<IAuthChainFactory>()
            .Setup(x => x.CreateAuthChain(It.Is<IAuthChainConfiguration>(acc => true == acc is ICertificateAuthChainConfiguration), It.IsAny<IJwtTokenValidator>()))
            .Callback((IAuthChainConfiguration configuration, IJwtTokenValidator validator) => passedConfiguration = configuration as ICertificateAuthChainConfiguration)
            .Returns(mock.Create<IAuthChain>());

        mock.Provide(new PolicyNames()
        {
            MsalRetryPolicyName = "test-policy"
        });

        KeyVaultClientFactory factory = mock.Create<KeyVaultClientFactory>();

        string token = factory.GetTokenCredential().GetToken(default, default).Token;

        Assert.AreEqual(expectedToken, token);

        Assert.AreEqual(appSettings.ClientID, passedConfiguration.ClientID);
        Assert.AreEqual("https://vault.azure.net/.default", passedConfiguration.AuthScope);
        Assert.AreEqual(appSettings.TenantName, passedConfiguration.TenantName);
        Assert.AreEqual(expectedSubjectName, passedConfiguration.SubjectName);
        Assert.AreEqual(appSettings.AuthCertStoreName, passedConfiguration.StoreName);
        Assert.AreEqual(appSettings.AuthCertStoreLocation, passedConfiguration.StoreLocation);
    }

    /// <summary>
    /// Test when OverrideRequestConfigAuthSettings is true and not all properties from AuthenticationSettings are overridden.
    /// Consider values for such properties from AuthenticationSettings.
    /// </summary>
    [TestMethod]
    public void GetAccessToken_Certificate_WithAuthSettingsPartialOverride()
    {
        const string subjectName = "testsubjectname";
        const string storeName = "teststorename";
        StoreLocation storeLocation = StoreLocation.CurrentUser;
        const string expectedToken = "SuccessToken";
        string expectedSubjectName = subjectName.StartsWith("CN=", StringComparison.Ordinal) ? subjectName : "CN=" + subjectName;

        AutoMock mock = CreateMockForGetAccessToken_Certificate(subjectName);

        AuthenticationSettings authSettings = new()
        {
            Type = AuthenticationType.Certificate,
            AllowInteractive = false,
            AuthCertSubjectName = "SignCertInstaller.pme.microsoft.com",
            AuthCertLocations =
            [
                new AuthCertLocation
                {
                    AuthCertStoreName = "My",
                    AuthCertStoreLocation = StoreLocation.CurrentUser,
                }
            ],
            ClientID = "12345678-17e4-5678-1234-dd977ab2cc0e",
            TenantName = "pme",
            TenantID = "tenantId"
        };
        mock.Provide(authSettings);

        AppSettings appSettings = new()
        {
            AuthCertSubjectName = subjectName,
            AuthCertStoreName = storeName,
            AuthCertStoreLocation = storeLocation,
            OverrideRequestConfigAuthSettings = true
        };
        mock.Provide(appSettings);

        ICertificateAuthChainConfiguration passedConfiguration = null;

        // success case
        mock.Mock<IAuthChainFactory>()
            .Setup(x => x.CreateAuthChain(It.Is<IAuthChainConfiguration>(acc => true == acc is ICertificateAuthChainConfiguration), It.IsAny<IJwtTokenValidator>()))
            .Callback((IAuthChainConfiguration configuration, IJwtTokenValidator validator) => passedConfiguration = configuration as ICertificateAuthChainConfiguration)
            .Returns(mock.Create<IAuthChain>());

        mock.Provide(new PolicyNames()
        {
            MsalRetryPolicyName = "test-policy"
        });

        KeyVaultClientFactory factory = mock.Create<KeyVaultClientFactory>();

        string token = factory.GetTokenCredential().GetToken(default, default).Token;

        Assert.AreEqual(expectedToken, token);

        Assert.AreEqual(authSettings.ClientID, passedConfiguration.ClientID);
        Assert.AreEqual("https://vault.azure.net/.default", passedConfiguration.AuthScope);
        Assert.AreEqual(authSettings.TenantName, passedConfiguration.TenantName);
        Assert.AreEqual(expectedSubjectName, passedConfiguration.SubjectName);
        Assert.AreEqual(appSettings.AuthCertStoreName, passedConfiguration.StoreName);
        Assert.AreEqual(appSettings.AuthCertStoreLocation, passedConfiguration.StoreLocation);
    }

    private AutoMock CreateMockForGetAccessToken_Certificate(string authCertSubjectName)
    {
        AutoMock mock = AutoMock.GetLoose();

        string token = "SuccessToken";
        TokenCredential tokenCredential = new AccessTokenCredential(new(token, DateTimeOffset.MaxValue));

        mock.Mock<IReadOnlyPolicyRegistry<string>>()
            .Setup(x => x.Get<AsyncRetryPolicy>(It.IsAny<string>()))
            .Returns(Policy.Handle<Exception>().WaitAndRetryAsync(1, (i) => TimeSpan.FromSeconds(1)));

        mock.Mock<IPollyPolicies>()
            .Setup(x => x.Get<AsyncRetryPolicy>(It.IsAny<string>()))
            .Returns(() => mock.Create<IReadOnlyPolicyRegistry<string>>().Get<AsyncRetryPolicy>("test"));

        mock.Mock<IAuthChain>()
            .Setup(x => x.GetTokenCredentialAsync(
                It.IsAny<ITelemetryContext>(),
                It.IsAny<ILogger>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.FromResult(tokenCredential));

        mock.Mock<IAuthChain>()
            .Setup(x => x.GetAccessToken(
                It.IsAny<ITelemetryContext>(),
                It.IsAny<ILogger>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.FromResult(token));

        // fail case
        mock.Mock<IAuthChainFactory>()
            .Setup(x => x.CreateAuthChain(It.Is<IAuthChainConfiguration>(acc => false == acc is ICertificateAuthChainConfiguration), It.IsAny<IJwtTokenValidator>()))
            .Throws(new NotSupportedException($"It wasn't a {nameof(ICertificateAuthChainConfiguration)}"));

        mock.Mock<IX509Wrapper>()
            .Setup(x => x.GetStoreCertificates(It.IsAny<string>(), It.IsAny<StoreLocation>()))
            .Returns((string storeName, StoreLocation storeLocation) =>
            {
                return new X509Certificate2Collection(HelperFunctions.GenerateTestCert(1, "CN=" + authCertSubjectName));
            });

        return mock;
    }
}