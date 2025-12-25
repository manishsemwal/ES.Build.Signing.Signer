// ----------------------------------------------------------------------------------------
// <copyright file="PrsSignTests.cs" company="Microsoft">
//      Copyright (c) Microsoft. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Internal.Windows.Tools.Signing.Razzle.Tests
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.IO;
    using Microsoft.Build.Common.OsgTools;
    using Microsoft.Build.Signing;
    using Microsoft.Build.Signing.Razzle;
    using Microsoft.Internal.Windows.Tools.Build.Utilities;
    using VisualStudio.TestTools.UnitTesting;
    using System.Linq;
    using Autofac.Extras.Moq;
    using Moq;

    [TestClass]
    [DeploymentItem("TestData\\TestCertificateInfo.xml")]
    [DeploymentItem("TestData\\TestCertificateInfo2.xml")]
    public sealed class PrsSignTests
    {
        // There is a lot of magic (tm) in this value.  If this value is over the value of
        // Build.Signing.Razzle.Settings.Default.MaxPrsFiles (100) then we hit parallelism in the code that
        // calls to SubmitToPrs.  This results in more than one active call to failthenpasscommand.bat which
        // can result in all callers failing.  This really needs to be refactored to use a functor rather than
        // actually invoking the tool.
        private const int FilesCount = 10;

        private const int CertId = 72;

        private static readonly List<SignInfo> TestSignInfos = new List<SignInfo>();

        private static string NtTreeTempFolder { get; set; }
        private static string SdxRootTempFolder { get; set; }

        private ScenarioHandle TestHandle()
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

        [ClassInitialize]
        public static void ClassInitialize(TestContext context)
        {
            // Make a temp folders
            NtTreeTempFolder = Path.GetFullPath(Path.Combine(context.TestRunDirectory, TestConstants.NtTreeEnv));
            Directory.CreateDirectory(NtTreeTempFolder);

            SdxRootTempFolder = Path.GetFullPath(Path.Combine(context.TestRunDirectory, TestConstants.SdxRootEnv));
            Directory.CreateDirectory(SdxRootTempFolder);

            // Point _NTTREE at the test temp folder so that SignInfo creation doesn't fail
            Environment.SetEnvironmentVariable(TestConstants.NtTreeEnv, NtTreeTempFolder);
            Environment.SetEnvironmentVariable(TestConstants.SdxRootEnv, SdxRootTempFolder);

            // Create temp files for signing.
            for (int i = 0; i <= FilesCount; i++)
            {
                string tempFile = Path.Combine(SdxRootTempFolder, Path.GetTempFileName());
                File.WriteAllText(tempFile, "PrsSignTests file.");
                TestSignInfos.Add(new SignInfo(tempFile));
            }
            {
                string tempFile = Path.Combine(SdxRootTempFolder, Path.GetTempFileName() + ".appx");
                File.WriteAllText(tempFile, "PrsSignTests file.");
                TestSignInfos.Add(new SignInfo(tempFile));
            }
        }

        [ClassCleanup]
        public static void ClassCleanup()
        {
            if (Directory.Exists(NtTreeTempFolder))
            {
                Directory.Delete(NtTreeTempFolder, true);
            }
            if (Directory.Exists(SdxRootTempFolder))
            {
                Directory.Delete(SdxRootTempFolder, true);
            }
        }

        private static AutoMock BaseAutoMock;

        [TestInitialize]
        public void TestInitialize()
        {
            BaseAutoMock = DefaultAutoMock();
        }

        public AutoMock DefaultAutoMock()
        {
            AutoMock mock = AutoMock.GetLoose();

            mock.Mock<IBuildConfigProvider>().
                    Setup(x => x.GetConfig(It.Is((string y) => y.Equals(PrsSign.SmartSigningConfigKey)), It.IsAny<string>())).
                    Returns(string.Empty);
            mock.Mock<IBuildConfigProvider>().
                    Setup(x => x.GetConfig(It.Is((string y) => y.Equals(AuthenticodeSigner.DisabledScenarioKey)), It.IsAny<string>())).
                    Returns(string.Empty);
            mock.Mock<IBuildConfigProvider>().
                    Setup(x => x.GetConfig(It.Is((string y) => y.Equals(PrsSign.SmartSigningConfigKey)))).
                    Returns(string.Empty);

            return mock;
        }

        [TestMethod]
        public void AuthenticodeSignReturnsTrueWhenAllSignInfosFiltered()
        {
            BaseAutoMock.Mock<IAuthenticodeReleaseSign>().
                    Setup(x => x.IsEnvironmentSmartSignConfigured()).
                    Returns(true);
            BaseAutoMock.Mock<IAllowListVerifier>().
                Setup(x => x.VerifyAllowList(It.IsAny<CertificateInfo>(), It.IsAny<IEnumerable<string>>(), It.IsAny<bool>())).
                Returns(true);
            BaseAutoMock.Mock<IAuthenticodeTestSign>().
                Setup(x => x.AuthenticodeSign(It.IsAny<ScenarioHandle>(), It.IsAny<IEnumerable<SignInfo>>())).
                Returns(true);
            BaseAutoMock.Mock<IAuthenticodeReleaseSign>().
                Setup(x => x.AuthenticodeSign(It.IsAny<ScenarioHandle>(), It.IsAny<IEnumerable<SignInfo>>())).
                Returns(false);
            BaseAutoMock.Mock<ISignInfoFactory>().
                Setup(x => x.CreateSignInfo(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<SigningType>())).
                Returns((string filename, string binaryId, string codeAuth, string scenarioName, SigningType type) => new SignInfo(filename, binaryId, codeAuth, scenarioName, type));

            var signInfos = TestSignInfos.Where(si => si.FileName.EndsWith(".appx"))
                .ToList();

            AuthenticodeSigner authenticodeSigner = BaseAutoMock.Create<AuthenticodeSigner>();
            Assert.IsTrue(authenticodeSigner.Sign(TestHandle(), signInfos.Select(si => si.FileName)));
        }


        [TestMethod]
        public void IsEnvironmentReleasedSignConfiguredReturnsTrueWhenConfigured()
        {
            PrsSign prsSign = BaseAutoMock.Create<PrsSign>();
            Environment.SetEnvironmentVariable(TestConstants.PrsSignEnv, "ALL");
            Assert.IsTrue(prsSign.IsEnvironmentReleaseSignConfigured(), "IsEnvironmentReleaseSignConfigured does not return true when configured.");
        }

        [TestMethod]
        public void IsEnvironmentSmartSigningConfiguredReturnsTrueWhenConfigured()
        {
            BaseAutoMock.Mock<IBuildConfigProvider>().
                    Setup(x => x.GetConfig(It.Is((string y) => y.Equals(PrsSign.SmartSigningConfigKey)), It.IsAny<string>())).
                    Returns(PrsSign.SmartSigningEnabledValue);
            BaseAutoMock.Mock<IBuildConfigProvider>().
                    Setup(x => x.GetConfig(It.Is((string y) => y.Equals(PrsSign.SmartSigningConfigKey)))).
                    Returns(PrsSign.SmartSigningEnabledValue);

            PrsSign prsSign = BaseAutoMock.Create<PrsSign>();
            Assert.IsTrue(prsSign.IsEnvironmentSmartSignConfigured(), "IsEnvironmentSmartSignConfigured does not return true when build configuration is set.");
        }

        [TestMethod]
        public void IsEnvironmentSmartSigningConfiguredReturnsFalseWhenNotConfigured()
        {
            PrsSign prsSign = BaseAutoMock.Create<PrsSign>();
            Assert.IsFalse(prsSign.IsEnvironmentSmartSignConfigured(), "IsEnvironmentSmartSignConfigured does not return false when signing method configured, but also test environment.");
        }
    }
}
