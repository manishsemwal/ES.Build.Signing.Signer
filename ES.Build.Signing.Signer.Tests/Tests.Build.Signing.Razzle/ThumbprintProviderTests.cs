// <copyright file="ThumbprintProviderTests.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Signer.Tests;

using System.Security.Cryptography;
using ES.Build.Signing.SignCertInstaller.Library.Types;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Newtonsoft.Json;

[TestClass]
public sealed class ThumbprintProviderTests : TestBase
{
    private static AutoMock? DefaultAutoMock;
    private static X509Certificate2Collection? Collection;
    private static ThumbprintProvider? Provider;

    [TestInitialize]
    public override void TestInitialize()
    {
        base.TestInitialize();

        Collection = TestCertificateCollection();

        DefaultAutoMock = AutoMock.GetLoose();

        DefaultAutoMock.Mock<ICertificateFileAndStoreWrapper>().
                Setup(x => x.GetCertificateCollectionFromStore(It.IsAny<string>(), It.IsAny<StoreLocation>())).
                Returns(Collection);

        Provider = DefaultAutoMock.Create<ThumbprintProvider>();
    }

    public static X509Certificate2 GenerateTestCert1()
    {
        ECDsa ecdsa = ECDsa.Create();
        CertificateRequest req = new(new X500DistinguishedName("CN=TestCert"), ecdsa, HashAlgorithmName.SHA256);

        var oidCollection = new OidCollection
        {
            new Oid("1.3.6.1", "Oid1")
        };
        req.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension(oidCollection, false));
        X509Certificate2 cert = req.CreateSelfSigned(DateTimeOffset.UtcNow, DateTimeOffset.Now.AddYears(5).AddDays(10));
        cert.FriendlyName = "TestCert-CIC";

