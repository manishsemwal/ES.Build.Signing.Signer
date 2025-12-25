// ----------------------------------------------------------------------------------------
// <copyright file="AuthenticodeSignerTests.cs" company="Microsoft">
//      Copyright (c) Microsoft. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Internal.Windows.Tools.Signing.Tests
{
    using Autofac.Extras.Moq;
    using Microsoft.Build.Signing;
    using Microsoft.Internal.Windows.Tools.Build.Utilities;
    using Moq;
    using System;
    using System.Collections.Generic;
    using VisualStudio.TestTools.UnitTesting;

    [TestClass]
    [DeploymentItem("SignerErrors.resx")]
    public sealed class AuthenticodeSignerTests
    {
        private const int FilesCount = 10; // Random number to ensure threading works.

        private static readonly List<string> TestFiles = new List<string>();

        private static string prsPerfMinKey = "signing.prssimulation.minMiliseconds";
        private static string prsPerfMaxKey = "signing.prssimulation.maxMiliseconds";

        private static string NtTreeTempFolder { get; set; }
        private static string SdxRootTempFolder { get; set; }

        [ClassInitialize]
        public static void ClassInitialize(TestContext context)
        {
            // Make a temp folders
            NtTreeTempFolder = LongPath.GetFullPath(LongPath.Combine(context.TestRunDirectory, TestConstants.NtTreeEnv));
            LongDirectory.CreateDirectory(NtTreeTempFolder);

            SdxRootTempFolder = LongPath.GetFullPath(LongPath.Combine(context.TestRunDirectory, TestConstants.SdxRootEnv));
            LongDirectory.CreateDirectory(SdxRootTempFolder);

            // Point _NTTREE at the test temp folder so that SignInfo creation doesn't fail
            Environment.SetEnvironmentVariable(TestConstants.NtTreeEnv, NtTreeTempFolder);
            Environment.SetEnvironmentVariable(TestConstants.SdxRootEnv, SdxRootTempFolder);

            // Create temp files for signing.
            for (int i = 0; i <= FilesCount; i++)
            {
                string tempFile = LongPath.Combine(SdxRootTempFolder, LongPath.GetTempFileName());
                LongFile.WriteAllText("AuthenticodeSignerTests file.", tempFile);
                TestFiles.Add(tempFile);
            }
        }

        [ClassCleanup]
        public static void ClassCleanup()
        {
            if (LongDirectory.Exists(NtTreeTempFolder))
            {
                LongDirectory.Delete(NtTreeTempFolder, true);
            }
            if (LongDirectory.Exists(SdxRootTempFolder))
            {
                LongDirectory.Delete(SdxRootTempFolder, true);
            }
        }

        private static AutoMock DefaultAutoMock;

        [TestInitialize]
        public void TestInitialize()
        {
            DefaultAutoMock = InitializeAutoMockWithDefaults();
        }

        // As part of the original unit-tests, the results of VerifyAllowList and the AuthenticodeSign operations were defaulted to true as part of initialization
        // To maintain this behavior and not need to rewrite the unit-tests and underlying code, this maintains that behavior
        // Subsequent setups for these functions in the unit-tests will overwrite these setups
        public AutoMock InitializeAutoMockWithDefaults()
        {
            AutoMock mock = AutoMock.GetLoose();
            mock.Mock<IAuthenticodeTestSign>().
                    Setup(x => x.AuthenticodeSign(It.IsAny<ScenarioHandle>(), It.IsAny<IEnumerable<SignInfo>>())).
                    Returns(true);
            mock.Mock<IAuthenticodeFlightSign>().
                    Setup(x => x.AuthenticodeSign(It.IsAny<ScenarioHandle>(), It.IsAny<IEnumerable<SignInfo>>())).
                    Returns(true);
            mock.Mock<IAuthenticodeReleaseSign>().
                    Setup(x => x.AuthenticodeSign(It.IsAny<ScenarioHandle>(), It.IsAny<IEnumerable<SignInfo>>())).
                    Returns(true);
            mock.Mock<IAllowListVerifier>().
                    Setup(x => x.VerifyAllowList(It.IsAny<CertificateInfo>(), It.IsAny<IEnumerable<string>>(), It.IsAny<bool>())).
                    Returns(true);
            mock.Mock<IBuildConfigProvider>().
                    Setup(x => x.GetConfig("signing.policy.disabledscenarios", It.IsAny<string>())).
                    Returns(string.Empty);
            return mock;
        }

        public ScenarioHandle TestScenarioHandle()
        {
            ScenarioDescription scenarioDescription = new ScenarioDescription("TestScenario");
            return TestScenarioHandle(scenarioDescription);
        }

        public ScenarioHandle TestScenarioHandle(ScenarioDescription scenarioDescription)
        {
            // TestScenarioProvider will return a value regardless of parameter import.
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

            handle.CertificateInfos.Add(TestCertificateInfo());
            handle.CertificateInfos.Add(TestCertificateInfo2());

            return handle;
        }

        private CertificateInfo TestCertificateInfo()
        {
            var certificateInfo = new CertificateInfo
            {
                AlgorithmType = AlgorithmType.Sha2,
                Architecture = "any",
                Description = "Microsoft Corp (SHA2)",
                EkuType = "Cs",
                HashAlgorithm = HashAlgorithm.Sha256,
                TemplateName = "MSITTestCodeSigningSha2-CS",
            };
            certificateInfo.Ekus.Add(new EnhancedKeyUsage("Cs"));
            certificateInfo.FileAllowList.Add(new AllowListFile("MsMpEng.exe") { Description = "Part of the anti-malware file set.", Owner = "jaimew" });
            certificateInfo.FileAllowList.Add(new AllowListFile("NisSrv.exe") { Description = "Part of the anti-malware file set.", Owner = "jaimew" });
            certificateInfo.FileAllowList.Add(new AllowListFile("mpcmdrun.exe") { Description = "Part of the anti-malware file set.", Owner = "jaimew" });
            certificateInfo.FlightCertificateDetails = new FlightCertificateDetails
            {
                GenerateP7 = false,
                SignToolCommandArguments = "/a /dlib \"%RazzleToolPath %\\x86\\FssLib.dll\" /fd SHA256 /du \"http://microsoft.com/windows\" /d \"Microsoft Windows\""
            };
            certificateInfo.ReleaseCertificateDetails = new ReleaseCertificateDetails()
            {
                Root = "product"
            };
            certificateInfo.Subject = new CertificateSubject()
            {
                CommonName = "Microsoft Corporation",
                Country = "US",
                Location = "Redmond",
                Origin = "Microsoft Corporation",
                State = "Washington"
            };
            certificateInfo.TestCertificateDetails = new TestCertificateDetails()
            {
                GenerateP7 = true,
                P7co = "1.3.6.1.4.1.311.79.3",
                Thumbprint = "FC688C531D6A77ED9434A466333592137F333B10",
                UpdateMethod = UpdateMethod.Manual,
            };
            return certificateInfo;
        }

        private CertificateInfo TestCertificateInfo2()
        {
            var certificateInfo = new CertificateInfo
            {
                AlgorithmType = AlgorithmType.Sha1,
                Architecture = "any",
                Description = "Microsoft Corp (SHA1)",
                EkuType = "Cs",
                HashAlgorithm = HashAlgorithm.Sha1,
                TemplateName = "MSITTestCodeSigningSha1-CS",
            };
            certificateInfo.Ekus.Add(new EnhancedKeyUsage("Cs"));
            certificateInfo.FlightCertificateDetails = new FlightCertificateDetails
            {
                GenerateP7 = false,
                SignToolCommandArguments = "/a /dlib \"%RazzleToolPath %\\x86\\FssLib.dll\" /fd SHA256 /du \"http://microsoft.com/windows\" /d \"Microsoft Windows\""
            };
            certificateInfo.ReleaseCertificateDetails = new ReleaseCertificateDetails()
            {
                Root = "product"
            };
            certificateInfo.Subject = new CertificateSubject()
            {
                CommonName = "Microsoft Corporation",
                Country = "US",
                Location = "Redmond",
                Origin = "Microsoft Corporation",
                State = "Washington"
            };
            certificateInfo.TestCertificateDetails = new TestCertificateDetails()
            {
                Thumbprint = "358A02630D2BDD30BB9A0FDAF3FE6A44DD69B382",
            };

            return certificateInfo;
        }



        [TestMethod]
        [ExpectedException(typeof(ArgumentNullException))]
        public void SignThrowsWhenScenarioHandleNullWithSigningType()
        {
            AuthenticodeSigner authenticodeSigner = DefaultAutoMock.Create<AuthenticodeSigner>();
            authenticodeSigner.Sign(SigningType.TestSignOnly, null, TestFiles);
        }

        [TestMethod]
        [ExpectedException(typeof(ArgumentNullException))]
        public void SignThrowsWhenScenarioHandleNull()
        {
            AuthenticodeSigner authenticodeSigner = DefaultAutoMock.Create<AuthenticodeSigner>();
            authenticodeSigner.Sign(null, TestFiles);
        }

        [TestMethod]
        public void SignFailsFilesNull()
        {
            AuthenticodeSigner authenticodeSigner = DefaultAutoMock.Create<AuthenticodeSigner>();
            ScenarioHandle testHandle = TestScenarioHandle();
            Assert.IsFalse(authenticodeSigner.Sign(testHandle, null));
        }
        [TestMethod]
        public void SignFailsWhenFilesEmpty()
        {
            AuthenticodeSigner authenticodeSigner = DefaultAutoMock.Create<AuthenticodeSigner>();
            ScenarioHandle testHandle = TestScenarioHandle();

            Assert.IsFalse(authenticodeSigner.Sign(testHandle, new List<string>()));
        }

        [TestMethod]
        public void SignFailsWhenFilesNotFound()
        {
            DefaultAutoMock.Mock<IScenarioFilterProvider>().
                    Setup(x => x.GetScenarios(It.IsAny<string>())).
                    Returns(new List<Scenario> { TestScenarioHandle().Scenario });

            AuthenticodeSigner authenticodeSigner = DefaultAutoMock.Create<AuthenticodeSigner>();
            ScenarioHandle testHandle = TestScenarioHandle();
            Assert.IsFalse(authenticodeSigner.Sign(testHandle, new List<string> { "foo" }));
        }

        [TestMethod]
        public void SignSucceedsWhenDuplicateFilesFound()
        {
            DefaultAutoMock.Mock<IScenarioFilterProvider>().
                    Setup(x => x.GetScenarios(It.IsAny<string>())).
                    Returns(new List<Scenario> { TestScenarioHandle().Scenario });

            AuthenticodeSigner authenticodeSigner = DefaultAutoMock.Create<AuthenticodeSigner>();
            ScenarioHandle testHandle = TestScenarioHandle();
            Assert.IsFalse(authenticodeSigner.Sign(testHandle, new List<string> { "foo", "foo" }));
        }

        [TestMethod]
        public void SignReturnsFalseWhenFilesNotInAllowList()
        {
            DefaultAutoMock.Mock<IAllowListVerifier>().
                    Setup(x => x.VerifyAllowList(It.IsAny<CertificateInfo>(), It.IsAny<IEnumerable<string>>(), It.IsAny<bool>())).
                    Returns(false);

            DefaultAutoMock.Mock<IScenarioFilterProvider>().
                Setup(x => x.GetScenarios(It.IsAny<string>())).
                Returns(new List<Scenario> { TestScenarioHandle().Scenario });

            // Can't just add a file to an existing certificate info's white list, because the serialized XML for those certificates has no white list entry,
            // thus it is deserialized as null.
            CertificateInfo certificateInfo = new CertificateInfo();
            certificateInfo.FileAllowList.Add(new AllowListFile("foo.exe"));
            ScenarioHandle testHandle = TestScenarioHandle();
            testHandle.CertificateInfos.Add(certificateInfo);

            AuthenticodeSigner authenticodeSigner = DefaultAutoMock.Create<AuthenticodeSigner>();
            Assert.IsFalse(authenticodeSigner.Sign(testHandle, TestFiles), "Sign did not return false when files are not in white list.");
        }

        [TestMethod]
        public void SignReturnsTrueWhenFilesOnAllowList()
        {
            DefaultAutoMock.Mock<IAllowListVerifier>().
                    Setup(x => x.VerifyAllowList(It.IsAny<CertificateInfo>(), It.IsAny<IEnumerable<string>>(), It.IsAny<bool>())).
                    Returns(false);

            DefaultAutoMock.Mock<IScenarioFilterProvider>().
                Setup(x => x.GetScenarios(It.IsAny<string>())).
                Returns(new List<Scenario> { TestScenarioHandle().Scenario });

            // Can't just add a file to an existing certificate info's white list, because the serialized XML for those certificates has no white list entry,
            // thus it is deserialized as null.
            CertificateInfo certificateInfo = new CertificateInfo();
            foreach (var testFile in TestFiles)
            {
                certificateInfo.FileAllowList.Add(new AllowListFile(testFile));
            }
            ScenarioHandle testHandle = TestScenarioHandle();
            testHandle.CertificateInfos.Add(certificateInfo);

            AuthenticodeSigner authenticodeSigner = DefaultAutoMock.Create<AuthenticodeSigner>();
            Assert.IsFalse(authenticodeSigner.Sign(testHandle, TestFiles), "Sign did not return false when files are not in white list.");
        }


        [TestMethod]
        public void SignReturnsTrueWhenTestSignOnlySucceeds()
        {
            DefaultAutoMock.Mock<IAuthenticodeTestSign>().
                    Setup(x => x.AuthenticodeSign(It.IsAny<ScenarioHandle>(), It.IsAny<IEnumerable<SignInfo>>())).
                    Returns(true);

            ScenarioHandle testHandle = TestScenarioHandle();
            DefaultAutoMock.Mock<IScenarioFilterProvider>().
                Setup(x => x.GetScenarios(It.IsAny<string>())).
                Returns(new List<Scenario> { testHandle.Scenario });

            AuthenticodeSigner authenticodeSigner = DefaultAutoMock.Create<AuthenticodeSigner>();
            Assert.IsTrue(authenticodeSigner.Sign(testHandle, TestFiles), "Sign did not return true on TestSignOnly succeeding.");
        }

        [TestMethod]
        public void SignReturnsFalseWhenTestSignOnlyFails()
        {
            DefaultAutoMock.Mock<IAuthenticodeTestSign>().
                    Setup(x => x.AuthenticodeSign(It.IsAny<ScenarioHandle>(), It.IsAny<IEnumerable<SignInfo>>())).
                    Returns(false);

            ScenarioHandle testHandle = TestScenarioHandle();
            DefaultAutoMock.Mock<IScenarioFilterProvider>().
                Setup(x => x.GetScenarios(It.IsAny<string>())).
                Returns(new List<Scenario> { testHandle.Scenario });

            AuthenticodeSigner authenticodeSigner = DefaultAutoMock.Create<AuthenticodeSigner>();
            Assert.IsFalse(authenticodeSigner.Sign(testHandle, TestFiles), "Sign did not return false on TestSignOnly failing.");
        }

        [TestMethod]
        public void SignReturnsTrueWhenPrsSignSucceeds()
        {
            // This also tests when there are NULL filters returned.
            DefaultAutoMock.Mock<IAuthenticodeTestSign>().
                Setup(x => x.AuthenticodeSign(It.IsAny<ScenarioHandle>(), It.IsAny<IEnumerable<SignInfo>>())).
                Returns(true);
            DefaultAutoMock.Mock<IAuthenticodeReleaseSign>().
                Setup(x => x.AuthenticodeSign(It.IsAny<ScenarioHandle>(), It.IsAny<IEnumerable<SignInfo>>())).
                Returns(true);

            ScenarioHandle testHandle = TestScenarioHandle();
            DefaultAutoMock.Mock<IScenarioFilterProvider>().
                Setup(x => x.GetScenarios(It.IsAny<string>())).
                Returns(new List<Scenario> { testHandle.Scenario });

            AuthenticodeSigner authenticodeSigner = DefaultAutoMock.Create<AuthenticodeSigner>();
            Assert.IsTrue(authenticodeSigner.Sign(testHandle, TestFiles), "Sign did not return true on PrsSign succeeding.");
        }

        [TestMethod]
        public void SignDoesNotFilterSignInfosWhenDeferredSignIsDisabledAndTestSignAlwaysIsFalse()
        {
            ScenarioDescription testDescription = new ScenarioDescription("TestScenario");
            testDescription.SigningType = SigningType.ReleaseSignAlways;
            ScenarioHandle testHandle = TestScenarioHandle(testDescription);
            DefaultAutoMock.Mock<IDeferredSign>().
                Setup(x => x.FilterSignInfos(It.IsAny<IEnumerable<SignInfo>>())).
                Callback(delegate () { Assert.Fail(); }).
                Returns(delegate (IEnumerable<SignInfo> x) { return x; });

            AuthenticodeSigner authenticodeSigner = DefaultAutoMock.Create<AuthenticodeSigner>();
            authenticodeSigner.Sign(testHandle, TestFiles);
        }

        [TestMethod]
        public void SignDoesNotFilterSignInfosWhenDeferredSignIsDisabledAndTestSignAlwaysIsTrue()
        {
            ScenarioDescription testDescription = new ScenarioDescription("TestScenario");
            testDescription.SigningType = SigningType.TestSignOnly;
            ScenarioHandle testHandle = TestScenarioHandle(testDescription);
            DefaultAutoMock.Mock<IDeferredSign>().
                Setup(x => x.FilterSignInfos(It.IsAny<IEnumerable<SignInfo>>())).
                Callback(delegate () { Assert.Fail(); }).
                Returns(delegate (IEnumerable<SignInfo> x) { return x; });
            AuthenticodeSigner authenticodeSigner = DefaultAutoMock.Create<AuthenticodeSigner>();
            authenticodeSigner.Sign(testHandle, TestFiles);
        }

        [TestMethod]
        public void SignDoesNotFilterSignInfosWhenDeferredSignIsEnabledAndTestSignAlwaysIsTrue()
        {
            ScenarioDescription testDescription = new ScenarioDescription("TestScenario");
            testDescription.SigningType = SigningType.TestSignOnly;
            ScenarioHandle testHandle = TestScenarioHandle(testDescription);
            DefaultAutoMock.Mock<IDeferredSign>().
                Setup(x => x.FilterSignInfos(It.IsAny<IEnumerable<SignInfo>>())).
                Callback(delegate () { Assert.Fail(); }).
                Returns(delegate (IEnumerable<SignInfo> x) { return x; });
            DefaultAutoMock.Mock<IDeferredSign>().
                Setup(x => x.IsEnabled()).
                Returns(true);
            AuthenticodeSigner authenticodeSigner = DefaultAutoMock.Create<AuthenticodeSigner>();
            authenticodeSigner.Sign(testHandle, TestFiles);
        }

        [TestMethod]
        public void SignReturnsTrueWhenPrsSignSucceedsDoesntCallDeferredIfNotEnabled()
        {
            DefaultAutoMock.Mock<IDeferredSign>().
                    Setup(x => x.FilterSignInfos(It.IsAny<IEnumerable<SignInfo>>())).
                    Callback(delegate () { Assert.Fail(); }).
                    Returns(delegate (IEnumerable<SignInfo> x) { return x; });

            // This also tests when there are NULL filters returned.
            DefaultAutoMock.Mock<IAuthenticodeReleaseSign>().
                Setup(x => x.AuthenticodeSign(It.IsAny<ScenarioHandle>(), It.IsAny<IEnumerable<SignInfo>>())).
                Returns(true);
            DefaultAutoMock.Mock<IAuthenticodeTestSign>().
                Setup(x => x.AuthenticodeSign(It.IsAny<ScenarioHandle>(), It.IsAny<IEnumerable<SignInfo>>())).
                Returns(true);

            ScenarioDescription testDescription = new ScenarioDescription("TestScenario");
            ScenarioHandle testHandle = TestScenarioHandle(testDescription);
            AuthenticodeSigner authenticodeSigner = DefaultAutoMock.Create<AuthenticodeSigner>();
            Assert.IsTrue(authenticodeSigner.Sign(testHandle, TestFiles), "Sign did not return true on PrsSign succeeding.");
        }

        [TestMethod]
        public void SignReturnsTrueWhenSigningTypeNoSigningAndTestSigningFails()
        {
            DefaultAutoMock.Mock<IDeferredSign>().
                Setup(x => x.FilterSignInfos(It.IsAny<IEnumerable<SignInfo>>())).
                Callback(delegate () { Assert.Fail(); }).
                Returns(delegate (IEnumerable<SignInfo> x) { return x; });

            DefaultAutoMock.Mock<IAuthenticodeTestSign>().
                Setup(x => x.AuthenticodeSign(It.IsAny<ScenarioHandle>(), It.IsAny<IEnumerable<SignInfo>>())).
                Returns(false);

            ScenarioDescription testDescription = new ScenarioDescription("TestScenario");
            ScenarioHandle testHandle = TestScenarioHandle(testDescription);
            testHandle.SigningType = SigningType.NoSigning;
            AuthenticodeSigner authenticodeSigner = DefaultAutoMock.Create<AuthenticodeSigner>();
            Assert.IsTrue(authenticodeSigner.Sign(testHandle, TestFiles), "Sign did not return true when signingtype is NoSigning and test signing fails.");
        }

        [TestMethod]
        public void SignReturnsTrueWhenScenarioDisabledAndTestSignWouldFail()
        {
            DefaultAutoMock.Mock<IDeferredSign>().
                Setup(x => x.FilterSignInfos(It.IsAny<IEnumerable<SignInfo>>())).
                Callback(delegate () { Assert.Fail(); }).
                Returns(delegate (IEnumerable<SignInfo> x) { return x; });

            DefaultAutoMock.Mock<IAuthenticodeTestSign>().
                Setup(x => x.AuthenticodeSign(It.IsAny<ScenarioHandle>(), It.IsAny<IEnumerable<SignInfo>>())).
                Returns(false);

            DefaultAutoMock.Mock<IBuildConfigProvider>().
                Setup(x => x.GetConfig("signing.policy.disabledscenarios", It.IsAny<string>())).
                Returns("SomeScenario, TestScenario, OtherScenario");

            ScenarioDescription testDescription = new ScenarioDescription("TestScenario");
            ScenarioHandle testHandle = TestScenarioHandle(testDescription);
            testHandle.SigningType = SigningType.TestSignOnly;
            AuthenticodeSigner authenticodeSigner = DefaultAutoMock.Create<AuthenticodeSigner>();
            Assert.IsTrue(authenticodeSigner.Sign(testHandle, TestFiles),
                "Sign did not return true when the scenario was disabled and test signing should fail.");
        }

        [TestMethod]
        public void SignReturnsFalseWhenPrsSignFails()
        {
            DefaultAutoMock.Mock<IAuthenticodeReleaseSign>().
                    Setup(x => x.AuthenticodeSign(It.IsAny<ScenarioHandle>(), It.IsAny<IEnumerable<SignInfo>>())).
                    Returns(false);

            ScenarioDescription testDescription = new ScenarioDescription("TestScenario");
            testDescription.SigningType = SigningType.ReleaseSignAlways;
            ScenarioHandle testHandle = TestScenarioHandle(testDescription);
            DefaultAutoMock.Mock<IScenarioFilterProvider>().
                Setup(x => x.GetScenarios(It.IsAny<string>())).
                Returns(new List<Scenario> { testHandle.Scenario });

            AuthenticodeSigner authenticodeSigner = DefaultAutoMock.Create<AuthenticodeSigner>();
            Assert.IsFalse(authenticodeSigner.Sign(testHandle, TestFiles), "Sign did not return false on PrsSign failing.");
        }

        [TestMethod]
        [ExpectedException(typeof(SignerException))]
        public void SignThrowsExceptionWhenPrsSignBuildConfigured()
        {
            ScenarioDescription testDescription = new ScenarioDescription("TestScenario");
            testDescription.SigningType = SigningType.ReleaseSignBuildConfigured;
            ScenarioHandle testHandle = TestScenarioHandle(testDescription);
            DefaultAutoMock.Mock<IScenarioFilterProvider>().
                Setup(x => x.GetScenarios(It.IsAny<string>())).
                Returns(new List<Scenario> { testHandle.Scenario });
            DefaultAutoMock.Mock<IAuthenticodeReleaseSign>().
                Setup(x => x.IsEnvironmentReleaseSignConfigured()).
                Returns(true);

            AuthenticodeSigner authenticodeSigner = DefaultAutoMock.Create<AuthenticodeSigner>();
            authenticodeSigner.Sign(testHandle, TestFiles);
        }

        [TestMethod]
        public void SignReturnsTrueWhenTestSignOnlyAndBuildConfigured()
        {
            // Release sign should not be called, and if it is, this should configure Sign to fail.
            DefaultAutoMock.Mock<IAuthenticodeReleaseSign>().
                Setup(x => x.AuthenticodeSign(It.IsAny<ScenarioHandle>(), It.IsAny<IEnumerable<SignInfo>>())).
                Returns(false);

            DefaultAutoMock.Mock<IAuthenticodeReleaseSign>().
                Setup(x => x.IsEnvironmentReleaseSignConfigured()).
                Returns(true);
            ScenarioDescription testDescription = new ScenarioDescription("TestScenario");
            testDescription.SigningType = SigningType.TestSignOnly;
            ScenarioHandle testHandle = TestScenarioHandle(testDescription);
            DefaultAutoMock.Mock<IScenarioFilterProvider>().
                Setup(x => x.GetScenarios(It.IsAny<string>())).
                Returns(new List<Scenario> { testHandle.Scenario });

            AuthenticodeSigner authenticodeSigner = DefaultAutoMock.Create<AuthenticodeSigner>();
            Assert.IsTrue(authenticodeSigner.Sign(testHandle, TestFiles), "Sign did not return true on TestSignOnly when build is configured.");
        }

        [TestMethod]
        public void FilterSigningReturnsFalseOnEmptyFilterSet()
        {
            // NULL filters is tested by "SignReturnsTrueWhenPrsSignSucceeds"
            DefaultAutoMock.Mock<IScenarioFilterProvider>().
                Setup(x => x.GetScenarios(It.IsAny<string>())).
                Returns(new List<Scenario>());

            ScenarioDescription testDescription = new ScenarioDescription("TestScenario");
            testDescription.SigningType = SigningType.ReleaseSignAlways;
            ScenarioHandle testHandle = TestScenarioHandle(testDescription);

            AuthenticodeSigner authenticodeSigner = DefaultAutoMock.Create<AuthenticodeSigner>();
            Assert.IsFalse(authenticodeSigner.FilterSigning(testHandle), "Signing filtering on emptry filters");
        }

        [TestMethod]
        public void FilterSigningWhenScenarioInFilterSet()
        {
            ScenarioDescription testDescription = new ScenarioDescription("TestScenario");
            testDescription.SigningType = SigningType.ReleaseSignAlways;
            ScenarioHandle testHandle = TestScenarioHandle(testDescription);

            DefaultAutoMock.Mock<IScenarioFilterProvider>().
                Setup(x => x.GetScenarios(It.IsAny<string>())).
                Returns(new List<Scenario> { testHandle.Scenario });

            AuthenticodeSigner authenticodeSigner = DefaultAutoMock.Create<AuthenticodeSigner>();
            Assert.IsFalse(authenticodeSigner.FilterSigning(testHandle), "Filtering when scenario on filter list should return false");
        }

        [TestMethod]
        public void FilterSigningWhenScenarioNotInFilterSet()
        {
            ScenarioDescription testDescription = new ScenarioDescription("TestScenario");
            testDescription.SigningType = SigningType.ReleaseSignAlways;
            ScenarioHandle testHandle = TestScenarioHandle(testDescription);

            List<Scenario> scenList = new List<Scenario> { new Scenario() {
                    Name = "TestFooScenario",
                    EkuType = "foo",
                    Algorithm = AlgorithmType.Sha1,
                    Hash = HashType.Page
                }};
            DefaultAutoMock.Mock<IScenarioFilterProvider>().
                Setup(x => x.GetScenarios(It.IsAny<string>())).
                Returns(scenList);

            AuthenticodeSigner authenticodeSigner = DefaultAutoMock.Create<AuthenticodeSigner>();
            Assert.IsTrue(authenticodeSigner.FilterSigning(testHandle), "Filtering when scenario not on filter list should return true");
        }

        [TestMethod]
        public void AuthenticodeSignFiltersTestSigningOnConfig()
        {
            DefaultAutoMock.Mock<IAuthenticodeTestSign>().
                    Setup(x => x.AuthenticodeSign(It.IsAny<ScenarioHandle>(), It.IsAny<IEnumerable<SignInfo>>())).
                    Returns(false);
            ScenarioHandle testHandle = TestScenarioHandle();

            List<Scenario> scenList = new List<Scenario> { new Scenario() {
                    Name = "TestFooScenario",
                    EkuType = "foo",
                    Algorithm = AlgorithmType.Sha1,
                    Hash = HashType.Page
                }};
            DefaultAutoMock.Mock<IScenarioFilterProvider>().
                Setup(x => x.GetScenarios(It.IsAny<string>())).
                Returns(scenList);

            AuthenticodeSigner authenticodeSigner = DefaultAutoMock.Create<AuthenticodeSigner>();
            Assert.IsFalse(authenticodeSigner.Sign(testHandle, TestFiles), "Filtering not on so test signing indicates failure.");

            // Register both GetConfigs just in case
            DefaultAutoMock.Mock<IBuildConfigProvider>().
                Setup(x => x.GetConfig(It.IsAny<string>())).
                Returns("unknown");
            DefaultAutoMock.Mock<IBuildConfigProvider>().
                Setup(x => x.GetConfig(It.IsAny<string>(), It.IsAny<string>())).
                Returns("unknown");
            authenticodeSigner = DefaultAutoMock.Create<AuthenticodeSigner>();
            Assert.IsFalse(authenticodeSigner.Sign(testHandle, TestFiles), "Filtering not set to all shoudl not filter test signing.");

            DefaultAutoMock.Mock<IBuildConfigProvider>().
                Setup(x => x.GetConfig(It.IsAny<string>())).
                Returns("all");
            DefaultAutoMock.Mock<IBuildConfigProvider>().
                Setup(x => x.GetConfig(It.IsAny<string>(), It.IsAny<string>())).
                Returns("all");
            authenticodeSigner = DefaultAutoMock.Create<AuthenticodeSigner>();
            Assert.IsTrue(authenticodeSigner.Sign(testHandle, TestFiles), "Filtering not on so test signing indicates failure.");
        }

        [TestMethod]
        public void AuthenticodeSignFiltersPrsSigning()
        {
            DefaultAutoMock.Mock<IAuthenticodeReleaseSign>().
                    Setup(x => x.AuthenticodeSign(It.IsAny<ScenarioHandle>(), It.IsAny<IEnumerable<SignInfo>>())).
                    Returns(false);

            //Set up to fail on release signign but the filtering should cause us to return true
            ScenarioDescription testDescription = new ScenarioDescription("TestScenario");
            testDescription.SigningType = SigningType.ReleaseSignAlways;
            ScenarioHandle testHandle = TestScenarioHandle(testDescription);
            List<Scenario> scenList = new List<Scenario> { new Scenario() {
                    Name = "TestFooScenario",
                    EkuType = "foo",
                    Algorithm = AlgorithmType.Sha1,
                    Hash = HashType.Page
                }};
            DefaultAutoMock.Mock<IScenarioFilterProvider>().
                Setup(x => x.GetScenarios(It.IsAny<string>())).
                Returns(scenList);

            AuthenticodeSigner authenticodeSigner = DefaultAutoMock.Create<AuthenticodeSigner>();
            Assert.IsTrue(authenticodeSigner.Sign(testHandle, TestFiles), "Sign returns true as filtering skips failed release signing");
        }

        [TestMethod]
        public void SignReturnsTrueWhenPrsPerfSimulationMissingMinKey()
        {
            ScenarioDescription testDescription = new ScenarioDescription("TestScenario");
            testDescription.SigningType = SigningType.ReleaseSignAlways;
            ScenarioHandle testHandle = TestScenarioHandle(testDescription);
            List<Scenario> scenList = new List<Scenario> { testHandle.Scenario };
            DefaultAutoMock.Mock<IScenarioFilterProvider>().
                Setup(x => x.GetScenarios(It.IsAny<string>())).
                Returns(scenList);
            AuthenticodeSigner authenticodeSigner = DefaultAutoMock.Create<AuthenticodeSigner>();
            Assert.IsTrue(authenticodeSigner.Sign(testHandle, TestFiles), "Sign did not return true when Prs signing perf missing min key.");
        }

        [TestMethod]
        public void SignReturnsTrueWhenPrsPerfSimulationMissingMaxKey()
        {
            ScenarioDescription testDescription = new ScenarioDescription("TestScenario");
            testDescription.SigningType = SigningType.ReleaseSignAlways;
            ScenarioHandle testHandle = TestScenarioHandle(testDescription);
            List<Scenario> scenList = new List<Scenario> { testHandle.Scenario };
            DefaultAutoMock.Mock<IScenarioFilterProvider>().
                Setup(x => x.GetScenarios(It.IsAny<string>())).
                Returns(scenList);

            AuthenticodeSigner authenticodeSigner = DefaultAutoMock.Create<AuthenticodeSigner>();
            Assert.IsTrue(authenticodeSigner.Sign(testHandle, TestFiles), "Sign did not return true when Prs signing perf missing max key.");
        }

        [TestMethod]
        public void SignReturnsTrueWhenPrsPerfSimulationMissingAllKeys()
        {
            ScenarioDescription testDescription = new ScenarioDescription("TestScenario");
            testDescription.SigningType = SigningType.ReleaseSignAlways;
            ScenarioHandle testHandle = TestScenarioHandle(testDescription);
            List<Scenario> scenList = new List<Scenario> { testHandle.Scenario };
            DefaultAutoMock.Mock<IScenarioFilterProvider>().
                Setup(x => x.GetScenarios(It.IsAny<string>())).
                Returns(scenList);

            AuthenticodeSigner authenticodeSigner = DefaultAutoMock.Create<AuthenticodeSigner>();
            Assert.IsTrue(authenticodeSigner.Sign(testHandle, TestFiles), "Sign did not return true when Prs signing perf missing all keys.");
        }

        [TestMethod]
        public void SignReturnsTrueWhenPrsPerfSimulationMinNonZero()
        {
            ScenarioDescription testDescription = new ScenarioDescription("TestScenario");
            testDescription.SigningType = SigningType.ReleaseSignAlways;
            ScenarioHandle testHandle = TestScenarioHandle(testDescription);
            List<Scenario> scenList = new List<Scenario> { testHandle.Scenario };
            DefaultAutoMock.Mock<IScenarioFilterProvider>().
                Setup(x => x.GetScenarios(It.IsAny<string>())).
                Returns(scenList);

            // Register both GetConfigs just in case
            DefaultAutoMock.Mock<IBuildConfigProvider>().
                Setup(x => x.GetConfig(It.Is((string y) => y.Equals(prsPerfMinKey)))).
                Returns("10");
            DefaultAutoMock.Mock<IBuildConfigProvider>().
                Setup(x => x.GetConfig(It.Is((string y) => y.Equals(prsPerfMinKey)), It.IsAny<string>())).
                Returns("10");
            DefaultAutoMock.Mock<IBuildConfigProvider>().
                Setup(x => x.GetConfig(It.Is((string y) => y.Equals(prsPerfMaxKey)))).
                Returns("0");
            DefaultAutoMock.Mock<IBuildConfigProvider>().
                Setup(x => x.GetConfig(It.Is((string y) => y.Equals(prsPerfMaxKey)), It.IsAny<string>())).
                Returns("0");

            AuthenticodeSigner authenticodeSigner = DefaultAutoMock.Create<AuthenticodeSigner>();
            Assert.IsTrue(authenticodeSigner.Sign(testHandle, TestFiles), "Sign did not return true when Prs signing perf min non zero");
        }

        [TestMethod]
        public void SignReturnsTrueWhenPrsPerfSimulationMaxNonZero()
        {
            ScenarioDescription testDescription = new ScenarioDescription("TestScenario");
            testDescription.SigningType = SigningType.ReleaseSignAlways;
            ScenarioHandle testHandle = TestScenarioHandle(testDescription);
            List<Scenario> scenList = new List<Scenario> { testHandle.Scenario };
            DefaultAutoMock.Mock<IScenarioFilterProvider>().
                Setup(x => x.GetScenarios(It.IsAny<string>())).
                Returns(scenList);

            // Register both GetConfigs just in case
            DefaultAutoMock.Mock<IBuildConfigProvider>().
                Setup(x => x.GetConfig(It.Is((string y) => y.Equals(prsPerfMinKey)))).
                Returns("0");
            DefaultAutoMock.Mock<IBuildConfigProvider>().
                Setup(x => x.GetConfig(It.Is((string y) => y.Equals(prsPerfMinKey)), It.IsAny<string>())).
                Returns("0");
            DefaultAutoMock.Mock<IBuildConfigProvider>().
                Setup(x => x.GetConfig(It.Is((string y) => y.Equals(prsPerfMaxKey)))).
                Returns("10");
            DefaultAutoMock.Mock<IBuildConfigProvider>().
                Setup(x => x.GetConfig(It.Is((string y) => y.Equals(prsPerfMaxKey)), It.IsAny<string>())).
                Returns("10");

            AuthenticodeSigner authenticodeSigner = DefaultAutoMock.Create<AuthenticodeSigner>();
            Assert.IsTrue(authenticodeSigner.Sign(testHandle, TestFiles), "Sign did not return true when Prs signing perf max non zero.");
        }

        [TestMethod]
        public void SignReturnsTrueWhenPrsPerfSimulationMaxLessThanMin()
        {
            DefaultAutoMock.Mock<IAuthenticodeTestSign>().
                    Setup(x => x.AuthenticodeSign(It.IsAny<ScenarioHandle>(), It.IsAny<IEnumerable<SignInfo>>())).
                    Returns(true);
            ScenarioDescription testDescription = new ScenarioDescription("TestScenario");
            testDescription.SigningType = SigningType.ReleaseSignAlways;
            ScenarioHandle testHandle = TestScenarioHandle(testDescription);
            List<Scenario> scenList = new List<Scenario> { testHandle.Scenario };
            DefaultAutoMock.Mock<IScenarioFilterProvider>().
                Setup(x => x.GetScenarios(It.IsAny<string>())).
                Returns(scenList);

            // Register both GetConfigs just in case
            DefaultAutoMock.Mock<IBuildConfigProvider>().
                Setup(x => x.GetConfig(It.Is((string y) => y.Equals(prsPerfMinKey)))).
                Returns("100");
            DefaultAutoMock.Mock<IBuildConfigProvider>().
                Setup(x => x.GetConfig(It.Is((string y) => y.Equals(prsPerfMinKey)), It.IsAny<string>())).
                Returns("100");
            DefaultAutoMock.Mock<IBuildConfigProvider>().
                Setup(x => x.GetConfig(It.Is((string y) => y.Equals(prsPerfMaxKey)))).
                Returns("10");
            DefaultAutoMock.Mock<IBuildConfigProvider>().
                Setup(x => x.GetConfig(It.Is((string y) => y.Equals(prsPerfMaxKey)), It.IsAny<string>())).
                Returns("10");

            AuthenticodeSigner authenticodeSigner = DefaultAutoMock.Create<AuthenticodeSigner>();
            Assert.IsTrue(authenticodeSigner.Sign(testHandle, TestFiles), "Sign did not return true when Prs signing perf max less then min.");

        }
    }
}
