// ----------------------------------------------------------------------------------------
// <copyright file="EsrpSignerTests.cs" company="Microsoft">
//      Copyright (c) Microsoft. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Internal.Windows.Tools.Signing.Razzle.Tests
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Autofac;
    using Autofac.Extras.Moq;
    using Microsoft.Build.Signing;
    using Microsoft.Build.Signing.Razzle;
    using Microsoft.Internal.Windows.Tools.Build.Utilities;
    using Moq;
    using VisualStudio.TestTools.UnitTesting;

    [TestClass]
    [DeploymentItem("TestData\\9996.json")]
    [DeploymentItem("TestData\\auth.json")]
    [DeploymentItem("TestData\\config.json")]
    [DeploymentItem("TestData\\policy.json")]
    [DeploymentItem("TestData\\TestCertificateInfo.xml")]
    [DeploymentItem("TestData\\TestCertificateInfo2.xml")]
    [DeploymentItem("SignerErrors.resx")]
    public sealed class EsrpSignerTests
    {
        private const int FilesCount = 5;

        private const int TestCopsId = 9996;

        private static readonly List<SignInfo> TestSignInfos = new List<SignInfo>();

        private const string FailedResponse = "{\r\n  \"submissionResponses\": [\r\n {\r\n  \"fileStatusDetail\": [\r\n    {\r\n      \"sourceHash\": null,\r\n      \"hashType\": \"sha256\",\r\n      \"destinationHash\": null,\r\n      \"certificateThumbprint\": null,\r\n      \"destinationLocation\": null,\r\n      \"destinationFileSizeInBytes\": 0,\r\n      \"sourceLocation\": \"D:\\\\os\\\\obj\\\\x86fre\\\\temp\\\\8abc64a68aaeae62d8f79e8a660f0ac7\\\\bootable_skus.pl-CIbs\\\\tmp-8mtIe2TI\\\\Microsoft-Windows-CoreSystem-BootableSKU-Drivers-Physical-Package~31bf3856ad364e35~x86~en-US~10.0.20348.1048.cat\"\r\n    }\r\n  ],\r\n  \"operationId\": \"9dc23304-7e02-4795-8b75-09d20cba412f\",\r\n  \"customerCorrelationId\": \"64e60e53-6eba-8002-fee6-cc093949d801\",\r\n  \"statusCode\": \"inprogress\",\r\n  \"errorInfo\": {\r\n    \"code\": \"3136\",\r\n    \"details\": {\r\n      \"exception\": \"ESRP client terminated processing because of session timeout\"\r\n    },\r\n    \"innerError\": null\r\n  }\r\n}\r\n ],\r\n  \"esrpClientSessionGuid\": \"2db21c14-db12-4211-9904-844b0b6f20a0\",\r\n \"version\": \"1.0.0\"\r\n}\r\n";

        private const string DefaultEsrpClientTestFolder = "stuff";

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

            handle.PrsId.Id = TestCopsId;

            return handle;
        }

        private static string NtTreeTempFolder { get; set; }
        private static string ObjectRootTempFolder { get; set; }
        private static string SdxRootTempFolder { get; set; }

        private static string DeployementDirectory { get; set;  }

        [ClassInitialize]
        public static void ClassInitialize(TestContext context)
        {
            DeployementDirectory = context.DeploymentDirectory;

            // Make a temp folders
            NtTreeTempFolder = LongPath.GetFullPath(LongPath.Combine(context.TestRunDirectory, TestConstants.NtTreeEnv));
            LongDirectory.CreateDirectory(NtTreeTempFolder);

            ObjectRootTempFolder = LongPath.GetFullPath(LongPath.Combine(context.TestRunDirectory, TestConstants.ObjectRootEnv));
            LongDirectory.CreateDirectory(ObjectRootTempFolder);

            SdxRootTempFolder = LongPath.GetFullPath(LongPath.Combine(context.TestRunDirectory, TestConstants.SdxRootEnv));
            LongDirectory.CreateDirectory(SdxRootTempFolder);

            // Point _NTTREE at the test temp folder so that SignInfo creation doesn't fail
            Environment.SetEnvironmentVariable(TestConstants.NtTreeEnv, NtTreeTempFolder);
            Environment.SetEnvironmentVariable(TestConstants.ObjectRootEnv, ObjectRootTempFolder);
            Environment.SetEnvironmentVariable(TestConstants.SdxRootEnv, SdxRootTempFolder);

            // Create temp files for signing.
            for (int i = 0; i <= FilesCount; i++)
            {
                string tempFile = LongPath.Combine(SdxRootTempFolder, LongPath.GetTempFileName());
                LongFile.WriteAllText(tempFile, "PrsSignTests file.");
                TestSignInfos.Add(new SignInfo(tempFile));
            }
            {
                string tempFile = LongPath.Combine(SdxRootTempFolder, LongPath.GetTempFileName() + ".appx");
                LongFile.WriteAllText(tempFile, "PrsSignTests file.");
                TestSignInfos.Add(new SignInfo(tempFile));
            }
        }

        [ClassCleanup]
        public static void ClassCleanup()
        {
            if (LongDirectory.Exists(NtTreeTempFolder))
            {
                LongDirectory.Delete(NtTreeTempFolder, true);
            }
            if (LongDirectory.Exists(ObjectRootTempFolder))
            {
                LongDirectory.Delete(ObjectRootTempFolder, true);
            }
            if (LongDirectory.Exists(SdxRootTempFolder))
            {
                LongDirectory.Delete(SdxRootTempFolder, true);
            }
        }

        private static AutoMock BaseAutoMock;

        [TestInitialize]
        public void TestInitialize()
        {
            BaseAutoMock = GetMockWithDefaultPolicyRegistrations();
        }

        [TestCleanup]
        public void TestCleanup()
        {
            if (LongDirectory.Exists(DefaultEsrpClientTestFolder))
            {
                LongDirectory.Delete(DefaultEsrpClientTestFolder, true);
            }
        }

        private AutoMock GetMockWithDefaultPolicyRegistrations()
        {
            AutoMock mock = AutoMock.GetLoose();

            // Setup both the single param and double param versions just in case
            mock.Mock<IBuildConfigProvider>()
                .Setup(x => x.GetConfig(It.Is<string>(y => y.Equals(EsrpSigner.EsrpClientMaxAttemptsConfigKey))))
                .Returns(TestConstants.MaxAttempts.ToString());
            mock.Mock<IBuildConfigProvider>()
                .Setup(x => x.GetConfig(It.Is<string>(y => y.Equals(EsrpSigner.EsrpClientMaxAttemptsConfigKey)), It.IsAny<string>()))
                .Returns(TestConstants.MaxAttempts.ToString());

            mock.Mock<IBuildConfigProvider>()
                .Setup(x => x.GetConfig(It.Is<string>(y => y.Equals(EsrpSigner.PrsMaxRetryWaitConfigKey))))
                .Returns(TestConstants.MaxRetryWaitTime.ToString());
            mock.Mock<IBuildConfigProvider>()
                .Setup(x => x.GetConfig(It.Is<string>(y => y.Equals(EsrpSigner.PrsMaxRetryWaitConfigKey)), It.IsAny<string>()))
                .Returns(TestConstants.MaxRetryWaitTime.ToString());

            mock.Mock<IBuildConfigProvider>()
                .Setup(x => x.GetConfig(It.Is<string>(y => y.Equals(EsrpSigner.PrsMinRetryWaitConfigKey))))
                .Returns(TestConstants.MinRetryWaitTime.ToString());
            mock.Mock<IBuildConfigProvider>()
                .Setup(x => x.GetConfig(It.Is<string>(y => y.Equals(EsrpSigner.PrsMinRetryWaitConfigKey)), It.IsAny<string>()))
                .Returns(TestConstants.MinRetryWaitTime.ToString());

            mock.Mock<IBuildConfigProvider>()
                .Setup(x => x.GetConfig(It.Is<string>(y => y.Equals(EsrpSigner.EsrpClientPerformanceTargetConfigKey))))
                .Returns(TestConstants.EsrpClientPerformanceTargetConfigKey.ToString());
            mock.Mock<IBuildConfigProvider>()
                .Setup(x => x.GetConfig(It.Is<string>(y => y.Equals(EsrpSigner.EsrpClientPerformanceTargetConfigKey)), It.IsAny<string>()))
                .Returns(TestConstants.EsrpClientPerformanceTargetConfigKey.ToString());

            mock.Mock<IProcessExecutor>()
                .Setup(x => x.Execute(It.IsAny<Action<string>>(), It.IsAny<string>(), It.IsAny<string>()))
                .Returns((Action<string> x, string y, string z) => new ProcessResult(y, z, 0, new ProcessOutput()));

            mock.Mock<ICertificateFileAndStoreWrapper>();

            string temp = Environment.GetEnvironmentVariable("TEMP");
            mock.Mock<ISigningToolsPathProvider>()
                .Setup(x => x.SignToolPath())
                .Returns(LongPath.Combine(temp, "signtool.exe"));
            mock.Mock<ISigningToolsPathProvider>()
                .Setup(x => x.CoseSignToolPath())
                .Returns(LongPath.Combine(temp, "cosesigntool.exe"));
            mock.Mock<ISigningToolsPathProvider>()
                .Setup(x => x.NugetExePath())
                .Returns(LongPath.Combine(temp, "nuget.exe"));
            mock.Mock<ISigningToolsPathProvider>()
                .Setup(x => x.VsixSignToolPath())
                .Returns(LongPath.Combine(temp, "vsixsigntool.exe"));
            mock.Mock<ISigningToolsPathProvider>()
                .Setup(x => x.EsrpClientPath())
                .Returns(LongPath.Combine(temp, "esrpclient.exe"));

            return mock;
        }

        /// <summary>
        /// The container will be unable to be built unless all named parameters are provided. This helps fill in the unused ones
        /// </summary>
        private NamedParameter[] ConstructorParameters(
            string esrpFailedLogPath = null,
            string esrpPerformanceLogPath = null,
            string esrpConfigPath = null)
        {
            return new NamedParameter[] 
            {
                    new NamedParameter("esrpFailedLogPath", esrpFailedLogPath ?? DefaultEsrpClientTestFolder),
                    new NamedParameter("esrpPerformanceLogPath", esrpPerformanceLogPath ?? DefaultEsrpClientTestFolder),
                    new NamedParameter("esrpConfigPath", esrpConfigPath ?? DefaultEsrpClientTestFolder),
            };
        }

        private ProcessResult FailAndWriteEsrpLogs(string command, string arguments,
            out string outputLog, out string responseLog, bool writeResponseLog = false)
        {
            outputLog = string.Empty;
            responseLog = string.Empty;

            var bits = arguments.Split(' ');
            for (var index = 0; index < bits.Length; index++)
            {
                if (bits[index].EqualsIgnoreCase("-f"))
                {
                    string filePath = bits[index + 1];
                    LongFile.WriteAllText(filePath, "2022-04-07T14:20:52.0896553Z:Error: Exception");
                    outputLog = filePath;
                }
                else if (writeResponseLog && string.Equals(bits[index], "-o", StringComparison.InvariantCultureIgnoreCase))
                {
                    string filePath = bits[index + 1];
                    LongFile.WriteAllText(filePath, FailedResponse);
                    responseLog = filePath;
                }
            }
            return new ProcessResult(command, arguments, -1, new ProcessOutput());
        }

        private string ConfigurePolicyFragmentsAndGetFolder()
        {
            var testPolicyFile = LongPath.ChangeExtension(TestCopsId.ToString(), ".json");
            var destinationPath = LongPath.Combine(SdxRootTempFolder, testPolicyFile);
            LongFile.Copy(testPolicyFile, destinationPath, true);

            LongFile.Copy(TestConstants.AuthJson, LongPath.Combine(SdxRootTempFolder, TestConstants.AuthJson), true);
            LongFile.Copy(TestConstants.ConfigJson, LongPath.Combine(SdxRootTempFolder, TestConstants.ConfigJson), true);
            LongFile.Copy(TestConstants.PolicyJson, LongPath.Combine(SdxRootTempFolder, TestConstants.PolicyJson), true);

            return SdxRootTempFolder;
        }

        public void Holder()
        {
            using (AutoMock mock = GetMockWithDefaultPolicyRegistrations())
            {
                EsrpSigner esrpSigner = mock.Create<EsrpSigner>();
            }
        }

        
        [TestMethod]
        public void AuthenticationJsonDefault()
        {
            EsrpSigner esrpSigner = BaseAutoMock.Create<EsrpSigner>(ConstructorParameters(esrpConfigPath: ConfigurePolicyFragmentsAndGetFolder()));

            var testAuthPath = esrpSigner.EsrpClientAuthenticationJsonFileName();
            Assert.IsTrue(testAuthPath.StartsWith(esrpSigner.EsrpConfigPath), FormattableString.Invariant($"'{testAuthPath}' starts with {esrpSigner.EsrpConfigPath} path"));
            var fileName = "auth.json";
            Assert.IsTrue(testAuthPath.EndsWith(fileName), FormattableString.Invariant($"'{testAuthPath}' ends with {fileName}"));
        }

        [TestMethod]
        public void AuthenticationJsonOverride()
        {
            var fileName = "fluffy.json";
            BaseAutoMock.Mock<IBuildConfigProvider>().
                Setup(x => x.GetConfig(It.Is<string>(y => y.Equals(EsrpSigner.EsrpClientAuthenticationConfigKey)))).
                Returns(fileName);
            BaseAutoMock.Mock<IBuildConfigProvider>().
                Setup(x => x.GetConfig(It.Is<string>(y => y.Equals(EsrpSigner.EsrpClientAuthenticationConfigKey)), It.IsAny<string>())).
                Returns(fileName);

            EsrpSigner esrpSigner = BaseAutoMock.Create<EsrpSigner>(ConstructorParameters(esrpConfigPath: ConfigurePolicyFragmentsAndGetFolder()));
            var testAuthPath = esrpSigner.EsrpClientAuthenticationJsonFileName();
            Assert.AreEqual(testAuthPath, fileName);
        }

        [TestMethod]
        public void AuthenticodeSignReturnsTrueWhenSigningSucceeds()
        {
            EsrpSigner esrpSigner = BaseAutoMock.Create<EsrpSigner>(ConstructorParameters(esrpConfigPath: ConfigurePolicyFragmentsAndGetFolder()));
            Assert.IsTrue(esrpSigner.AuthenticodeSign(TestHandle(), TestSignInfos), "Sign did not return true on AuthenticodeSign.AuthenticodeSign succeeding.");
        }

        [TestMethod]
        public void AuthenticodeSignReturnsFalseWhenSigningFails()
        {
            string outputPath = string.Empty;
            string responsePath = string.Empty;

            BaseAutoMock.Mock<IProcessExecutor>().
                    Setup(x => x.Execute(It.IsAny<Action<string>>(), It.IsAny<string>(), It.IsAny<string>())).
                    Returns((Action<string> x, string y, string z) => 
                    FailAndWriteEsrpLogs(y, z, out outputPath, out responsePath));

            EsrpSigner esrpSigner = BaseAutoMock.Create<EsrpSigner>(ConstructorParameters(esrpConfigPath: ConfigurePolicyFragmentsAndGetFolder()));
            Assert.IsFalse(esrpSigner.AuthenticodeSign(TestHandle(), TestSignInfos), "Sign did not return false on EsrpSigner.AuthenticodeSign failing.");
            Assert.IsTrue(LongDirectory.Exists(esrpSigner.EsrpFailedLogPath), "Log file folder does not exist.");
            var expectedOutputLogPath = LongPath.Combine(esrpSigner.EsrpFailedLogPath, LongPath.GetFileName(outputPath));
            Assert.IsTrue(LongFile.Exists(expectedOutputLogPath), "EsrpClient output log does not exist.");
            Assert.IsTrue(string.IsNullOrEmpty(responsePath));
        }

        [TestMethod]
        public void AuthenticodeSignReturnsFalseWhenSigningFailsAndGeneratesResponseLog()
        {
            string outputPath = string.Empty;
            string responsePath = string.Empty;

            BaseAutoMock.Mock<IProcessExecutor>().
                    Setup(x => x.Execute(It.IsAny<Action<string>>(), It.IsAny<string>(), It.IsAny<string>())).
                    Returns((Action<string> x, string y, string z) => 
                        FailAndWriteEsrpLogs(y, z, out outputPath, out responsePath, true));

            EsrpSigner esrpSigner = BaseAutoMock.Create<EsrpSigner>(ConstructorParameters(esrpConfigPath: ConfigurePolicyFragmentsAndGetFolder()));
            Assert.IsFalse(esrpSigner.AuthenticodeSign(TestHandle(), TestSignInfos), "Sign did not return false on EsrpSigner.AuthenticodeSign failing.");
            Assert.IsTrue(LongDirectory.Exists(esrpSigner.EsrpFailedLogPath), "Log file folder does not exist.");
            var expectedOutputLogPath = LongPath.Combine(esrpSigner.EsrpFailedLogPath, LongPath.GetFileName(outputPath));
            var expectedResponseLogPath = LongPath.Combine(esrpSigner.EsrpFailedLogPath, LongPath.GetFileName(responsePath));
            Assert.IsTrue(LongFile.Exists(expectedOutputLogPath), "EsrpClient output log does not exist.");
            Assert.IsTrue(LongFile.Exists(expectedResponseLogPath), "EsrpClient response log does not exist.");
        }

        [TestMethod]
        public void AuthenticodeSignReturnsFalseWhenSigningFailsAndCreatesCertsChainLog()
        {
            // Arrange
            BaseAutoMock.Mock<IProcessExecutor>().
                    Setup(x => x.Execute(It.IsAny<Action<string>>(), It.IsAny<string>(), It.IsAny<string>())).
                    Returns((Action<string> x, string y, string z) => new ProcessResult(y, z, -1, new ProcessOutput()));
            EsrpSigner esrpSigner = BaseAutoMock.Create<EsrpSigner>(ConstructorParameters(esrpConfigPath: ConfigurePolicyFragmentsAndGetFolder()));
            
            // Act and Assert
            Assert.IsFalse(esrpSigner.AuthenticodeSign(TestHandle(), TestSignInfos), "Sign did not return false on EsrpSigner.AuthenticodeSign failing.");
            IEnumerable<string> files = LongDirectory.EnumerateFiles(esrpSigner.EsrpFailedLogPath, "AuthFileCertsChainLog_*");
            Assert.IsTrue(files.Count() == 1);
        }

        [TestMethod]
        public void AuthenticodeSignReturnsTrueWhenFailThenPassOnRetry()
        {
            BaseAutoMock.Mock<IProcessExecutor>().
                    SetupSequence(x => x.Execute(It.IsAny<Action<string>>(), It.IsAny<string>(), It.IsAny<string>()))
                    .Returns(new ProcessResult(string.Empty, string.Empty, -1, new ProcessOutput()))
                    .Returns(new ProcessResult(string.Empty, string.Empty, 0, new ProcessOutput()));

            EsrpSigner esrpSigner = BaseAutoMock.Create<EsrpSigner>(ConstructorParameters(esrpConfigPath: ConfigurePolicyFragmentsAndGetFolder()));
            Assert.IsTrue(esrpSigner.AuthenticodeSign(TestHandle(), TestSignInfos), "Sign did not return true on EsrpSigner.AuthenticodeSign succeeding.");
        }

        [TestMethod]
        public void StrongNameSignReturnsTrueWhenSigningSucceeds()
        {
            EsrpSigner esrpSigner = BaseAutoMock.Create<EsrpSigner>(ConstructorParameters(esrpConfigPath: ConfigurePolicyFragmentsAndGetFolder()));
            Assert.IsTrue(esrpSigner.StrongNameSign(TestCopsId, TestSignInfos), "Sign did not return true on EsrpSigner.StrongNameSign succeeding.");
        }

        [TestMethod]
        public void StrongNameSignReturnsFalseWhenSigningFails()
        {
            string outputPath = string.Empty;
            string responsePath = string.Empty;

            BaseAutoMock.Mock<IProcessExecutor>().
                    Setup(x => x.Execute(It.IsAny<Action<string>>(), It.IsAny<string>(), It.IsAny<string>())).
                    Returns((Action<string> x, string y, string z) => 
                    FailAndWriteEsrpLogs(y, z, out outputPath, out responsePath));

            EsrpSigner esrpSigner = BaseAutoMock.Create<EsrpSigner>(ConstructorParameters(esrpConfigPath: ConfigurePolicyFragmentsAndGetFolder()));

            Assert.IsFalse(esrpSigner.StrongNameSign(TestCopsId, TestSignInfos), "Sign did not return false on EsrpSigner.StrongNameSign failing.");
            Assert.IsTrue(LongDirectory.Exists(esrpSigner.EsrpFailedLogPath), "Log file folder does not exist.");
            var expectedOutputLogPath = LongPath.Combine(esrpSigner.EsrpFailedLogPath, LongPath.GetFileName(outputPath));
            Assert.IsTrue(LongFile.Exists(expectedOutputLogPath), "EsrpClient output log does not exist.");
            Assert.IsTrue(string.IsNullOrEmpty(responsePath));
        }

        [TestMethod]
        public void StrongNameSignReturnsTrueWhenFailThenPassOnRetry()
        {
            BaseAutoMock.Mock<IProcessExecutor>().
                    SetupSequence(x => x.Execute(It.IsAny<Action<string>>(), It.IsAny<string>(), It.IsAny<string>()))
                    .Returns(new ProcessResult(string.Empty, string.Empty, -1, new ProcessOutput()))
                    .Returns(new ProcessResult(string.Empty, string.Empty, 0, new ProcessOutput()));

            EsrpSigner esrpSigner = BaseAutoMock.Create<EsrpSigner>(ConstructorParameters(esrpConfigPath: ConfigurePolicyFragmentsAndGetFolder()));

            Assert.IsTrue(esrpSigner.StrongNameSign(TestCopsId, TestSignInfos), "Sign did not return true on EsrpSigner.StrongNameSign succeeding.");
        }

        [TestMethod]
        public void EsrpClientRetryBuildConfigurable()
        {
            var expectedValue = 42;

            BaseAutoMock.Mock<IBuildConfigProvider>().
                Setup(x => x.GetConfig(It.Is<string>(y => y.Equals(EsrpSigner.EsrpClientMaxAttemptsConfigKey)))).
                Returns(expectedValue.ToString());
            BaseAutoMock.Mock<IBuildConfigProvider>().
                Setup(x => x.GetConfig(It.Is<string>(y => y.Equals(EsrpSigner.EsrpClientMaxAttemptsConfigKey)), It.IsAny<string>())).
                Returns(expectedValue.ToString());

            EsrpSigner esrpSigner = BaseAutoMock.Create<EsrpSigner>(ConstructorParameters());
            Assert.AreEqual(esrpSigner.EsrpMaxAttempts, expectedValue);
        }

        [TestMethod]
        public void EsrpSignerMaxRetryWaitBuildConfigurable()
        {
            var expectedValue = 42;
            BaseAutoMock.Mock<IBuildConfigProvider>().
                Setup(x => x.GetConfig(It.Is<string>(y => y.Equals(EsrpSigner.PrsMaxRetryWaitConfigKey)))).
                Returns(expectedValue.ToString());
            BaseAutoMock.Mock<IBuildConfigProvider>().
                Setup(x => x.GetConfig(It.Is<string>(y => y.Equals(EsrpSigner.PrsMaxRetryWaitConfigKey)), It.IsAny<string>())).
                Returns(expectedValue.ToString());

            EsrpSigner esrpSigner = BaseAutoMock.Create<EsrpSigner>(ConstructorParameters());
            Assert.AreEqual(esrpSigner.MaxRetryWaitSeconds, expectedValue);
        }

        [TestMethod]
        public void EsrpMinRetryWaitBuildConfigurable()
        {
            var expectedValue = 42;
            BaseAutoMock.Mock<IBuildConfigProvider>().
                Setup(x => x.GetConfig(It.Is<string>(y => y.Equals(EsrpSigner.PrsMinRetryWaitConfigKey)))).
                Returns(expectedValue.ToString());
            BaseAutoMock.Mock<IBuildConfigProvider>().
                Setup(x => x.GetConfig(It.Is<string>(y => y.Equals(EsrpSigner.PrsMinRetryWaitConfigKey)), It.IsAny<string>())).
                Returns(expectedValue.ToString());

            EsrpSigner esrpSigner = BaseAutoMock.Create<EsrpSigner>(ConstructorParameters());
            Assert.AreEqual(esrpSigner.MinRetryWaitSeconds, expectedValue);
        }

        [TestMethod]
        public void EsrpPerformanceGoalBuildConfigurable()
        {
            var expectedValue = TimeSpan.FromSeconds(30);
            BaseAutoMock.Mock<IBuildConfigProvider>().
                Setup(x => x.GetConfig(It.Is<string>(y => y.Equals(EsrpSigner.EsrpClientPerformanceTargetConfigKey)))).
                Returns(expectedValue.ToString());
            BaseAutoMock.Mock<IBuildConfigProvider>().
                Setup(x => x.GetConfig(It.Is<string>(y => y.Equals(EsrpSigner.EsrpClientPerformanceTargetConfigKey)), It.IsAny<string>())).
                Returns(expectedValue.ToString());

            EsrpSigner esrpSigner = BaseAutoMock.Create<EsrpSigner>(ConstructorParameters());
            Assert.AreEqual(esrpSigner.EsrpPerformanceTarget, expectedValue);
        }

        [TestMethod]
        public void EsrpEnabledFalseOnZeroLoad()
        {
            BaseAutoMock.Mock<IBuildConfigProvider>().
                    Setup(x => x.GetConfig(It.Is<string>(y => y.Equals(EsrpSigner.EsrpClientFlightLoadConfigKey)))).
                    Returns("0");
            BaseAutoMock.Mock<IBuildConfigProvider>().
                Setup(x => x.GetConfig(It.Is<string>(y => y.Equals(EsrpSigner.EsrpClientFlightLoadConfigKey)), It.IsAny<string>())).
                Returns("0");

            EsrpSigner esrpSigner = BaseAutoMock.Create<EsrpSigner>(ConstructorParameters());
            Assert.IsFalse(esrpSigner.EsrpEnabled(SigningType.FlightSignAlways));
        }

        [TestMethod]
        public void EsrpEnabledTrueOnNonZeroLoad()
        {
            // Use a value here 0 < x <= 100 to enable esrp
            BaseAutoMock.Mock<IBuildConfigProvider>().
                Setup(x => x.GetConfig(It.Is<string>(y => y.Equals(EsrpSigner.EsrpClientFlightLoadConfigKey)))).
                Returns("23");
            BaseAutoMock.Mock<IBuildConfigProvider>().
                Setup(x => x.GetConfig(It.Is<string>(y => y.Equals(EsrpSigner.EsrpClientFlightLoadConfigKey)), It.IsAny<string>())).
                Returns("23");
            EsrpSigner esrpSigner = BaseAutoMock.Create<EsrpSigner>(ConstructorParameters());
            Assert.IsTrue(esrpSigner.EsrpEnabled(SigningType.FlightSignAlways));
        }

        [TestMethod]
        public void EsrpEnabledFalseOnTestSigning()
        {
            BaseAutoMock.Mock<IBuildConfigProvider>().
                    Setup(x => x.GetConfig(It.Is<string>(y => y.Equals(EsrpSigner.EsrpClientFlightLoadConfigKey)))).
                    Returns("23");
            BaseAutoMock.Mock<IBuildConfigProvider>().
                Setup(x => x.GetConfig(It.Is<string>(y => y.Equals(EsrpSigner.EsrpClientFlightLoadConfigKey)), It.IsAny<string>())).
                Returns("23");

            EsrpSigner esrpSigner = BaseAutoMock.Create<EsrpSigner>(ConstructorParameters());
            Assert.IsFalse(esrpSigner.EsrpEnabled(SigningType.TestSignOnly));
        }

        [TestMethod]
        [DeploymentItem("TestData\\9996.json")]
        public void EsrpLoadPolicyFragmentFileFound()
        {
            EsrpSigner esrpSigner = BaseAutoMock.Create<EsrpSigner>(ConstructorParameters(esrpConfigPath: DeployementDirectory));
            var policyFragment = esrpSigner.LoadPolicyFragment(9996);
        }

        [TestMethod]
        [ExpectedException(typeof(System.IO.FileNotFoundException))]
        public void EsrpLoadPolicyFragmentFileNotFound()
        {
            EsrpSigner esrpSigner = BaseAutoMock.Create<EsrpSigner>(ConstructorParameters(esrpConfigPath: DeployementDirectory));
            var policyFragment = esrpSigner.LoadPolicyFragment(123);
        }

        [TestMethod]
        [DeploymentItem("TestData\\9996.json")]
        public void EsrpStaticSigningDataPaths()
        {
            EsrpSigner esrpSigner = BaseAutoMock.Create<EsrpSigner>(ConstructorParameters(esrpConfigPath: DeployementDirectory));

            var policyFragment = esrpSigner.LoadPolicyFragment(9996);
            var staticSigningData = EsrpSigner.GenerateStaticSigningData(policyFragment, false, TestSignInfos);
            Assert.IsNotNull(staticSigningData);

            foreach (var batch in staticSigningData.SignBatches)
            {
                foreach (var signRequestFiles in batch.SignRequestFiles)
                {
                    Assert.IsFalse(signRequestFiles.SourceLocation.StartsWith(@"\\?\"));
                }
            }
        }

        [TestMethod]
        [DeploymentItem("TestData\\9996.json")]
        public void EsrpStaticSigningDataContextDataContainsBuildGuidAndBuildBranchInfo()
        {
            try
            {
                Environment.SetEnvironmentVariable(EsrpSigner.WbaBuildBranchEnv, "building/rs5_release_svc_prod1/191021-0243");
                Environment.SetEnvironmentVariable(EsrpSigner.WbaBuildGuidEnv, Guid.NewGuid().ToString());

                EsrpSigner esrpSigner = BaseAutoMock.Create<EsrpSigner>(ConstructorParameters(esrpConfigPath: DeployementDirectory));
                var policyFragment = esrpSigner.LoadPolicyFragment(9996);
                var staticSigningData = EsrpSigner.GenerateStaticSigningData(policyFragment, false, TestSignInfos);

                Assert.IsNotNull(staticSigningData);
                Assert.IsNotNull(staticSigningData.ContextData);
                Assert.AreEqual(Environment.GetEnvironmentVariable(EsrpSigner.WbaBuildGuidEnv), staticSigningData.ContextData[EsrpSigner.WbaBuildGuidEnv]);
                Assert.AreEqual(Environment.GetEnvironmentVariable(EsrpSigner.WbaBuildBranchEnv), staticSigningData.ContextData[EsrpSigner.WbaBuildBranchEnv]);
            }
            finally
            {
                Environment.SetEnvironmentVariable(EsrpSigner.WbaBuildBranchEnv, null);
                Environment.SetEnvironmentVariable(EsrpSigner.WbaBuildGuidEnv, null);
            }
        }

        [TestMethod]
        [DeploymentItem("TestData\\9996.json")]
        public void EsrpStaticSigningDataContextDataWhenBuildGuidAndBuildBranchAreEmpty()
        {
            EsrpSigner esrpSigner = BaseAutoMock.Create<EsrpSigner>(ConstructorParameters(esrpConfigPath: DeployementDirectory));
            var policyFragment = esrpSigner.LoadPolicyFragment(9996);
            var staticSigningData = EsrpSigner.GenerateStaticSigningData(policyFragment, false, TestSignInfos);

            Assert.IsNotNull(staticSigningData);
            Assert.IsNotNull(staticSigningData.ContextData);
            Assert.IsFalse(staticSigningData.ContextData.ContainsKey(EsrpSigner.WbaBuildGuidEnv));
            Assert.IsFalse(staticSigningData.ContextData.ContainsKey(EsrpSigner.WbaBuildBranchEnv));
        }

        [TestMethod]
        [DeploymentItem("TestData\\9996.json")]
        public void EsrpStaticSigningDataContextDataWhenBuildGuidAndBuildBranchAreNotSet()
        {
            EsrpSigner esrpSigner = BaseAutoMock.Create<EsrpSigner>(ConstructorParameters(esrpConfigPath: DeployementDirectory));
            var policyFragment = esrpSigner.LoadPolicyFragment(9996);
            var staticSigningData = EsrpSigner.GenerateStaticSigningData(policyFragment, false, TestSignInfos);

            Assert.IsNotNull(staticSigningData);
            Assert.IsNotNull(staticSigningData.ContextData);
            Assert.IsFalse(staticSigningData.ContextData.ContainsKey(EsrpSigner.WbaBuildGuidEnv));
            Assert.IsFalse(staticSigningData.ContextData.ContainsKey(EsrpSigner.WbaBuildBranchEnv));
        }

        [TestMethod]
        [DeploymentItem("TestData\\9996.json")]
        public void EsrpStaticSigningDataContextDataWhenBuildGuidIsSetAndBuildBranchIsNotSet()
        {
            try
            {
                Environment.SetEnvironmentVariable(EsrpSigner.WbaBuildGuidEnv, Guid.NewGuid().ToString());
                EsrpSigner esrpSigner = BaseAutoMock.Create<EsrpSigner>(ConstructorParameters(esrpConfigPath: DeployementDirectory));
                var policyFragment = esrpSigner.LoadPolicyFragment(9996);
                var staticSigningData = EsrpSigner.GenerateStaticSigningData(policyFragment, false, TestSignInfos);

                Assert.IsNotNull(staticSigningData);
                Assert.IsNotNull(staticSigningData.ContextData);
                Assert.AreEqual(Environment.GetEnvironmentVariable(EsrpSigner.WbaBuildGuidEnv), staticSigningData.ContextData[EsrpSigner.WbaBuildGuidEnv]);
                Assert.IsFalse(staticSigningData.ContextData.ContainsKey(EsrpSigner.WbaBuildBranchEnv));
            }
            finally
            {
                Environment.SetEnvironmentVariable(EsrpSigner.WbaBuildGuidEnv, null);
            }
        }

        [TestMethod]
        [DeploymentItem("TestData\\9996.json")]
        public void EsrpStaticSigningDataContextDataWhenBuildGuidIsEmptyAndBuildBranchIsSet()
        {
            try
            {
                Environment.SetEnvironmentVariable(EsrpSigner.WbaBuildBranchEnv, "building/rs5_release_svc_prod1/191021-0243");
                EsrpSigner esrpSigner = BaseAutoMock.Create<EsrpSigner>(ConstructorParameters(esrpConfigPath: DeployementDirectory));
                var policyFragment = esrpSigner.LoadPolicyFragment(9996);
                var staticSigningData = EsrpSigner.GenerateStaticSigningData(policyFragment, false, TestSignInfos);

                Assert.IsNotNull(staticSigningData);
                Assert.IsNotNull(staticSigningData.ContextData);
                Assert.IsFalse(staticSigningData.ContextData.ContainsKey(EsrpSigner.WbaBuildGuidEnv));
                Assert.AreEqual(Environment.GetEnvironmentVariable(EsrpSigner.WbaBuildBranchEnv), staticSigningData.ContextData[EsrpSigner.WbaBuildBranchEnv]);
            }
            finally
            {
                Environment.SetEnvironmentVariable(EsrpSigner.WbaBuildBranchEnv, null);
            }
        }

        [TestMethod]
        [DeploymentItem("TestData\\655021506.json")]
        public void EsrpStaticSigningDataDestinationPathWhenP7SignOperation()
        {
            EsrpSigner esrpSigner = BaseAutoMock.Create<EsrpSigner>(ConstructorParameters(esrpConfigPath: DeployementDirectory));
            var policyFragment = esrpSigner.LoadPolicyFragment(655021506);
            var staticSigningData = EsrpSigner.GenerateStaticSigningData(policyFragment, false, TestSignInfos);

            Assert.IsNotNull(staticSigningData);
            Assert.AreEqual(1, staticSigningData.SignBatches.Length, "Number of SigningBatches");
            foreach (var signRequestFiles in staticSigningData.SignBatches[0].SignRequestFiles)
            {
                Assert.AreEqual(".p7", System.IO.Path.GetExtension(signRequestFiles.DestinationLocation));
            }
        }

        [TestMethod]
        [DeploymentItem("TestData\\901000000002.json")]
        public void EsrpStaticSigningDataDestinationPathWhenCoseSignOperation()
        {
            EsrpSigner esrpSigner = BaseAutoMock.Create<EsrpSigner>(ConstructorParameters(esrpConfigPath: DeployementDirectory));
            var policyFragment = esrpSigner.LoadPolicyFragment(901000000002);
            var staticSigningData = EsrpSigner.GenerateStaticSigningData(policyFragment, false, TestSignInfos);

            Assert.IsNotNull(staticSigningData);
            Assert.AreEqual(1, staticSigningData.SignBatches.Length, "Number of SigningBatches");
            foreach(var signRequestFiles in staticSigningData.SignBatches[0].SignRequestFiles)
            {
                Assert.AreEqual(".cose", System.IO.Path.GetExtension(signRequestFiles.DestinationLocation));
            }
        }

        [TestMethod]
        [DeploymentItem("TestData\\20052.json")]
        public void EsrpDynamicSigningDataReplacesSubjectName()
        {
            EsrpSigner esrpSigner = BaseAutoMock.Create<EsrpSigner>(ConstructorParameters(esrpConfigPath: DeployementDirectory));
            var subjectName = "fluffy_bunny";
            var policyFragment = esrpSigner.LoadPolicyFragment(20052);
            var dynamicSigningData = EsrpSigner.GenerateDynamicSigningData(policyFragment, subjectName, false, TestSignInfos);
            Assert.IsNotNull(dynamicSigningData);

            foreach (var batch in dynamicSigningData.SignBatches)
            {
                foreach (var operation in batch.SigningInfo.Operations)
                {
                    Assert.IsTrue(operation.CertSubjectName.EqualsIgnoreCase(subjectName));
                }
            }
        }

        [TestMethod]
        [DeploymentItem("TestData\\20052.json")]
        public void EsrpDynamicSigningDataPaths()
        {
            EsrpSigner esrpSigner = BaseAutoMock.Create<EsrpSigner>(ConstructorParameters(esrpConfigPath: DeployementDirectory));
            var policyFragment = esrpSigner.LoadPolicyFragment(20052);
            var dynamicSigningData = EsrpSigner.GenerateDynamicSigningData(policyFragment, "subject_name", false, TestSignInfos);
            Assert.IsNotNull(dynamicSigningData);

            foreach (var batch in dynamicSigningData.SignBatches)
            {
                foreach (var signRequestFiles in batch.SignRequestFiles)
                {
                    Assert.IsFalse(signRequestFiles.SourceLocation.StartsWith(@"\\?\"));
                }
            }
        }

        [TestMethod]
        [DeploymentItem("TestData\\20052.json")]
        public void EsrpDynamicSigningDataContextDataContainsBuildGuidAndBuildBranchInfo()
        {
            try
            {
                Environment.SetEnvironmentVariable(EsrpSigner.WbaBuildBranchEnv, "building/rs5_release_svc_prod1/191021-0243");
                Environment.SetEnvironmentVariable(EsrpSigner.WbaBuildGuidEnv, Guid.NewGuid().ToString());
                EsrpSigner esrpSigner = BaseAutoMock.Create<EsrpSigner>(ConstructorParameters(esrpConfigPath: DeployementDirectory));
                var policyFragment = esrpSigner.LoadPolicyFragment(20052);
                var dynamicSigningData = EsrpSigner.GenerateDynamicSigningData(policyFragment, "subject_name", false, TestSignInfos);

                Assert.IsNotNull(dynamicSigningData);
                Assert.IsNotNull(dynamicSigningData.ContextData);
                Assert.AreEqual(Environment.GetEnvironmentVariable(EsrpSigner.WbaBuildGuidEnv), dynamicSigningData.ContextData[EsrpSigner.WbaBuildGuidEnv]);
                Assert.AreEqual(Environment.GetEnvironmentVariable(EsrpSigner.WbaBuildBranchEnv), dynamicSigningData.ContextData[EsrpSigner.WbaBuildBranchEnv]);
            }
            finally
            {
                Environment.SetEnvironmentVariable(EsrpSigner.WbaBuildBranchEnv, null);
                Environment.SetEnvironmentVariable(EsrpSigner.WbaBuildGuidEnv, null);
            }
        }

        [TestMethod]
        [DeploymentItem("TestData\\20052.json")]
        public void EsrpDynamicSigningDataContextDataWhenBuildGuidAndBuildBranchAreEmpty()
        {
            EsrpSigner esrpSigner = BaseAutoMock.Create<EsrpSigner>(ConstructorParameters(esrpConfigPath: DeployementDirectory));
            var policyFragment = esrpSigner.LoadPolicyFragment(20052);
            var dynamicSigningData = EsrpSigner.GenerateDynamicSigningData(policyFragment, "subject_name", false, TestSignInfos);

            Assert.IsNotNull(dynamicSigningData);
            Assert.IsNotNull(dynamicSigningData.ContextData);
            Assert.IsFalse(dynamicSigningData.ContextData.ContainsKey(EsrpSigner.WbaBuildGuidEnv));
            Assert.IsFalse(dynamicSigningData.ContextData.ContainsKey(EsrpSigner.WbaBuildBranchEnv));
        }

        [TestMethod]
        [DeploymentItem("TestData\\20052.json")]
        public void EsrpDynamicSigningDataContextDataWhenBuildGuidAndBuildBranchAreNotSet()
        {
            EsrpSigner esrpSigner = BaseAutoMock.Create<EsrpSigner>(ConstructorParameters(esrpConfigPath: DeployementDirectory));
            var policyFragment = esrpSigner.LoadPolicyFragment(20052);
            var dynamicSigningData = EsrpSigner.GenerateDynamicSigningData(policyFragment, "subject_name", false, TestSignInfos);

            Assert.IsNotNull(dynamicSigningData);
            Assert.IsNotNull(dynamicSigningData.ContextData);
            Assert.IsFalse(dynamicSigningData.ContextData.ContainsKey(EsrpSigner.WbaBuildGuidEnv));
            Assert.IsFalse(dynamicSigningData.ContextData.ContainsKey(EsrpSigner.WbaBuildBranchEnv));
        }

        [TestMethod]
        [DeploymentItem("TestData\\20052.json")]
        public void EsrpDynamicSigningDataContextDataWhenBuildGuidIsSetAndBuildBranchIsNotSet()
        {
            try
            {
                Environment.SetEnvironmentVariable(EsrpSigner.WbaBuildGuidEnv, Guid.NewGuid().ToString());

                EsrpSigner esrpSigner = BaseAutoMock.Create<EsrpSigner>(ConstructorParameters(esrpConfigPath: DeployementDirectory));
                var policyFragment = esrpSigner.LoadPolicyFragment(20052);
                var dynamicSigningData = EsrpSigner.GenerateDynamicSigningData(policyFragment, "subject_name", false, TestSignInfos);

                Assert.IsNotNull(dynamicSigningData);
                Assert.IsNotNull(dynamicSigningData.ContextData);
                Assert.AreEqual(Environment.GetEnvironmentVariable(EsrpSigner.WbaBuildGuidEnv), dynamicSigningData.ContextData[EsrpSigner.WbaBuildGuidEnv]);
                Assert.IsFalse(dynamicSigningData.ContextData.ContainsKey(EsrpSigner.WbaBuildBranchEnv));
            }
            finally
            {
                Environment.SetEnvironmentVariable(EsrpSigner.WbaBuildGuidEnv, null);
            }
        }

        [TestMethod]
        [DeploymentItem("TestData\\20052.json")]
        public void EsrpDynamicSigningDataContextDataWhenBuildGuidIsEmptyAndBuildBranchIsSet()
        {
            try
            {
                Environment.SetEnvironmentVariable(EsrpSigner.WbaBuildBranchEnv, "building/rs5_release_svc_prod1/191021-0243");
                EsrpSigner esrpSigner = BaseAutoMock.Create<EsrpSigner>(ConstructorParameters(esrpConfigPath: DeployementDirectory));
                var policyFragment = esrpSigner.LoadPolicyFragment(20052);
                var dynamicSigningData = EsrpSigner.GenerateDynamicSigningData(policyFragment, "subject_name", false, TestSignInfos);

                Assert.IsNotNull(dynamicSigningData);
                Assert.IsNotNull(dynamicSigningData.ContextData);
                Assert.IsFalse(dynamicSigningData.ContextData.ContainsKey(EsrpSigner.WbaBuildGuidEnv));
                Assert.AreEqual(Environment.GetEnvironmentVariable(EsrpSigner.WbaBuildBranchEnv), dynamicSigningData.ContextData[EsrpSigner.WbaBuildBranchEnv]);
            }
            finally
            {
                Environment.SetEnvironmentVariable(EsrpSigner.WbaBuildBranchEnv, null);
            }
        }
		
	   [TestMethod]
        public void EsrpClientLogFalseOnEmptyArray()
        {
            var lines = new string[] { };
            var result = EsrpSigner.ProcessEsrpClientLogs(lines);

            Assert.IsTrue(lines.Count() == 0);
            Assert.IsFalse(result, "ProcessEsrpClientLogs returns false when string array is empty");
        }

        [TestMethod]
        public void EsrpClientLogFalseOnArrayOfNoneFiltered()
        {
            var lines = new string[] { "foo", "bar", "baz" };
            var result = EsrpSigner.ProcessEsrpClientLogs(lines);

            Assert.IsFalse(result, "ProcessEsrpClientLogs returns false when string array is has not filtered values");
        }

        [TestMethod]
        public void EsrpClientLogTrueOnMissingKeyset()
        {
            var lines = new string[] { "foo", "bar", EsrpSigner.KeysetDoesNotExist, "baz" };
            var result = EsrpSigner.ProcessEsrpClientLogs(lines);

            Assert.IsTrue(result, "ProcessEsrpClientLogs returns true when string array contains KeysetDoesNotExist");
        }

        [TestMethod]
        public void EsrpClientLogTrueOnMissingKeysetWithinLine()
        {
            var lines = new string[] { "foo", "bar", "prefix data" + EsrpSigner.KeysetDoesNotExist + "postfix data", "baz" };
            var result = EsrpSigner.ProcessEsrpClientLogs(lines);

            Assert.IsTrue(result, "ProcessEsrpClientLogs returns true when string array contains KeysetDoesNotExist");
        }
    }
}
