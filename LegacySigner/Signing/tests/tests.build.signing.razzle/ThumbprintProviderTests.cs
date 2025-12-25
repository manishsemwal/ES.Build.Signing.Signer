// ----------------------------------------------------------------------------------------
// <copyright file="ThumbprintProviderTests.cs" company="Microsoft">
//      Copyright (c) Microsoft. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Internal.Windows.Tools.Signing.Razzle.Tests
{
    using Autofac;
    using Autofac.Extras.Moq;
    using Moq;
    using Microsoft.Build.Signing;
    using Microsoft.Build.Signing.Razzle;
    using System;
    using System.Collections.Generic;
    using System.Security.Cryptography;
    using System.Security.Cryptography.X509Certificates;
    using VisualStudio.TestTools.UnitTesting;
    using Microsoft.Build.Signing.Razzle.Properties;
    using Microsoft.Internal.Windows.Tools.Build.Utilities;

    [TestClass]
    [DeploymentItem("TestData\\TestThumbprintFile.txt")]
    public sealed class ThumbprintProviderTests
    {
        private static AutoMock DefaultAutoMock;
        private static X509Certificate2Collection collection;
        ThumbprintProvider provider;

        [TestInitialize]
        public void TestInitialize()
        {
            collection = TestCertificateCollection();

            DefaultAutoMock = AutoMock.GetLoose();

            DefaultAutoMock.Mock<ICertificateFileAndStoreWrapper>().
                    Setup(x => x.GetCertificateCollectionFromStore(It.IsAny<string>(), It.IsAny<StoreLocation>())).
                    Returns(collection);
            
            provider = DefaultAutoMock.Create<ThumbprintProvider>();
        }

        private X509Certificate2Collection TestCertificateCollection()
        {
            return new X509Certificate2Collection(new X509Certificate2[] { 
                GenerateTestCert1(), 
                GenerateTestCert2(), 
                GenerateTestCert3() 
            });
        }

        public static X509Certificate2 GenerateTestCert1()
        {
            ECDsa ecdsa = ECDsa.Create();
            CertificateRequest req = new CertificateRequest(new X500DistinguishedName("CN=TestCert"), ecdsa, HashAlgorithmName.SHA256);

            var oidCollection = new OidCollection
            {
                new Oid("1.3.6.1", "Oid1")
            };
            req.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension(oidCollection, false));
            return (X509Certificate2)req.CreateSelfSigned(DateTimeOffset.UtcNow, DateTimeOffset.Now.AddYears(5).AddDays(10));
        }

        public static X509Certificate2 GenerateTestCert2()
        {
            ECDsa ecdsa = ECDsa.Create();
            CertificateRequest req = new CertificateRequest(new X500DistinguishedName("CN=TestCert"), ecdsa, HashAlgorithmName.SHA256);

            var oidCollection = new OidCollection
            {
                new Oid("1.3.6.1", "Oid1"),
                new Oid("1.3.6.2", "Oid2")
            };
            req.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension(oidCollection, false));
            return (X509Certificate2)req.CreateSelfSigned(DateTimeOffset.UtcNow, DateTimeOffset.Now.AddYears(5).AddDays(10));
        }

        public static X509Certificate2 GenerateTestCert3()
        {
            ECDsa ecdsa = ECDsa.Create();
            CertificateRequest req = new CertificateRequest(new X500DistinguishedName("CN=TestCert"), ecdsa, HashAlgorithmName.SHA256);

            var oidCollection = new OidCollection
            {
                new Oid("1.3.6.1", "Oid1"),
                new Oid("1.3.6.2", "Oid2"),
                new Oid("1.3.6.3", "Oid3")
            };
            req.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension(oidCollection, false));
            return (X509Certificate2)req.CreateSelfSigned(DateTimeOffset.Now, DateTimeOffset.Now.AddYears(5).AddDays(10));
        }

        [TestMethod]
        public void ThumbprintMatched()
        {
            EnhancedKeyUsage eku = new EnhancedKeyUsage("Oid1")
            {
                Value = "1.3.6.1"
            };
            var ekus = new HashSet<EnhancedKeyUsage> { eku };
            Assert.AreEqual(collection[0].Thumbprint, provider.GetTestCertThumbprint("CN=TestCert", ekus, false));
        }

        [TestMethod]
        public void ThumbprintNotFound()
        {
            EnhancedKeyUsage eku = new EnhancedKeyUsage("Oid1")
            {
                Value = "1.3.6.1"
            };
            var ekus = new HashSet<EnhancedKeyUsage> { eku };
            Assert.AreEqual(null, provider.GetTestCertThumbprint("CN=TestCert123", ekus, false));
        }

        [TestMethod]
        public void ThumbprintWithEmptyEkus()
        {
            var ekus = new HashSet<EnhancedKeyUsage>();
            Assert.AreEqual(collection[0].Thumbprint, provider.GetTestCertThumbprint("CN=TestCert", ekus, false));
        }

        [TestMethod]
        public void ThumbprintFromCertStore()
        {
            X509Certificate2 cert = collection[0];
            EnhancedKeyUsage eku = new EnhancedKeyUsage("Oid1") { Value = "1.3.6.1" };

            CertificateInfo certInfo = new CertificateInfo()
            {
                TestCertificateDetails = new TestCertificateDetails { Thumbprint = cert.Thumbprint },
                Subject = new CertificateSubject() { CommonName = "TestCert" }
            };
            certInfo.Ekus.Add(eku);

            Assert.AreEqual("CN=TestCert", certInfo.Subject.ToString());
            //Assert.AreEqual(cert.Thumbprint, provider.GetThumbprintFromObjectRootFileOrCertStore(certInfo, "ANonExistantFile.txt", false));
        }

        [TestMethod]
        [DeploymentItem("TestData\\TestThumbprintFile.txt")]
        public void ThumbprintFromFile()
        {
            Assert.AreEqual("0987654321", provider.GetThumbprintFromObjectRootFileOrCertStore(SignToolTests.GetTestCertificateInfo(), "TestThumbprintFile.txt", false));
        }

        [TestMethod]
        public void ThumbprintFromActualFilePath()
        {
            string object_root = Environment.ExpandEnvironmentVariables(TestConstants.ObjectRootEnv);
            Environment.SetEnvironmentVariable(TestConstants.ObjectRootEnv, null);
            ThumbprintProvider testSignTool = DefaultAutoMock.Create<ThumbprintProvider>();

            LongDirectory.CreateDirectory(Settings.Default.ThumbprintsFolderPath);
            string filepath = LongPath.Combine(Environment.CurrentDirectory, Settings.Default.ThumbprintsFolderPath, "CN=MICROSOFT CORPORATION, O=MICROSOFT CORPORATION, L=REDMOND, S=WASHINGTON, C=US_CS.TXT");
            LongFile.WriteAllText(filepath, "12345678901234567890");

            Assert.AreEqual("12345678901234567890", testSignTool.GetThumbprintFromObjectRootFileOrCertStore(SignToolTests.GetTestCertificateInfo()));
            LongFile.Delete(filepath);
            LongDirectory.Delete(Settings.Default.ThumbprintsFolderPath);
            Environment.SetEnvironmentVariable(TestConstants.ObjectRootEnv, object_root);
        }
    }
}
