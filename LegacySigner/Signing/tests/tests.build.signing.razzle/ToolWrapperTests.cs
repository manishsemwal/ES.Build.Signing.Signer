// ----------------------------------------------------------------------------------------
// <copyright file="ToolWrapperTests.cs" company="Microsoft">
//      Copyright (c) Microsoft. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Internal.Windows.Tools.Signing.Razzle.Tests
{
    using Autofac;
    using Autofac.Extras.Moq;
    using Microsoft.Build.Signing;
    using Microsoft.Build.Signing.Razzle;
    using Microsoft.Build.Signing.Razzle.Properties;
    using Microsoft.Internal.Windows.Tools.Build.Utilities;
    using Microsoft.VisualStudio.TestTools.UnitTesting;
    using Moq;
    using System;
    //using System.IO; Use Long versions of Path, Directory, and File
    using System.Collections.Generic;
    using System.Security.Cryptography.X509Certificates;

    [TestClass]
    [DeploymentItem("TestData\\LongPathExample.txt")]
    [DeploymentItem("TestData\\TestCertificate2030Expiration.cer")]
    //[DeploymentItem("TestData\\UserKeyPair.pfx")]

    public sealed class ToolWrapperTests
    {
        private const int FilesCount = 10; // Random number to ensure threading works.

        private static readonly List<SignInfo> TestSignInfos = new List<SignInfo>();

        private static readonly List<SignInfo> LongPathTestSignInfos = new List<SignInfo>();

        private const string TestBinaryFileIdHash = "testBinaryFileIdHash";

        private static string NtTreeTempFolder { get; set; }

        private static X509Certificate2 TestCert { get; set; }

        [ClassInitialize]
        public static void ClassInitialize(TestContext context)
        {
            // Make a temp folders
            NtTreeTempFolder = LongPath.GetFullPath(LongPath.Combine(context.TestRunDirectory, TestConstants.NtTreeEnv));
            LongDirectory.CreateDirectory(NtTreeTempFolder);

            // Point _NTTREE at the test temp folder so that SignInfo creation doesn't fail
            Environment.SetEnvironmentVariable(TestConstants.NtTreeEnv, NtTreeTempFolder);

            // Create temp files for signing.
            for (var i = 0; i <= FilesCount; i++)
            {
                var tempFile = LongPath.Combine(NtTreeTempFolder, LongPath.GetTempFileName());
                LongFile.WriteAllText(tempFile, "SignToolTests file.");
                TestSignInfos.Add(new SignInfo(tempFile));
            }

            // Create temp files on longpaths for signing
            var longDirectoryPath = LongFile.ReadAllLines(@"LongPathExample.txt")[0];
            longDirectoryPath = LongPath.Combine(NtTreeTempFolder, longDirectoryPath);
            for (var i = 0; i <= FilesCount; i++)
            {
                var tempFile = LongPath.Combine(longDirectoryPath, LongPath.GetTempFileName());
                LongFile.WriteAllText(tempFile, "SignToolTests file.");
                LongPathTestSignInfos.Add(new SignInfo(tempFile));
            }

            // Create a temp cert
            TestCert = new X509Certificate2(LongFile.ReadAllBytes("TestCertificate2030Expiration.cer"));
            string s = TestCert == null ? "TestCert could not be loaded." : "TestCert thumbprint is " + TestCert?.Thumbprint;
            Console.WriteLine(s);
        }

        [ClassCleanup]
        public static void ClassCleanup()
        {
            if (LongDirectory.Exists(NtTreeTempFolder))
            {
                LongDirectory.Delete(NtTreeTempFolder, true);
            }

            Environment.SetEnvironmentVariable(TestConstants.NtTreeEnv, string.Empty);

            TestCert.Dispose();
        }

        private ScenarioHandle TestHandle(HashType hash, ICollection<string> signedAttributes = null,  string tool = null)
        {
            ScenarioHandle handle = TestHandle(tool);
            handle.Scenario.Hash = hash;
            handle.Scenario.SignedAttributes = signedAttributes;
            return handle;
        }

        private ScenarioHandle TestHandle(string tool = null)
        {
            ScenarioDescription scenarioDescription = new ScenarioDescription("TestScenario");

            Scenario testScenario = new Scenario
            {
                Name = "TestScenario",
                EkuType = "cs",
                Algorithm = AlgorithmType.Sha2,
                Hash = HashType.File,
                SigningTool = tool
            };
            ScenarioHandle handle = new ScenarioHandle(testScenario)
            {
                TimeStamp = false,
                Architecture = "any",
                CertificateRoot = "product"
            };
            if ((scenarioDescription != null) && (scenarioDescription.SigningType.HasValue))
            {
                handle.SigningType = scenarioDescription.SigningType.Value;
            }

            handle.PrsId = new PrsId { Id = 1, Policy = "testgenerated" };

            handle.CertificateInfos.Add(TestConstants.TestCertificateInfo());
            handle.CertificateInfos.Add(TestConstants.TestCertificateInfo2());

            return handle;
        }

        private static AutoMock BaseAutoMock;

        [TestInitialize]
        public void TestInitialize()
        {
            BaseAutoMock = DefaultAutoMock();

            // Environment variables may be set and changed as part of the tests, ensure that they can be restored to their original values.
            Environment.SetEnvironmentVariable(TestConstants.FlightSign, null);
        }

        private AutoMock DefaultAutoMock()
        {
            AutoMock mock = AutoMock.GetLoose();
            mock.Mock<IProcessExecutor>().
                Setup(x => x.Execute(It.IsAny<Action<string>>(), It.IsAny<string>(), It.IsAny<string>())).
                Returns((Action<string> x, string command, string arguments) => new ProcessResult(command, arguments, 0, new ProcessOutput()));
            mock.Mock<IFlightIDMappingProvider>().
                Setup(x => x.GetName(It.IsAny<long>())).
                Returns("foo");
            mock.Mock<IFlightIDMappingProvider>().
                Setup(x => x.GetFile(It.IsAny<long>())).
                Returns("TestCert.p7b");
            mock.Mock<ISigningTelemetry>().
                Setup(x => x.WriteThumbprintMismatchTelemetry(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>())).
                Verifiable();

            return mock;
        }

        [TestMethod]
        public void UseVsixSignToolWhenSetInScenario()
        {
            SignTool testSignTool = BaseAutoMock.Create<SignTool>();
            _ = testSignTool.AuthenticodeSign(TestHandle(HashType.File, null, "VsixSignTool"), TestSignInfos);

            BaseAutoMock.Mock<IVsixToolWrapper>().Verify(x => x.GenerateTestSignCommandArguments(
                It.IsAny<SignInfo>(), It.IsAny<bool>()), Times.AtLeastOnce);
            BaseAutoMock.Mock<INugetToolWrapper>().Verify(x => x.GenerateTestSignCommandArguments(
                It.IsAny<SignInfo>(), It.IsAny<bool>()), Times.Never);
            BaseAutoMock.Mock<ISignToolWrapper>().Verify(x => x.GenerateTestSignCommandArguments(
                It.IsAny<SignInfo>(), It.IsAny<bool>()), Times.Never);
        }

        [TestMethod]
        public void UseNugetExeWhenSetInScenario()
        {
            SignTool testSignTool = BaseAutoMock.Create<SignTool>();
            _ = testSignTool.AuthenticodeSign(TestHandle(HashType.File, null, "Nuget"), TestSignInfos);

            BaseAutoMock.Mock<INugetToolWrapper>().Verify(x => x.GenerateTestSignCommandArguments(
                It.IsAny<SignInfo>(), It.IsAny<bool>()), Times.AtLeastOnce);
            BaseAutoMock.Mock<IVsixToolWrapper>().Verify(x => x.GenerateTestSignCommandArguments(
                It.IsAny<SignInfo>(), It.IsAny<bool>()), Times.Never);
            BaseAutoMock.Mock<ISignToolWrapper>().Verify(x => x.GenerateTestSignCommandArguments(
                It.IsAny<SignInfo>(), It.IsAny<bool>()), Times.Never);
        }

        [TestMethod]
        public void NugetGenerateTestSignCommandArgumnents_ExpectedOutput()
        {
            BaseAutoMock.Mock<ISigningToolsPathProvider>()
                .Setup(x => x.NugetExePath())
                .Returns(Settings.Default.NuGetExePath);
            BaseAutoMock.Mock<ISigningToolsPathProvider>()
                .Setup(x => x.UrtRunPath64())
                .Returns(Settings.Default.UrtRunPath64);
            var expectedToolpathValue = @"%RazzleToolPath%\urtrun64.cmd 4.latest %OSBUILDTOOLSROOT%\nuget\nuget.exe";
            var expectedArgsValue = @"sign c:\filename -CertificateFingerprint 1234567890 -NonInteractive -Overwrite";
            var testCertificate = SignToolTests.GetTestCertificateInfo();
            var signInfo = new SignInfo(@"c:\filename");

            NugetToolWrapper tool = BaseAutoMock.Create<NugetToolWrapper>();
            tool.Prepare(testCertificate, testCertificate.TestCertificateDetails.Thumbprint);

            // Check the tool path when UrtRun64 is part of NuGetExePath
            var actualToolpathValue = NugetToolWrapper.CallFromUrtRun64(Settings.Default.UrtRunPath64, $"{Settings.Default.NuGetExePath}");
            Assert.AreEqual(expectedToolpathValue, actualToolpathValue);

            // Check the tool path when UrtRun64 is NOT part of NuGetExePath
            actualToolpathValue = NugetToolWrapper.CallFromUrtRun64(Settings.Default.UrtRunPath64, @"%OSBUILDTOOLSROOT%\nuget\nuget.exe");
            Assert.AreEqual(expectedToolpathValue, actualToolpathValue);

            // Check that the correct arguments are generated
            var actualArgsValue = tool.GenerateTestSignCommandArguments(signInfo, false);
            Assert.AreEqual(expectedArgsValue, actualArgsValue);
        }

        [TestMethod]
        public void CoseGenerateTestSignCommandArgumnents_ExpectedOutput()
        {
            var expectedValue = @"Sign /Payload c:\sourcefile.json /SignatureFile c:\sourcefile.cose /Thumbprint 1234567890 /ContentType application/spdx+json";
            var testCertificate = SignToolTests.GetTestCertificateInfo();
            var signInfo = new SignInfo(@"c:\sourcefile.json");

            CoseToolWrapper tool = BaseAutoMock.Create<CoseToolWrapper>();
            tool.Prepare(testCertificate, testCertificate.TestCertificateDetails.Thumbprint);

            var actualValue = tool.GenerateTestSignCommandArguments(signInfo, false);
            Assert.AreEqual(expectedValue, actualValue);
        }

        // NOTICE:
        // Checked in PFX files are banned
        // To ReEnable this test, these PFX files need to be dynamically generated, and derivative content.
        //[TestMethod]
        public void WriteCertToFileAndDelete()
        {
            BaseAutoMock.Mock<ICertificateFileAndStoreWrapper>().Setup(x => x.GetMatchingCert(It.IsAny<string>())).Returns(TestCert);

            X509Certificate2 cert = new X509Certificate2(LongFile.ReadAllBytes("UserKeyPair.pfx"), "password", X509KeyStorageFlags.Exportable);

            // Force the mock to execute real code
            var certStoreWrapper = new CertificateFileAndStoreWrapper();
            var pwd = TestCertificatePasswordProvider.GeneratePasswordString();
            BaseAutoMock.Mock<ICertificateFileAndStoreWrapper>().Setup(x => x.WriteCertToRandomTempFolder(It.IsAny<X509Certificate2>(), It.IsAny<string>()))
                .Returns(() => certStoreWrapper.WriteCertToRandomTempFolder(cert, pwd));

            // Write the cert to file
            var toolWrapper = BaseAutoMock.Create<VsixToolWrapper>();
            var certInfo = SignToolTests.GetTestCertificateInfo();
            toolWrapper.Prepare(certInfo, "thumbprint");
            Assert.IsTrue(LongFile.Exists(toolWrapper.CertFilePath), $"The cert at {toolWrapper.CertFilePath} should exist.");

            // Now delete it on cleanup
            toolWrapper.Cleanup();
            Assert.IsFalse(LongFile.Exists(toolWrapper.CertFilePath), $"The cert at {toolWrapper.CertFilePath} should not exist.");
        }

        [TestMethod]
        public void SignTool_AuthenticodeSign_SplitsMultiPartToolPathsCorrectly()
        {
            // Technically this is testing the usage of ProcessHelper.CommandLineToExecutablePathAndArgs
            // within SignTool.AuthenticodeSign instead of the actual method.
            var suppliedToolpathValue = @"%RazzleToolPath%\urtrun64.cmd 4.latest %OSBUILDTOOLSROOT%\nuget\nuget.exe";
            var suppliedArgsValue = @"sign c:\filename -CertificateFingerprint 1234567890 -NonInteractive -Overwrite";
            var expectedAtomicToolpathValue = @"%RazzleToolPath%\urtrun64.cmd";
            var expectedToolpathArgsValue = @"4.latest %OSBUILDTOOLSROOT%\nuget\nuget.exe";
            var expectedCombinedArgsValue = @"4.latest %OSBUILDTOOLSROOT%\nuget\nuget.exe sign c:\filename -CertificateFingerprint 1234567890 -NonInteractive -Overwrite";
            ProcessHelper.CommandLineToExecutablePathAndArgs(suppliedToolpathValue, out string actualAtomicToolpathValue, out string actualToolpathArgsValue);
            Assert.AreEqual(expectedAtomicToolpathValue, actualAtomicToolpathValue);
            Assert.AreEqual(expectedToolpathArgsValue, actualToolpathArgsValue);
            Assert.AreEqual(expectedCombinedArgsValue, $"{actualToolpathArgsValue} {suppliedArgsValue}");
        }

        [TestMethod]
        [ExpectedException(typeof(SignerException))]
        public void WriteCertToFileThrowsOnNonExportableCert()
        {
            var wrapper = BaseAutoMock.Create<CertificateFileAndStoreWrapper>();
            wrapper.WriteCertToRandomTempFolder(TestCert, "password");
        }

        [TestMethod]
        [ExpectedException(typeof(SignerException))]
        public void GenerateTestSignCommandArgumentsThrowsWhenCertificateDetailsNull()
        {
            var handle = TestHandle();
            SignToolWrapper tool = BaseAutoMock.Create<SignToolWrapper>(new NamedParameter[] { new NamedParameter("handle", handle) });
            tool.GenerateTestSignCommandArguments(TestSignInfos[0], false);
        }

        [TestMethod]
        [ExpectedException(typeof(ArgumentNullException))]
        public void GenerateTestSignCommandArgumentsThrowsWhenThumbprintIsEmptyOrNull()
        {
            var testCertificate = SignToolTests.GetTestCertificateInfo();
            testCertificate.TestCertificateDetails.Thumbprint = null;
            var handle = TestHandle();

            handle.CertificateInfos.Clear();
            handle.CertificateInfos.Add(testCertificate);

            SignTool testSignTool = BaseAutoMock.Create<SignTool>();
            testSignTool.AuthenticodeSign(handle, TestSignInfos);
        }

        [TestMethod]
        public void GenerateTestSignCommandArguments_HashTypeFile()
        {
            var expectedValue = "sign /v /debug /nph /a /sha1 1234567890 /fd certHash /s my";
            var testCertificate = SignToolTests.GetTestCertificateInfo();
            var signInfo = new SignInfo(string.Empty);

            SignToolWrapper tool = BaseAutoMock.Create<SignToolWrapper>(new NamedParameter[] { new NamedParameter("handle", TestHandle(HashType.File)) });
            tool.Prepare(testCertificate, testCertificate.TestCertificateDetails.Thumbprint);

            var actualValue = tool.GenerateTestSignCommandArguments(signInfo, false);
            Assert.AreEqual(expectedValue, actualValue);
        }

        [TestMethod]
        public void GenerateTestSignCommandArguments_HashTypeBlock()
        {
            var expectedValue = "sign /v /debug /a /sha1 1234567890 /fd certHash /s my";
            var testCertificate = SignToolTests.GetTestCertificateInfo();
            var signInfo = new SignInfo(string.Empty);

            SignToolWrapper tool = BaseAutoMock.Create<SignToolWrapper>(new NamedParameter[] { new NamedParameter("handle", TestHandle(HashType.Block)) });
            tool.Prepare(testCertificate, testCertificate.TestCertificateDetails.Thumbprint);

            var actualValue = tool.GenerateTestSignCommandArguments(signInfo, false);
            Assert.AreEqual(expectedValue, actualValue);
        }

        [TestMethod]
        public void GenerateTestSignCommandArguments_HashTypePage()
        {
            var expectedValue = "sign /v /debug /ph /a /sha1 1234567890 /fd certHash /s my";
            var testCertificate = SignToolTests.GetTestCertificateInfo();
            var signInfo = new SignInfo(string.Empty);

            SignToolWrapper tool = BaseAutoMock.Create<SignToolWrapper>(new NamedParameter[] { new NamedParameter("handle", TestHandle(HashType.Page)) });
            tool.Prepare(testCertificate, testCertificate.TestCertificateDetails.Thumbprint);

            var actualValue = tool.GenerateTestSignCommandArguments(signInfo, false);
            Assert.AreEqual(expectedValue, actualValue);
        }

        [TestMethod]
        public void GenerateTestSignCommandArguments_AdditionalSignature()
        {
            var expectedValue = "sign /v /debug /as /a /sha1 1234567890 /fd certHash /s my";
            var testCertificate = SignToolTests.GetTestCertificateInfo();

            SignToolWrapper tool = BaseAutoMock.Create<SignToolWrapper>(new NamedParameter[] { new NamedParameter("handle", TestHandle(HashType.Block)) });
            tool.Prepare(testCertificate, testCertificate.TestCertificateDetails.Thumbprint);

            var actualValue = tool.GenerateTestSignCommandArguments(new SignInfo(string.Empty), true);
            Assert.AreEqual(expectedValue, actualValue);
        }

        [TestMethod]
        public void GenerateTestSignCommandArguments_BinaryFileIdHash()
        {
            var expectedValue = "sign /v /debug /a /sha1 1234567890 /fd certHash /s my /sa 1.3.6.1.4.1.311.10.3.28 testBinaryFileIdHash";
            var testCertificate = SignToolTests.GetTestCertificateInfo();

            SignToolWrapper tool = BaseAutoMock.Create<SignToolWrapper>(new NamedParameter[] { new NamedParameter("handle", TestHandle(HashType.Block)) });
            tool.Prepare(testCertificate, testCertificate.TestCertificateDetails.Thumbprint);

            var actualValue = tool.GenerateTestSignCommandArguments(new SignInfo(string.Empty, TestBinaryFileIdHash), false);
            Assert.AreEqual(expectedValue, actualValue);
        }

        [TestMethod]
        public void GenerateTestSignCommandArguments_File()
        {
            var expectedValue = "sign /v /debug /a /sha1 1234567890 /fd certHash /s my \"\\\\?\\c:\\filetosign.exe\"";
            var testCertificate = SignToolTests.GetTestCertificateInfo();
            var signInfo = new SignInfo("c:\\filetosign.exe");

            SignToolWrapper tool = BaseAutoMock.Create<SignToolWrapper>(new NamedParameter[] { new NamedParameter("handle", TestHandle(HashType.Block)) });
            tool.Prepare(testCertificate, testCertificate.TestCertificateDetails.Thumbprint);

            var actualValue = tool.GenerateTestSignCommandArguments(signInfo, false);
            Assert.AreEqual(expectedValue, actualValue);
        }

        [TestMethod]
        public void GenerateTestSignCommandArguments_FullArgs()
        {
            var expectedValue = "sign /v /debug /nph /as /a /sha1 1234567890 /fd certHash /s my /sa 1.3.6.1.4.1.311.10.3.28 testBinaryFileIdHash \"\\\\?\\c:\\filetosign.exe\"";
            var testCertificate = SignToolTests.GetTestCertificateInfo();
            var signInfo = new SignInfo("c:\\filetosign.exe", TestBinaryFileIdHash);

            SignToolWrapper tool = BaseAutoMock.Create<SignToolWrapper>(new NamedParameter[] { new NamedParameter("handle", TestHandle(HashType.File)) });
            tool.Prepare(testCertificate, testCertificate.TestCertificateDetails.Thumbprint);

            var actualValue = tool.GenerateTestSignCommandArguments(signInfo, true);
            Assert.AreEqual(expectedValue, actualValue);
        }

        [TestMethod]
        public void GenerateTestSignCommandArguments_NullSignedAttribute()
        {
            var expectedValue = "sign /v /debug /ph /a /sha1 1234567890 /fd certHash /s my";
            var testCertificate = SignToolTests.GetTestCertificateInfo();
            List<string> attributes  = null;

            SignToolWrapper tool = BaseAutoMock.Create<SignToolWrapper>(new NamedParameter[] { new NamedParameter("handle", TestHandle(HashType.Page, attributes)) });
            tool.Prepare(testCertificate, testCertificate.TestCertificateDetails.Thumbprint);

            var actualValue = tool.GenerateTestSignCommandArguments(new SignInfo(string.Empty), false);
            Assert.AreEqual(expectedValue, actualValue);
        }

        [TestMethod]
        public void GenerateTestSignCommandArguments_EmptySignedAttribute()
        {
            var expectedValue = "sign /v /debug /ph /a /sha1 1234567890 /fd certHash /s my";
            var testCertificate = SignToolTests.GetTestCertificateInfo();
            var attributes = new List<string>();

            SignToolWrapper tool = BaseAutoMock.Create<SignToolWrapper>(new NamedParameter[] { new NamedParameter("handle", TestHandle(HashType.Page, attributes)) });
            tool.Prepare(testCertificate, testCertificate.TestCertificateDetails.Thumbprint);

            var actualValue = tool.GenerateTestSignCommandArguments(new SignInfo(string.Empty), false);
            Assert.AreEqual(expectedValue, actualValue);
        }

        [TestMethod]
        public void GenerateTestSignCommandArguments_OneSignedAttribute()
        {
            var expectedValue = "sign /v /debug /ph /sa fluffy 1 /a /sha1 1234567890 /fd certHash /s my";
            var testCertificate = SignToolTests.GetTestCertificateInfo();
            var attributes = new List<string> { "fluffy 1" };

            SignToolWrapper tool = BaseAutoMock.Create<SignToolWrapper>(new NamedParameter[] { new NamedParameter("handle", TestHandle(HashType.Page, attributes)) });
            tool.Prepare(testCertificate, testCertificate.TestCertificateDetails.Thumbprint);

            var actualValue = tool.GenerateTestSignCommandArguments(new SignInfo(string.Empty), false);
            Assert.AreEqual(expectedValue, actualValue);
        }

        [TestMethod]
        public void GenerateTestSignCommandArguments_TwoSignedAttributes()
        {
            var expectedValue = "sign /v /debug /ph /sa fluffy 1 /sa bunny 1 /a /sha1 1234567890 /fd certHash /s my";
            var testCertificate = SignToolTests.GetTestCertificateInfo();
            var attributes = new List<string> { "fluffy 1", "bunny 1" };

            SignToolWrapper tool = BaseAutoMock.Create<SignToolWrapper>(new NamedParameter[] { new NamedParameter("handle", TestHandle(HashType.Page, attributes)) });
            tool.Prepare(testCertificate, testCertificate.TestCertificateDetails.Thumbprint);

            var actualValue = tool.GenerateTestSignCommandArguments(new SignInfo(string.Empty), false);
            Assert.AreEqual(expectedValue, actualValue);
        }
    }
}
