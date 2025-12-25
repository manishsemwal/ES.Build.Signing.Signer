// ----------------------------------------------------------------------------------------
// <copyright file="AllowListVerifierTests.cs" company="Microsoft">
//      Copyright (c) Microsoft. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Internal.Windows.Tools.Signing.Razzle.Tests
{
    using System;
    using Microsoft.Build.Common.OsgTools;
    using Microsoft.Build.Signing;
    using VisualStudio.TestTools.UnitTesting;
    using AllowListVerifier = Microsoft.Build.Signing.Razzle.AllowListVerifier;
    using Microsoft.Internal.Windows.Tools.Build.Utilities;
    using System.Diagnostics;
    using Autofac.Extras.Moq;
    using Autofac;

    [TestClass]
    [DeploymentItem("TestData\\TestCertificateInfoWithAllowListArbitaryDepthWildcard.xml")]
    [DeploymentItem("TestData\\TestCertificateInfoWithAllowListWildcard.xml")]
    [DeploymentItem("TestData\\TestCertificateInfoWithAllowListWildcard.xml")]
    public sealed class AllowListVerifierTests
    {
        private const string FakeRootPath = "S:\\testfoo";

        private AutoMock BaseAutoMock { get; set; }

        [TestInitialize]
        public void TestInitialize()
        {
            BaseAutoMock = AutoMock.GetLoose();
        }

        [TestMethod]
        public void ConstructorDefaultsBinaryRootToEmptyOnNull()
        {
            AllowListVerifier testVerifier = BaseAutoMock.Create<AllowListVerifier>(new TypedParameter(typeof(string), null));
            Assert.IsTrue(testVerifier.BinaryRoot.Equals(string.Empty), "Constructor did not initialize binary root to empty.");
        }

        [TestMethod]
        [DeploymentItem("TestData\\TestCertificateInfo2.xml")]
        public void VerifyAllowListReturnsTrueWhenAllowListNull()
        {
            // The serialized XML has no FileAllowList, so FileAllowList will be null.
            CertificateInfo certificateInfo = TestUtilities.DeserializeCertificateInfoXml("TestCertificateInfo2.xml");
            AllowListVerifier testVerifier = BaseAutoMock.Create<AllowListVerifier>(new TypedParameter(typeof(string), FakeRootPath));
            Assert.IsTrue(testVerifier.VerifyAllowList(certificateInfo, new[] { "foo.exe" }, false), "VerifyAllowList did not return true when white list is null.");
        }

        [TestMethod]
        public void VerifyAllowListWithWildCard()
        {
            CertificateInfo certificateInfo = TestUtilities.DeserializeCertificateInfoXml("TestCertificateInfoWithAllowListWildcard.xml");
            AllowListVerifier testVerifier = BaseAutoMock.Create<AllowListVerifier>(new TypedParameter(typeof(string), FakeRootPath));
            Assert.IsTrue(testVerifier.VerifyAllowList(certificateInfo, new[] { "foo.exe", "bar.exe" }, false), "VerifyAllowList did not return true when *.exe is used.");
            Assert.IsFalse(testVerifier.VerifyAllowList(certificateInfo, new[] { "foo.exe", "bar.txt" }, false), "VerifyAllowList did not return false when *.exe is used and bar.txt is added to the allow list.");
        }

        [TestMethod]
        public void VerifyAllowListWithDirWildCard()
        {
            CertificateInfo certificateInfo = TestUtilities.DeserializeCertificateInfoXml("TestCertificateInfoWithAllowListWildcard.xml");
            AllowListVerifier testVerifier = BaseAutoMock.Create<AllowListVerifier>(new TypedParameter(typeof(string), FakeRootPath));
            Assert.IsTrue(testVerifier.VerifyAllowList(certificateInfo, new[] { "fake/x86/foo.exe", "fake/amd64/foo.exe" }, false), "VerifyAllowList did not return true when fake/*/foo.exe is used.");
            Assert.IsFalse(testVerifier.VerifyAllowList(certificateInfo, new[] { "fake/x86/foo.exe", "fake/amd64/dir/foo.exe" }, false), "VerifyAllowList did not return false when fake/*/foo.exe is used and fake/amd64/dir/foo.exe is added to the allow list.");
        }

        [TestMethod]
        public void VerifyAllowListArbitaryDepthWildCard()
        {
            CertificateInfo certificateInfo = TestUtilities.DeserializeCertificateInfoXml("TestCertificateInfoWithAllowListArbitaryDepthWildcard.xml");
            AllowListVerifier testVerifier = BaseAutoMock.Create<AllowListVerifier>(new TypedParameter(typeof(string), FakeRootPath));
            Assert.IsTrue(testVerifier.VerifyAllowList(certificateInfo, new[] { "fake/x86/foo.exe", "fake/amd64/dir/foo.exe" }, false), "VerifyAllowList did not return true when fake fake/**/foo.exe is used.");
            Assert.IsFalse(testVerifier.VerifyAllowList(certificateInfo, new[] { "fake/x86/foo.exe", "fake/amd64/dir/bar.exe" }, false), "VerifyAllowList did not return false when fake/**/foo.exe is used and fake/amd64/dir/bar.exe is added to the allow list.");
        }

        [TestMethod]
        public void VerifyAllowListFileReturnsTrueWhenAllowListEmpty()
        {
            CertificateInfo certificateInfo = new CertificateInfo();
            AllowListVerifier testVerifier = BaseAutoMock.Create<AllowListVerifier>(new TypedParameter(typeof(string), FakeRootPath));
            Assert.IsTrue(testVerifier.VerifyAllowList(certificateInfo, new[] { "foo.exe" }, false), "VerifyAllowList did not return true when no files in white list.");
        }

        [TestMethod]
        public void VerifyAllowListFileReturnsTrueWhenFileInAllowList()
        {
            const string File = "foo.exe";
            CertificateInfo certificateInfo = new CertificateInfo();
            certificateInfo.FileAllowList.Add(new AllowListFile(File));
            AllowListVerifier testVerifier = BaseAutoMock.Create<AllowListVerifier>(new TypedParameter(typeof(string), FakeRootPath));
            Assert.IsTrue(testVerifier.VerifyAllowList(certificateInfo, new[] { File }, false), "VerifyAllowList did not return true when file was in white list.");
        }

        [TestMethod]
        public void VerifyAllowListFileReturnsFalseWhenFileNotInAllowList()
        {
            CertificateInfo certificateInfo = new CertificateInfo();
            certificateInfo.FileAllowList.Add(new AllowListFile("foo.exe"));
            AllowListVerifier testVerifier = BaseAutoMock.Create<AllowListVerifier>(new TypedParameter(typeof(string), FakeRootPath));
            Assert.IsFalse(testVerifier.VerifyAllowList(certificateInfo, new[] { "bar.exe" }, false), "VerifyAllowList did not return false when file was not in white list.");
        }

        [TestMethod]
        public void VerifyAllowListFileReturnsTrueWhenFileInAllowListWithMultipleEntries()
        {
            const string File = "foo.exe";
            CertificateInfo certificateInfo = new CertificateInfo();
            certificateInfo.FileAllowList.Add(new AllowListFile(File));
            certificateInfo.FileAllowList.Add(new AllowListFile("bar.exe"));
            AllowListVerifier testVerifier = BaseAutoMock.Create<AllowListVerifier>(new TypedParameter(typeof(string), FakeRootPath));
            Assert.IsTrue(testVerifier.VerifyAllowList(certificateInfo, new[] { File }, false), "VerifyAllowList did not return true when file was in white list.");
        }

        [TestMethod]
        public void VerifyAllowListFileReturnsFalseWhenFileNotInAllowListWithMultipleEntries()
        {
            CertificateInfo certificateInfo = new CertificateInfo();
            certificateInfo.FileAllowList.Add(new AllowListFile("foo.exe"));
            certificateInfo.FileAllowList.Add(new AllowListFile("foobar.exe"));
            AllowListVerifier testVerifier = BaseAutoMock.Create<AllowListVerifier>(new TypedParameter(typeof(string), FakeRootPath));
            Assert.IsFalse(testVerifier.VerifyAllowList(certificateInfo, new[] { "bar.exe" }, false), "VerifyAllowList did not return false when file was not in white list.");
        }

        [TestMethod]
        public void VerifyAllowListTrimsBinaryRootForFile()
        {
            const string File = "foo.exe";
            CertificateInfo certificateInfo = new CertificateInfo();
            certificateInfo.FileAllowList.Add(new AllowListFile(File));
            AllowListVerifier testVerifier = BaseAutoMock.Create<AllowListVerifier>(new TypedParameter(typeof(string), FakeRootPath));
            Assert.IsTrue(testVerifier.VerifyAllowList(certificateInfo, new[] { LongPath.Combine(FakeRootPath, File) }, false), "VerifyAllowList did not return true when file was in white list with binary root path.");
        }

        [TestMethod]
        public void VerifyAllowListTrimsInstrumentationPrefixForFile()
        {
            const string File = "foo.exe";
            CertificateInfo certificateInfo = new CertificateInfo();
            certificateInfo.FileAllowList.Add(new AllowListFile(File));
            AllowListVerifier testVerifier = BaseAutoMock.Create<AllowListVerifier>(new TypedParameter(typeof(string), FakeRootPath));
            Assert.IsTrue(testVerifier.VerifyAllowList(certificateInfo, new[] { LongPath.Combine("nopogo", File) }, false), "VerifyAllowList did not return true when file was in white list with an instrumentation prefix.");
        }

        [TestMethod]
        public void VerifyAllowListTrimsBinaryRootAndInstrumentationPrefixForFile()
        {
            const string File = "foo.exe";
            CertificateInfo certificateInfo = new CertificateInfo();
            certificateInfo.FileAllowList.Add(new AllowListFile(File));
            AllowListVerifier testVerifier = BaseAutoMock.Create<AllowListVerifier>(new TypedParameter(typeof(string), FakeRootPath));
            Assert.IsTrue(testVerifier.VerifyAllowList(certificateInfo, new[] { LongPath.Combine(FakeRootPath, "nopogo", File) }, false), "VerifyAllowList did not return true when file was in white list with binary root path and instrumentation prefix.");
        }

        [TestMethod]
        public void VerifyAllowListFileReturnsTrueForTempFileAndRandomGuidWhenFileInAllowList()
        {
            string tmp = Environment.GetEnvironmentVariable("TEMP");
            const string File = "foo.exe";
            string fullPath = LongPath.Combine(tmp, Guid.NewGuid().ToString(), File);
            CertificateInfo certificateInfo = new CertificateInfo();
            certificateInfo.FileAllowList.Add(new AllowListFile(File));
            AllowListVerifier testVerifier = BaseAutoMock.Create<AllowListVerifier>(new TypedParameter(typeof(string), tmp));
            Assert.IsTrue(testVerifier.VerifyAllowList(certificateInfo, new[] { fullPath }, false), "VerifyAllowList did not return true when a file was in white list and it's root included a random GUID.");
        }
    }
}