        return cert;
    }

    public static X509Certificate2 GenerateTestCert2()
    {
        ECDsa ecdsa = ECDsa.Create();
        CertificateRequest req = new(new X500DistinguishedName("CN=TestCert"), ecdsa, HashAlgorithmName.SHA256);

        var oidCollection = new OidCollection
        {
            new Oid("1.3.6.1", "Oid1"),
            new Oid("1.3.6.2", "Oid2")
        };
        req.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension(oidCollection, false));
        X509Certificate2 cert = req.CreateSelfSigned(DateTimeOffset.UtcNow, DateTimeOffset.Now.AddYears(5).AddDays(10));
        cert.FriendlyName = "TestCert-CIC";

        return cert;
    }

    public static X509Certificate2 GenerateTestCert3()
    {
        ECDsa ecdsa = ECDsa.Create();
        CertificateRequest req = new(new X500DistinguishedName("CN=TestCert"), ecdsa, HashAlgorithmName.SHA256);

        var oidCollection = new OidCollection
        {
            new Oid("1.3.6.1", "Oid1"),
            new Oid("1.3.6.2", "Oid2"),
            new Oid("1.3.6.3", "Oid3")
        };
        req.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension(oidCollection, false));
        X509Certificate2 cert = req.CreateSelfSigned(DateTimeOffset.UtcNow, DateTimeOffset.Now.AddYears(5).AddDays(10));
        cert.FriendlyName = "TestCert-CIC";

        return cert;
    }

    [TestMethod]
    public void ThumbprintMatched()
    {
        const string certName = "TestCert";

        X509Certificate2 certificate = Collection![0];
        EnhancedKeyUsage eku = new()
        {
            Type = "Oid1",
            Value = "1.3.6.1"
        };

        CertificateInfo certInfo = new()
        {
            FilePath = @$"d:\os\temp\Scenarios\{certName}.xml",
            IsValid = false,
            TestCertificateDetails = new TestCertificateDetails(),
            Subject = new CertificateSubject() { CommonName = certName },
        };
        certInfo.Ekus.Add(eku);

        // 1. Test getting from cert store
        Variables.ThumbprintsFolderPath = Path.Combine(TestContext!.TestRunDirectory, "ThumbprintsFolderPath");
        string? actualThumbprint = Provider!.GetTestCertThumbprint(certInfo);
        Assert.AreEqual(certificate.Thumbprint, actualThumbprint);

        // 2. Test getting from in memory cache
        Collection.Clear();
        actualThumbprint = Provider.GetTestCertThumbprint(certInfo);
        Assert.AreEqual(certificate.Thumbprint, actualThumbprint);
    }

    [TestMethod]
    public void OnlyLatestVersionedTokensAreConsideredForThumbprintFileCreation()
    {
        Variables.LastUpdateTokenDirectory = Path.Combine(TestContext!.TestRunDirectory, "tokens");
        Variables.ThumbprintsFolderPath = Path.Combine(TestContext!.TestRunDirectory, "thumbprints");

        Directory.CreateDirectory(Variables.LastUpdateTokenDirectory);

        CreateTokenFile(Path.Combine(Variables.LastUpdateTokenDirectory, "NewToken.token"), LastUpdateToken.CurrentVersion, "NewThumbprint");
        CreateTokenFile(Path.Combine(Variables.LastUpdateTokenDirectory, "OldToken.token"), "0.1", "OldThumbprint");

        CertificateInfo certificateInfo = new()
        {
            FilePath = @"SomeRandomPath\CertName.xml"
        };

        ThumbprintProvider thumbprintProvider = new(new SignCertificateFileAndStoreWrapper());

        thumbprintProvider.WriteToLastUpdateTokenDiskCache(certificateInfo);

        Assert.IsTrue(File.Exists(@$"{Variables.ThumbprintsFolderPath}\CertName-ES_Test-NewThumbprint"), "The thumbprint for latest token is not created");
        Assert.IsFalse(File.Exists(@$"{Variables.ThumbprintsFolderPath}\CertName-ES_Test-OldThumbprint"), "The thumbprint for old token is created");
    }

    [TestMethod]
    public void GetTestCertThumbprintFromCertStore_WhenCollectionFromStoreIsNullOrEmpty()
    {
        DefaultAutoMock!.Mock<ICertificateFileAndStoreWrapper>().
                Setup(x => x.GetCertificateCollectionFromStore(It.IsAny<string>(), It.IsAny<StoreLocation>())).
                Returns(() => null);

        CertificateInfo certInfo = new() { FilePath = "TestCert" };
        Assert.IsNull(Provider!.GetTestCertThumbprintFromCertStore(certInfo));

        DefaultAutoMock.Mock<ICertificateFileAndStoreWrapper>().
                Setup(x => x.GetCertificateCollectionFromStore(It.IsAny<string>(), It.IsAny<StoreLocation>())).
                Returns(() => []);
        Assert.IsNull(Provider.GetTestCertThumbprintFromCertStore(certInfo));
    }

    private static X509Certificate2Collection TestCertificateCollection()
    {
        return new X509Certificate2Collection(new X509Certificate2[] {
            GenerateTestCert1(),
            GenerateTestCert2(),
            GenerateTestCert3()
        });
    }

    [TestMethod]
    public void GetTestCertThumbprintFallsBackToAlternateStore()
    {
        AutoMock testMock = AutoMock.GetLoose();

        testMock.Mock<ICertificateFileAndStoreWrapper>().   // Pretend the ES_Test store is empty and certs are in My
            Setup(x => x.GetCertificateCollectionFromStore(It.Is<string>(s => s == CertStoreNames.Test), It.IsAny<StoreLocation>())).
            Returns((X509Certificate2Collection?)null);
        testMock.Mock<ICertificateFileAndStoreWrapper>().
            Setup(x => x.GetCertificateCollectionFromStore(It.Is<string>(s => s == CertStoreNames.My), It.IsAny<StoreLocation>())).
            Returns(Collection);

        ThumbprintProvider provider = testMock.Create<ThumbprintProvider>();

        CertificateInfo certInfo = new()
        {
            FilePath = "TestCert",
            IsValid = false,
            TestCertificateDetails = new TestCertificateDetails(),
            Subject = new CertificateSubject() { CommonName = "TestCert"},
        };

        // We can't mock static types, so we need to temporarily change the store name value
        string? oldStoreName = Variables.TestCertificatesStoreName;
        Variables.TestCertificatesStoreName = CertStoreNames.Test;  // TODO: We may need to use a lock here if more tests touch this variable

        try
        {
            // Check each overload
            Assert.IsNull(provider.GetTestCertThumbprintFromCertStore(certInfo, CertStoreNames.Test));
            Assert.IsNotNull(provider.GetTestCertThumbprintFromCertStore(certInfo, CertStoreNames.My));
            Assert.IsNotNull(provider.GetTestCertThumbprintFromCertStore(certInfo));    // Should fall back to My
            Assert.IsNotNull(provider.GetTestCertThumbprintFromCertStore(certInfo, Collection, null, out string? testStoreName));
            Assert.AreEqual(CertStoreNames.Test, testStoreName);
            Assert.IsNotNull(provider.GetTestCertThumbprintFromCertStore(certInfo, null, Collection, out string? myStoreName));
            Assert.AreEqual(CertStoreNames.My, myStoreName);
            Assert.IsNotNull(provider.GetTestCertThumbprintFromCertStore(certInfo, null, null, out string? nullStoreName));
            Assert.AreEqual(CertStoreNames.My, nullStoreName);
        }
        finally
        {
            Variables.TestCertificatesStoreName = oldStoreName;
        }
    }

    private static void CreateTokenFile(string tokenPath, string version, string thumbprint)
    {
        LastUpdateToken token = new()
        {
            Version = version,
            InstallTime = DateTimeOffset.Now,
            SetName = "Test",
            SetType = CertificateSetType.Test,
            LastUpdateUri = "",
            StoreName = CertStoreNames.Test,
            StoreLocation = StoreLocation.CurrentUser,
            CertNameThumbprints = new Dictionary<string, string> { { "CertName", thumbprint } }
        };
        string tokenContents = JsonConvert.SerializeObject(token);
        File.WriteAllText(tokenPath, tokenContents);
    }
}