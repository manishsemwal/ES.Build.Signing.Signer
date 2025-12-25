// ----------------------------------------------------------------------------------------
// <copyright file="SignToolTests.cs" company="Microsoft">
//      Copyright (c) Microsoft. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Internal.Windows.Tools.Signing.Razzle.Tests
{
    using Autofac.Extras.Moq;
    using Microsoft.Build.Signing;
    using Microsoft.Build.Signing.Razzle;
    using Microsoft.Internal.Windows.Tools.Build.Utilities;
    using Moq;
    using System;
    //using System.IO; Use Long versions of Path, Directory, and File
    using System.Collections.Generic;
    using System.Linq;
    using VisualStudio.TestTools.UnitTesting;

    [TestClass]
    [DeploymentItem("TestData\\LongPathExample.txt")]
    [DeploymentItem("TestData\\TestCertificateInfo.xml")]
    [DeploymentItem("TestData\\TestCertificateInfo2.xml")]
    [DeploymentItem("SignerErrors.resx")]
    public sealed class SignToolTests
    {
        private const int FilesCount = 10; // Random number to ensure threading works.

        private static readonly List<SignInfo> TestSignInfos = new List<SignInfo>();

        private static readonly List<SignInfo> LongPathTestSignInfos = new List<SignInfo>();

        private const string CertificatePath = @"c:\test\path\certificate.cer";

        private const string PublisherName = "TestPublisher";


        private static string NtTreeTempFolder { get; set; }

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
        }

        [ClassCleanup]
        public static void ClassCleanup()
        {
            if (LongDirectory.Exists(NtTreeTempFolder))
            {
                LongDirectory.Delete(NtTreeTempFolder, true);
            }

            Environment.SetEnvironmentVariable(TestConstants.NtTreeEnv, string.Empty);
        }

        internal ScenarioHandle TestHandle()
        {
            ScenarioDescription scenarioDescription = new ScenarioDescription("TestScenario");

            Scenario testScenario = new Scenario
            {
                Name = "TestScenario",
                EkuType = "cs",
                Algorithm = AlgorithmType.Sha2,
                Hash = HashType.File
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

        public static CertificateInfo GetTestCertificateInfo()
        {
            var certificateInfo =  new CertificateInfo
            {
                HashAlgorithm = HashAlgorithm.Sha256,
                EkuType = "unknown",
                TestCertificateDetails = new TestCertificateDetails()
                {
                    Thumbprint = "1234567890",
                },
                FlightCertificateDetails = new FlightCertificateDetails()
                {
                    SignToolCommandArguments = "command"
                }
            };
            certificateInfo.Subject = new CertificateSubject()
            {
                CommonName = "Microsoft Corporation",
                Country = "US",
                Location = "Redmond",
                Origin = "Microsoft Corporation",
                State = "Washington"
            };

            EnhancedKeyUsage eku = new EnhancedKeyUsage("Cs")
            {
                Value = "1.3.6.1.5.5.7.3.3"
            };
            certificateInfo.Ekus.Add(eku);

            return certificateInfo;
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
            mock.Mock<IThumbprintProvider>().
                Setup(x => x.GetTestCertThumbprint(It.IsAny<string>(), It.IsAny<ICollection<EnhancedKeyUsage>>(), It.IsAny<bool>())).
                Returns("1234567890");
            mock.Mock<ISigningToolsPathProvider>()
                .Setup(x => x.SignToolPath())
                .Returns(LongPath.Combine(Environment.GetEnvironmentVariable("TEMP"), "signtool.exe"));

            return mock;
        }

        private IThumbprintProvider GetThumbprintProviderMock()
        {
            var mock = AutoMock.GetLoose();
            
            mock.Mock<IThumbprintProvider>().
                Setup(x => x.GetTestCertThumbprint(It.IsAny<string>(), It.IsAny<ICollection<EnhancedKeyUsage>>(), It.IsAny<bool>())).
                Returns("1234567890");
                
            return mock.Create<IThumbprintProvider>();
        }
        public static Scenario GetTestScenario()
        {
            return new Scenario()
            {
                Hash = HashType.Block,
            };
        }

        [TestMethod]
        public void SignToolSignPathDefault()
        {
            SignTool testSignTool = BaseAutoMock.Create<SignTool>();
            Assert.IsFalse(String.IsNullOrEmpty(testSignTool.SignToolPath));
        }

        [TestMethod]
        [ExpectedException(typeof(ArgumentNullException))]
        public void SignThrowsWhenScenarioHandleNull()
        {
            SignTool testSignTool = BaseAutoMock.Create<SignTool>();
            testSignTool.AuthenticodeSign(null, TestSignInfos);
        }

        [TestMethod]
        [ExpectedException(typeof(ArgumentNullException))]
        public void SignThrowsWhenFilesIsNull()
        {
            SignTool testSignTool = BaseAutoMock.Create<SignTool>();
            testSignTool.AuthenticodeSign(TestHandle(), null);
        }

        [TestMethod]
        public void SignFailsWhenFilesIsEmpty()
        {
            SignTool testSignTool = BaseAutoMock.Create<SignTool>();
            Assert.IsFalse(testSignTool.AuthenticodeSign(TestHandle(), new List<SignInfo>()));
        }

        [TestMethod]
        public void SignThrowsWhenFileNotFound()
        {
            SignTool testSignTool = BaseAutoMock.Create<SignTool>();
            Assert.IsFalse(testSignTool.AuthenticodeSign(TestHandle(), new List<SignInfo> { new SignInfo("foo") }));
        }

        [TestMethod]
        public void SignReturnsTrueWhenSigningSucceedsWithEkuLookup()
        {
            BaseAutoMock.Mock<IBuildConfigProvider>()
                .Setup(x => x.GetConfig(It.IsAny<string>(), It.IsAny<string>()))
                .Returns("enabled");
            BaseAutoMock.Mock<IBuildConfigProvider>()
                .Setup(x => x.GetConfig(It.IsAny<string>()))
                .Returns("enabled");
            BaseAutoMock.Mock<IThumbprintProvider>()
                .Setup(x => x.GetThumbprintFromObjectRootFileOrCertStore(It.IsAny<CertificateInfo>(), It.IsAny<bool>()))
                .Returns("0987654321"); // Different value from what's in the certinfo

            SignTool testSignTool = BaseAutoMock.Create<SignTool>();
            Assert.IsTrue(testSignTool.AuthenticodeSign(TestHandle(), TestSignInfos), "Sign did not return true on SignTool succeeding.");

            BaseAutoMock.Mock<ISigningTelemetry>()
                .Verify(x => x.WriteThumbprintMismatchTelemetry(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()), Times.AtLeastOnce());
        }

        [TestMethod]
        public void SignReturnsTrueWhenSigningSucceedsWithoutEkuLookup()
        {
            BaseAutoMock.Mock<IThumbprintProvider>()
                .Setup(x => x.GetThumbprintFromObjectRootFileOrCertStore(It.IsAny<CertificateInfo>(), It.IsAny<bool>()))
                .Throws(new AssertFailedException("IThumbprintProvider.GetThumbprintFromObjectRootFileOrCertStore should not have been called."));
            SignTool testSignTool = BaseAutoMock.Create<SignTool>();
            Assert.IsTrue(testSignTool.AuthenticodeSign(TestHandle(), TestSignInfos), "Sign did not return true on SignTool succeeding.");

            BaseAutoMock.Mock<ISigningTelemetry>()
                .Verify(x => x.WriteThumbprintMismatchTelemetry(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never());
        }

        [TestMethod]
        public void SignCanTargetFilesOnLongPaths()
        {
            SignTool testSignTool = BaseAutoMock.Create<SignTool>();
            Assert.IsTrue(testSignTool.AuthenticodeSign(TestHandle(), LongPathTestSignInfos), "Sign was unable to target a file on a longpath.");
        }

        [TestMethod]
        public void SignReturnsFalseWhenSigningFails()
        {
            BaseAutoMock.Mock<IProcessExecutor>().
                    Setup(x => x.Execute(It.IsAny<Action<string>>(), It.IsAny<string>(), It.IsAny<string>())).
                    Returns((Action<string> x, string command, string arguments) => new ProcessResult(command, arguments, -1, new ProcessOutput()));

            SignTool testSignTool = BaseAutoMock.Create<SignTool>();
            Assert.IsFalse(testSignTool.AuthenticodeSign(TestHandle(), TestSignInfos.Take(1)), "Sign did not return false on SignTool failing.");
        }

        [TestMethod]
        public void SignReturnsFalseWhenParallelSigningFails()
        {
            BaseAutoMock.Mock<IProcessExecutor>().
                    Setup(x => x.Execute(It.IsAny<Action<string>>(), It.IsAny<string>(), It.IsAny<string>())).
                    Returns((Action<string> x, string command, string arguments) => new ProcessResult(command, arguments, -1, new ProcessOutput()));

            SignTool testSignTool = BaseAutoMock.Create<SignTool>();
            Assert.IsFalse(testSignTool.AuthenticodeSign(TestHandle(), TestSignInfos), "Sign did not return false on SignTool failing.");
        }

        [TestMethod]
        [ExpectedException(typeof(ArgumentNullException))]
        public void DigestSignThrowsWhenScenarioHandleNull()
        {
            SignTool testSignTool = BaseAutoMock.Create<SignTool>();
            testSignTool.AuthenticodeDigestSign(null, TestSignInfos);
        }

        [TestMethod]
        [ExpectedException(typeof(ArgumentNullException))]
        public void DigestSignThrowsWhenFilesIsNull()
        {
            SignTool testSignTool = BaseAutoMock.Create<SignTool>();
            testSignTool.AuthenticodeDigestSign(TestHandle(), null);
        }

        [TestMethod]
        public void DigestSignFailsWhenFilesIsEmpty()
        {
            SignTool testSignTool = BaseAutoMock.Create<SignTool>();
            Assert.IsFalse(testSignTool.AuthenticodeDigestSign(TestHandle(), new List<SignInfo>()));
        }

        [TestMethod]
        public void DigestSignFailsWhenFileNotFound()
        {
            SignTool testSignTool = BaseAutoMock.Create<SignTool>();
            Assert.IsFalse(testSignTool.AuthenticodeDigestSign(TestHandle(), new List<SignInfo> { new SignInfo("foo") }));
        }

        [TestMethod]
        public void DigestSignReturnsTrueWhenSigningSucceeds()
        {
            BaseAutoMock.Mock<IAuthenticodeEsrpSign>().
                Setup(x => x.AuthenticodeSign(It.IsAny<ScenarioHandle>(), It.IsAny<IEnumerable<SignInfo>>())).
                Returns(true);

            SignTool testSignTool = BaseAutoMock.Create<SignTool>();
            Assert.IsTrue(testSignTool.AuthenticodeDigestSign(TestHandle(), TestSignInfos), "Sign did not return true on SignTool succeeding.");
        }

        [TestMethod]
        public void DigestSignReturnsFalseWhenSigningFails()
        {
            BaseAutoMock.Mock<IProcessExecutor>().
                    Setup(x => x.Execute(It.IsAny<Action<string>>(), It.IsAny<string>(), It.IsAny<string>())).
                    Returns((Action<string> x, string command, string arguments) => new ProcessResult(command, arguments, -1, new ProcessOutput()));

            SignTool testSignTool = BaseAutoMock.Create<SignTool>();
            Assert.IsFalse(testSignTool.AuthenticodeDigestSign(TestHandle(), TestSignInfos), "Sign did not return false on SignTool failing.");
        }

        [TestMethod]
        public void IsEnvironmentFlightSignConfiguredReturnsTrueWhenConfigured()
        {
            Environment.SetEnvironmentVariable(TestConstants.FlightSign, "1");

            SignTool testSignTool = BaseAutoMock.Create<SignTool>();
            Assert.IsTrue(testSignTool.IsEnvironmentFlightSignConfigured(), "IsEnvironmentFlightSignConfigured does not return true when configured.");
        }

        [TestMethod]
        public void StripPasswordFromArgumentStringRemovesPassword()
        {
            string argString = @"sign /f cert /p SuperSecretPassword c:\my\file.ext";
            string result = SignTool.StripPasswordFromArgumentString(argString);
            Assert.IsFalse(result.Contains("SuperSecretPassword"));
        }
    }
}
