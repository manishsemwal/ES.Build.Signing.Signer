// <copyright file="CertificateConfigHandlerTests.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Certificates.Configuration.Tests;
using Azure.Core;
using Azure.Security.KeyVault.Certificates;
using ESRP.Gateway.Client.Abstractions.Interfaces;
using ESRP.Gateway.Client.Azure;
using ESRP.Gateway.Client.Certificates;
using Microsoft.Extensions.Logging;
using Moq;
using System;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

[TestClass]
public class CertificateConfigHandlerTests
{
    private Mock<ILogger> Logger;
    private Mock<CertificateClient> AkvClient;
    private Mock<IX509Store> CertStore;
    private Mock<TokenCredential> MockAkvToken;
    private CertificateConfigHandler CertHandler;
    private X509Certificate2Collection FakeStoreCerts;

    [TestInitialize]
    public void TestInitialize()
    {
        Logger = new Mock<ILogger>();
        FakeStoreCerts = [];

        // Setup X509Store Mock
        CertStore = new Mock<IX509Store>();
        CertStore.Setup(store => store.Certificates).Returns(FakeStoreCerts);

        // Setup AzureKeyVault Mock
        AkvClient = new Mock<CertificateClient>();

        MockAkvToken = new();
        MockAkvToken.Setup(c => c.GetToken(It.IsAny<TokenRequestContext>(), default)).Returns(new AccessToken("asdf", DateTimeOffset.MaxValue));

        // Setup CertificateHandler
        CertHandler = new CertificateConfigHandler(
            AkvClient.Object, 
            CertStore.Object);
    }

    [TestMethod]
    public void GetCertificateProvider_X509Store_Succeeds()
    {
        // Arrange
        CertificateSourceInfo certInfo = new()
        {
            SubjectName = $"CN={Guid.NewGuid()}",
            StoreLocation = StoreLocation.LocalMachine.ToString(),
            StoreName = "My"
        };
        X509Certificate2 testCert = CertificateRequestHelper.CreateRsaTestCertificate(certInfo.SubjectName);
        FakeStoreCerts.Add(testCert);

        // Act
        IClientCertificateProvider provider = CertHandler.GetCertificateProvider(certInfo, MockAkvToken.Object, Logger.Object);

        // Assert
        Assert.IsNotNull(provider);
        Assert.AreEqual(testCert.Thumbprint, provider.GetCurrentCertificate().Thumbprint);
        Assert.AreEqual(typeof(X509StoreCertificateProvider), provider.GetType());
        CertStore.Verify(store => store.Open(OpenFlags.ReadOnly), Times.Once);
        AkvClient.Verify(c => c.VaultUri, Times.Never);
    }

    [TestMethod]
    public void GetCertificateProvider_AkvSource_Succeeds()
    {
        // Arrange
        CertificateSourceInfo certInfo = new()
        {
            KeyVaultCertName = $"CN={Guid.NewGuid()}",
            KeyVaultUri = "https://test.vault.azure.net/"
        };
        X509Certificate2 testCert = CertificateRequestHelper.CreateRsaTestCertificate(certInfo.KeyVaultCertName);
        
        // Act
        IClientCertificateProvider provider = CertHandler.GetCertificateProvider(certInfo, MockAkvToken.Object, Logger.Object);

        // Assert
        Assert.IsNotNull(provider);
        Assert.AreEqual(typeof(AzureKeyVaultClientCertificateProvider), provider.GetType());
        CertStore.Verify(store => store.Open(OpenFlags.ReadOnly), Times.Never);
        AkvClient.Verify(c => c.VaultUri, Times.Once);
    }

    [TestMethod]
    public void GetCertificateProvider_PreferLocal_Succeeds() 
    {
        // Arrange
        CertificateSourceInfo certInfo = new()
        {
            // Local store cert info
            SubjectName = $"CN={Guid.NewGuid()}",
            StoreLocation = StoreLocation.LocalMachine.ToString(),
            StoreName = "My",

            // AKV cert info
            KeyVaultCertName = $"CN={Guid.NewGuid()}",
            KeyVaultUri = "https://test.vault.azure.net/"
        };

        // Add cert to "local" store
        X509Certificate2 testCert = CertificateRequestHelper.CreateRsaTestCertificate(certInfo.SubjectName);
        FakeStoreCerts.Add(testCert);

        // Act
        IClientCertificateProvider provider = CertHandler.GetCertificateProvider(certInfo, MockAkvToken.Object, Logger.Object);

        // Assert
        Assert.IsNotNull(provider);
        Assert.AreEqual(typeof(X509StoreCertificateProvider), provider.GetType());
        CertStore.Verify(store => store.Open(OpenFlags.ReadOnly), Times.Once);
        AkvClient.Verify(c => c.VaultUri, Times.Never);
    }

    [TestMethod]
    public void GetCertificateProvider_CertMissingFromLocalStore_Fails()
    {
        // Arrange
        CertificateSourceInfo certInfo = new()
        {
            SubjectName = $"CN={Guid.NewGuid()}",
            StoreLocation = StoreLocation.LocalMachine.ToString(),
            StoreName = "My"
        };

        // Act
        CryptographicException e = Assert.ThrowsException<CryptographicException>(() => CertHandler.GetCertificateProvider(certInfo, MockAkvToken.Object, Logger.Object));

        // Assert
        Assert.IsNotNull(e);
        Assert.IsTrue(e.Message.Contains(certInfo.SubjectName), e.ToString());
    }

    [TestMethod]
    public void GetCertificateProvider_InvalidStoreLocation_Fails()
    {
        // Arrange
        CertificateSourceInfo certInfo = new()
        {
            SubjectName = $"CN={Guid.NewGuid()}",
            StoreLocation = "Mauseph Wowseph",
            StoreName = "My"
        };

        // Act
        ArgumentException e = Assert.ThrowsException<ArgumentException>(() => CertHandler.GetCertificateProvider(certInfo, MockAkvToken.Object, Logger.Object));

        // Assert
        Assert.IsNotNull(e);
        Assert.IsTrue(e.Message.Contains(certInfo.StoreLocation), e.ToString());
    }

    [TestMethod]
    public void GetCertificateProvider_InsufficientCertInfo_Fails()
    {
        // Arrange
        CertificateSourceInfo certInfo = new() 
        {
            KeyVaultCertName = "TestCert",
            StoreName = "My"
        };

        // Act
        ArgumentException e = Assert.ThrowsException<ArgumentException>(() => CertHandler.GetCertificateProvider(certInfo, MockAkvToken.Object, Logger.Object));

        // Assert
        Assert.IsNotNull(e);
        Assert.IsTrue(e.Message.Contains("Insufficient information provided to fetch certificate."), e.ToString());
        Assert.IsTrue(e.Message.Contains(certInfo.ToString()), e.ToString());
    }

    [TestMethod]
    public void GetCertificateProvider_NullCertInfo_Fails()
    {
        // Arrange
        CertificateSourceInfo certInfo = null;

        // Act
        ArgumentNullException e = Assert.ThrowsException<ArgumentNullException>(() => CertHandler.GetCertificateProvider(certInfo, MockAkvToken.Object, Logger.Object));

        // Assert
        Assert.IsNotNull(e);
        Assert.IsTrue(e.Message.Contains("certSourceInfo"), e.ToString());
    }
}