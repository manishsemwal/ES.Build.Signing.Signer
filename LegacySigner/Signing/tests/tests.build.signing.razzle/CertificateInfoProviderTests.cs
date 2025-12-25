// ----------------------------------------------------------------------------------------
// <copyright file="CertificateInfoProviderTests.cs" company="Microsoft">
//      Copyright (c) Microsoft. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Internal.Windows.Tools.Signing.Razzle.Tests
{
    using System;
    //using System.IO;
    using System.Runtime.Serialization;
    using VisualStudio.TestTools.UnitTesting;
    using Microsoft.Internal.Windows.Tools.Build.Utilities;
    using System.Collections.Generic;
    using Autofac;
    using Autofac.Extras.Moq;
    using Microsoft.Build.Signing;
    using CertificateInfoProvider = Microsoft.Build.Signing.Razzle.CertificateInfoProvider;

    [TestClass]
    [DeploymentItem("TestData\\TestCertificateInfo.xml")]
    [DeploymentItem("TestData\\TestCertificateInfo2.xml")]
    public sealed class CertificateInfoProviderTests
    {
        private const string TestCertificateInfoFileName = "TestCertificateInfo.xml";
        private const string InvalidTestCertificateInfoFileName = "InvalidTestCertificateInfo.xml";
        private const string UpdatedTestCertificateInfoFileName = "UpdatedCertificateInfo.xml";
        private NamedParameter[] FolderParameters;

        private static AutoMock BaseAutoMock;

        [TestInitialize]
        [DeploymentItem("TestData\\TestCertificateInfo.xml")]
        public void TestInitialize()
        {
            BaseAutoMock = AutoMock.GetLoose();
            var updatedCertInfoFolder = new LongDirectoryInfo(Environment.GetEnvironmentVariable("TEMP")).CreateSubdirectory("Certificates");
            var updatedCertInfoFilePath = LongPath.Combine(updatedCertInfoFolder.FullName, UpdatedTestCertificateInfoFileName);
            string testCertInfo = LongPath.Combine(LongDirectory.GetCurrentDirectory(), TestCertificateInfoFileName);
            if (!LongFile.Exists(updatedCertInfoFilePath))
            {
                LongFile.Copy(testCertInfo, updatedCertInfoFilePath, false);
            }
            FolderParameters = new NamedParameter[]
            {
                new NamedParameter("certificateInfoFolder", LongDirectory.GetCurrentDirectory()),
                new NamedParameter("testCertificatesFolder", string.Empty),
                new NamedParameter("updatedCertificateInfoFolder", updatedCertInfoFolder.FullName)
            };
        }

        [TestMethod]
        [ExpectedException(typeof(ArgumentException))]
        public void GetCertificateInfoThrowsWithNullCertificateName()
        {
            CertificateInfoProvider testProvider = BaseAutoMock.Create<CertificateInfoProvider>(FolderParameters);
            testProvider.GetCertificateInfo(null);
        }

        [TestMethod]
        [ExpectedException(typeof(System.IO.FileNotFoundException))]
        public void GetCertificateInfoThrowsWhenCertificateXmlDoesNotExist()
        {
            string xmlFileName = "foo";
            try
            {
                CertificateInfoProvider testProvider = BaseAutoMock.Create<CertificateInfoProvider>(FolderParameters);
                testProvider.GetCertificateInfo(xmlFileName);
            }
            catch (Exception e)
            {
                Assert.IsTrue(e is System.IO.FileNotFoundException, FormattableString.Invariant($"expected FileNotFoundException but got {e.GetType()}"));
                Assert.IsTrue(e.Message.Contains(xmlFileName), FormattableString.Invariant($"expected message to contain {xmlFileName}"));
                throw;
            }
        }

        [TestMethod]
        [ExpectedException(typeof(SerializationException))]
        [DeploymentItem("TestData\\InvalidTestCertificateInfo.xml")]
        public void GetCertificateInfoThrowsOnInvalidXml()
        {
            try
            {
                CertificateInfoProvider testProvider = BaseAutoMock.Create<CertificateInfoProvider>(FolderParameters);
                testProvider.GetCertificateInfo(InvalidTestCertificateInfoFileName);
            }
            catch (Exception e)
            {
                Assert.IsTrue(e is SerializationException, FormattableString.Invariant($"expected SerializationException but got {e.GetType()}"));
                Assert.IsTrue(e.Message.Contains(InvalidTestCertificateInfoFileName), FormattableString.Invariant($"expected message to contain {InvalidTestCertificateInfoFileName}"));
                throw;
            }
        }

        [TestMethod]
        [DeploymentItem("TestData\\TestCertificateInfo.xml")]
        public void GetCertificateInfoLoadsXmlAndSetsFilePath()
        {
            CertificateInfoProvider testProvider = BaseAutoMock.Create<CertificateInfoProvider>(FolderParameters);
            var certInfo = testProvider.GetCertificateInfo(TestCertificateInfoFileName);
            Assert.IsNotNull(certInfo.XMLFilePath);
            Assert.IsTrue(certInfo.XMLFilePath.EndsWith(TestCertificateInfoFileName));
        }

        [TestMethod]
        [DeploymentItem("TestData\\TestCertificateInfo.xml")]
        public void GetCertificateInfoSetsPFXFilePath()
        {
            CertificateInfoProvider testProvider = BaseAutoMock.Create<CertificateInfoProvider>(FolderParameters);
            string pfxFileName = LongPath.ChangeExtension(TestCertificateInfoFileName, ".pfx");
            var certInfo = testProvider.GetCertificateInfo(TestCertificateInfoFileName);
            Assert.IsNotNull(certInfo.TestCertificateDetails.CertificateFilePath);
            Assert.IsTrue(certInfo.TestCertificateDetails.CertificateFilePath.EndsWith(pfxFileName));
        }

        [TestMethod]
        [DeploymentItem("TestData\\TestCertificateInfo.xml")]
        public void GetCertificateInfoDeserializesUpdateMethod()
        {
            CertificateInfoProvider testProvider = BaseAutoMock.Create<CertificateInfoProvider>(FolderParameters);
            CertificateInfo certInfo = testProvider.GetCertificateInfo(TestCertificateInfoFileName);
            Assert.IsTrue(certInfo.TestCertificateDetails.UpdateMethod.Equals(UpdateMethod.Manual));
        }

        [TestMethod]
        [DeploymentItem("TestData\\TestCertificateInfo.xml")]
        public void GetCertificateInfoLoadsUpdatedIfPresent()
        {
            string filePath = LongPath.Combine(FolderParameters[2].Value as string, UpdatedTestCertificateInfoFileName);
            Assert.IsTrue(LongFile.Exists(filePath));

            CertificateInfoProvider testProvider = BaseAutoMock.Create<CertificateInfoProvider>(FolderParameters);
            var certInfo = testProvider.GetCertificateInfo(UpdatedTestCertificateInfoFileName);
            Assert.IsNotNull(certInfo.XMLFilePath);
        }

        [TestMethod]
        [DeploymentItem("TestData\\InvalidTestCertificateInfo.xml")]
        [DeploymentItem("TestData\\TestCertificateInfo.xml")]
        public void GetAllCertificateInfosDoesNotThrowWhenInvalidCertificateInfosArePresent()
        {
            CertificateInfoProvider testProvider = BaseAutoMock.Create<CertificateInfoProvider>(FolderParameters);
            List<CertificateInfo> testList = testProvider.GetAllCertificateInfos();
        }

        [TestMethod]
        [DeploymentItem("TestData\\TestCertificateInfo.xml")]
        [DeploymentItem("TestData\\TestCertificateInfo2.xml")]
        public void GetAllCertificateInfosLoadsValidCertificateInfos()
        {
            CertificateInfoProvider testProvider = BaseAutoMock.Create<CertificateInfoProvider>(FolderParameters);
            List<CertificateInfo> testList = testProvider.GetAllCertificateInfos();
            Assert.IsTrue(testList.Count >= 2);
        }
    }
}