namespace Microsoft.Internal.Windows.Tools.Signing.Tests
{
    using System.Linq;
    using System.Collections.Generic;
    using Microsoft.Build.Common.OsgTools;
    using Microsoft.Build.Signing;
    using VisualStudio.TestTools.UnitTesting;
    using Microsoft.Internal.Windows.Tools.Build.Utilities;
    using System.Security.Cryptography.X509Certificates;
    using System;
    using Autofac.Extras.Moq;
    using Moq;

    [TestClass]
    [DeploymentItem("TestData\\TestCertificate2030Expiration.cer")]
    [DeploymentItem("TestData\\TestCertificate2040Expiration.cer")]
    public sealed class OfficialBuildBootstrapFunctionsTests
    {
        const string TestCert2030FileName = "TestCertificate2030Expiration.cer";
        const string TestCert2040FileName = "TestCertificate2040Expiration.cer";
        static X509Certificate2 TestCert2030 => new X509Certificate2(TestCert2030FileName);
        static X509Certificate2 TestCert2040 => new X509Certificate2(TestCert2040FileName);

        public List<LoadedCertificateInfo> TestLoadedCertInfoListWithOneEntry()
        {
            return new List<LoadedCertificateInfo>
            {
                new LoadedCertificateInfo
                {
                    CertificatePath = TestCert2030FileName,
                    Password = "",
                    Thumbprint = TestCert2030.Thumbprint,
                    StoreName = (StoreName)1,
                    StoreLocation = (StoreLocation)1
                }
            };
        }

        private static AutoMock DefaultAutoMock;

        [TestInitialize]
        public void TestInitialize()
        {
            DefaultAutoMock = AutoMock.GetLoose();
        }

        private X509Certificate2Collection TestCertificateCollection()
        {
            return new X509Certificate2Collection(new X509Certificate2[] { TestCert2030, TestCert2040 });
        }

        [TestMethod]
        public void GetTestCertificateDictionaryRemovesCertificateInfosWithoutThumbprints()
        {
            List<LoadedCertificateInfo> testList = new List<LoadedCertificateInfo>(TestLoadedCertInfoListWithOneEntry());
            testList[0].Thumbprint = null;

            DefaultAutoMock.Mock<ILoadedCertificateInfoProvider>().
                Setup(x => x.GetLoadedCertificateInfosForTestCertificates()).
                Returns(testList);

            OfficialBuildBootstrapFunctions functions = DefaultAutoMock.Create<OfficialBuildBootstrapFunctions>();
            Assert.AreEqual(0, functions.GetTestCertificateDictionary().Values.Count);
        }

        [TestMethod]
        public void GetCertificateDictionaryUsingCertInfosDoesntGetCollectionsForStoresItDoesntUse()
        {
            StoreName testName = (StoreName)1;
            StoreLocation testLocation = (StoreLocation)1;
            List<LoadedCertificateInfo> testList = TestLoadedCertInfoListWithOneEntry();
            testList[0].StoreName = testName;
            testList[0].StoreLocation = testLocation;

            // Since the Automock is set to strict, if this mock is not called with the right parameters, it will throw
            DefaultAutoMock.Mock<ICertificateFileAndStoreWrapper>().
                Setup(x => x.GetCertificateCollectionFromStore(
                    It.Is((string y) => y.Equals(testName.ToString())),
                    It.Is((StoreLocation y) => y.Equals(testLocation)))).
                Returns(new X509Certificate2Collection());

            OfficialBuildBootstrapFunctions functions = DefaultAutoMock.Create<OfficialBuildBootstrapFunctions>();
            functions.GetCertificateDictionaryUsingCertInfos(testList);
        }

        [TestMethod]
        public void GetCertificateDictionaryUsingCertInfosReturnsValidCertificatesForCertificatesItCanFind()
        {
            DefaultAutoMock.Mock<ICertificateFileAndStoreWrapper>().
                    Setup(x => x.GetCertificateCollectionFromStore(It.IsAny<string>(), It.IsAny<StoreLocation>())).
                    Returns(TestCertificateCollection());

            OfficialBuildBootstrapFunctions functions = DefaultAutoMock.Create<OfficialBuildBootstrapFunctions>();
            var returnValue = functions.GetCertificateDictionaryUsingCertInfos(TestLoadedCertInfoListWithOneEntry());

            // Check the certs for validity
            Assert.AreNotEqual(0, returnValue.Values.Count);
            foreach (X509Certificate2Collection certColl in returnValue.Values)
            {
                foreach (X509Certificate2 cert in certColl)
                {
                    Assert.AreNotEqual(IntPtr.Zero, cert.Handle);
                }
            }
        }
    }
}