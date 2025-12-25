// <copyright file="EsrpSignerTests.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

// Ignore Spelling: Req

namespace ES.Build.Signing.Signer.Tests;

using ES.Build.Signing.Data;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using MS.Ess.EsrpClient.Contracts.Common;
using MS.Ess.EsrpClient.Contracts.Sign.V1;
using Newtonsoft.Json.Linq;

/// <summary>
/// Tests for EsrpSigner implementation.
/// </summary>
[TestClass]
[DeploymentItem("TestData\\9996.json")]
[DeploymentItem("TestData\\auth.json")]
[DeploymentItem("TestData\\EmptyFile")]
[DeploymentItem("TestData\\config.json")]
[DeploymentItem("TestData\\ConfigScan.json")]
[DeploymentItem("TestData\\policy.json")]
[DeploymentItem("TestData\\PolicyScanOnly.json")]
[DeploymentItem("TestData\\PolicyScanOnly_shortTime.json")]
[DeploymentItem("TestData\\Policy_DigestSign.json")]
[DeploymentItem("TestData\\TestCertificateInfo.xml")]
[DeploymentItem("TestData\\TestCertificateInfo2.xml")]
public sealed class EsrpSignerTests : TestBase
{
    private const int FilesCount = 5;
    private const string TestCopsId = "9996";
    private static readonly List<SignInfo> TestSignInfos = [];
    private const string FailedResponse = "{\r\n  \"submissionResponses\": [\r\n {\r\n  \"fileStatusDetail\": [\r\n    {\r\n      \"sourceHash\": null,\r\n      \"hashType\": \"sha256\",\r\n      \"destinationHash\": null,\r\n      \"certificateThumbprint\": null,\r\n      \"destinationLocation\": null,\r\n      \"destinationFileSizeInBytes\": 0,\r\n      \"sourceLocation\": \"D:\\\\os\\\\obj\\\\x86fre\\\\temp\\\\8abc64a68aaeae62d8f79e8a660f0ac7\\\\bootable_skus.pl-CIbs\\\\tmp-8mtIe2TI\\\\Microsoft-Windows-CoreSystem-BootableSKU-Drivers-Physical-Package~31bf3856ad364e35~x86~en-US~10.0.20348.1048.cat\"\r\n    }\r\n  ],\r\n  \"operationId\": \"9dc23304-7e02-4795-8b75-09d20cba412f\",\r\n  \"customerCorrelationId\": \"64e60e53-6eba-8002-fee6-cc093949d801\",\r\n  \"statusCode\": \"inprogress\",\r\n  \"errorInfo\": {\r\n    \"code\": \"3136\",\r\n    \"details\": {\r\n      \"exception\": \"ESRP client terminated processing because of session timeout\"\r\n    },\r\n    \"innerError\": null\r\n  }\r\n}\r\n ],\r\n  \"esrpClientSessionGuid\": \"2db21c14-db12-4211-9904-844b0b6f20a0\",\r\n \"version\": \"1.0.0\"\r\n}\r\n";
    private const string SubmitScanSuccessResponse = "ABCD\r\n {\r\n  \"submissionResponses\": [\r\n    {\r\n      \"fileHash\": null,\r\n      \"fileHashType\": \"sha256\",\r\n      \"operationId\": \"ede79c92-d5c8-4f22-8615-dfc4e2c934cc\",\r\n      \"customerCorrelationId\": \"64e60e53-6eba-8002-fee6-cc093949d801\",\r\n      \"statusCode\": \"pass\",\r\n      \"errorInfo\": null\r\n    }\r\n  ],\r\n  \"esrpClientSessionGuid\": \"e5f240dc-97a1-4a34-9366-99253cd90160\",\r\n  \"version\": \"1.0.0\"\r\n}";
    private const string SubmitScanInProgressResponse = "ABCD\r\n {\r\n  \"submissionResponses\": [\r\n    {\r\n      \"fileHash\": null,\r\n      \"fileHashType\": \"sha256\",\r\n      \"operationId\": \"ede79c92-d5c8-4f22-8615-dfc4e2c934cc\",\r\n      \"customerCorrelationId\": \"64e60e53-6eba-8002-fee6-cc093949d801\",\r\n      \"statusCode\": \"inprogress\",\r\n      \"errorInfo\": null\r\n    }\r\n  ],\r\n  \"esrpClientSessionGuid\": \"e5f240dc-97a1-4a34-9366-99253cd90160\",\r\n  \"version\": \"1.0.0\"\r\n}";
    private const string SubmitScanDoNotRetryResponse = "ABCD\r\n {\r\n  \"submissionResponses\": [\r\n    {\r\n      \"fileHash\": null,\r\n      \"fileHashType\": \"sha256\",\r\n      \"operationId\": \"ede79c92-d5c8-4f22-8615-dfc4e2c934cc\",\r\n      \"customerCorrelationId\": \"64e60e53-6eba-8002-fee6-cc093949d801\",\r\n      \"statusCode\": \"failDoNotRetry\",\r\n      \"errorInfo\": null\r\n    }\r\n  ],\r\n  \"esrpClientSessionGuid\": \"e5f240dc-97a1-4a34-9366-99253cd90160\",\r\n  \"version\": \"1.0.0\"\r\n}";
    private const string SubmitScanCanRetryResponse = "ABCD\r\n {\r\n  \"submissionResponses\": [\r\n    {\r\n      \"fileHash\": null,\r\n      \"fileHashType\": \"sha256\",\r\n      \"operationId\": \"ede79c92-d5c8-4f22-8615-dfc4e2c934cc\",\r\n      \"customerCorrelationId\": \"64e60e53-6eba-8002-fee6-cc093949d801\",\r\n      \"statusCode\": \"failCanRetry\",\r\n      \"errorInfo\": null\r\n    }\r\n  ],\r\n  \"esrpClientSessionGuid\": \"e5f240dc-97a1-4a34-9366-99253cd90160\",\r\n  \"version\": \"1.0.0\"\r\n}";
    private const string SubmitScanPendingAnalysisResponse = "ABCD\r\n {\r\n  \"submissionResponses\": [\r\n    {\r\n      \"fileHash\": null,\r\n      \"fileHashType\": \"sha256\",\r\n      \"operationId\": \"ede79c92-d5c8-4f22-8615-dfc4e2c934cc\",\r\n      \"customerCorrelationId\": \"64e60e53-6eba-8002-fee6-cc093949d801\",\r\n      \"statusCode\": \"pendingAnalysis\",\r\n      \"errorInfo\": null\r\n    }\r\n  ],\r\n  \"esrpClientSessionGuid\": \"e5f240dc-97a1-4a34-9366-99253cd90160\",\r\n  \"version\": \"1.0.0\"\r\n}";
    private const string ScanStatusInProgressResponse = "ABCD\r\n {\r\n  \"submissionResponses\": [\r\n    {\r\n      \"fileStatusDetail\": [\r\n        {\r\n          \"hashType\": \"sha256\",\r\n          \"sourceHash\": null\r\n        }\r\n      ],\r\n      \"detonationResultMessage\": null,\r\n      \"operationId\": \"cfecf62e-988c-428d-abb6-acc74173f59a\",\r\n      \"customerCorrelationId\": \"00000000-0000-0000-0000-000000000000\",\r\n      \"statusCode\": \"inprogress\",\r\n      \"errorInfo\": null\r\n    }\r\n  ],\r\n  \"esrpClientSessionGuid\": \"c8cf1f4e-cb32-4978-8ac1-01a78aef1ed7\",\r\n  \"version\": \"1.0.0\"\r\n}";
    private const string ScanStatusSuccessResponse = "ABCD\r\n {\r\n  \"submissionResponses\": [\r\n    {\r\n      \"fileStatusDetail\": [\r\n        {\r\n          \"hashType\": \"sha256\",\r\n          \"sourceHash\": null\r\n        }\r\n      ],\r\n      \"detonationResultMessage\": null,\r\n      \"operationId\": \"cfecf62e-988c-428d-abb6-acc74173f59a\",\r\n      \"customerCorrelationId\": \"00000000-0000-0000-0000-000000000000\",\r\n      \"statusCode\": \"pass\",\r\n      \"errorInfo\": null\r\n    }\r\n  ],\r\n  \"esrpClientSessionGuid\": \"c8cf1f4e-cb32-4978-8ac1-01a78aef1ed7\",\r\n  \"version\": \"1.0.0\"\r\n}";
    private const string ScanStatusPendingAnalysisResponse = "ABCD\r\n {\r\n  \"submissionResponses\": [\r\n    {\r\n      \"fileStatusDetail\": [\r\n        {\r\n          \"hashType\": \"sha256\",\r\n          \"sourceHash\": null\r\n        }\r\n      ],\r\n      \"detonationResultMessage\": null,\r\n      \"operationId\": \"cfecf62e-988c-428d-abb6-acc74173f59a\",\r\n      \"customerCorrelationId\": \"00000000-0000-0000-0000-000000000000\",\r\n      \"statusCode\": \"pendingAnalysis\",\r\n      \"errorInfo\": null\r\n    }\r\n  ],\r\n  \"esrpClientSessionGuid\": \"c8cf1f4e-cb32-4978-8ac1-01a78aef1ed7\",\r\n  \"version\": \"1.0.0\"\r\n}";
    private const string ScanStatusCanRetryResponse = "ABCD\r\n {\r\n  \"submissionResponses\": [\r\n    {\r\n      \"fileStatusDetail\": [\r\n        {\r\n          \"hashType\": \"sha256\",\r\n          \"sourceHash\": null\r\n        }\r\n      ],\r\n      \"detonationResultMessage\": null,\r\n      \"operationId\": \"cfecf62e-988c-428d-abb6-acc74173f59a\",\r\n      \"customerCorrelationId\": \"00000000-0000-0000-0000-000000000000\",\r\n      \"statusCode\": \"failCanRetry\",\r\n      \"errorInfo\": null\r\n    }\r\n  ],\r\n  \"esrpClientSessionGuid\": \"c8cf1f4e-cb32-4978-8ac1-01a78aef1ed7\",\r\n  \"version\": \"1.0.0\"\r\n}";
    private const string ScanStatusDoNotRetryResponse = "ABCD\r\n {\r\n  \"submissionResponses\": [\r\n    {\r\n      \"fileStatusDetail\": [\r\n        {\r\n          \"hashType\": \"sha256\",\r\n          \"sourceHash\": null\r\n        }\r\n      ],\r\n      \"detonationResultMessage\": null,\r\n      \"operationId\": \"cfecf62e-988c-428d-abb6-acc74173f59a\",\r\n      \"customerCorrelationId\": \"00000000-0000-0000-0000-000000000000\",\r\n      \"statusCode\": \"failDoNotRetry\",\r\n      \"errorInfo\": null\r\n    }\r\n  ],\r\n  \"esrpClientSessionGuid\": \"c8cf1f4e-cb32-4978-8ac1-01a78aef1ed7\",\r\n  \"version\": \"1.0.0\"\r\n}";
    private const string DefaultEsrpClientTestFolder = "stuff";
    private static string NtTreeTempFolder;
    private static string ObjectRootTempFolder;
    private static string SdxRootTempFolder;
    private static string DeploymentDirectory;
    private static AutoMock BaseAutoMock;
    private const string TestBinaryIdHash = "testbinaryidhash";
    private const string TestSignedAttributeValue37 = "1.3.6.1.4.1.311.10.3.37 1";
    private const string TestSignedAttributeValue41 = "1.3.6.1.4.1.311.10.3.41 1";
    private Mock<IProcessHelper> ProcessHelperMock;
    private Mock<ISigningTelemetry> SigningTelemetryMock;
    private Mock<ICertificateFileAndStoreWrapper> CertificateFileAndStoreWrapperMock;
    private string EsrpFailedLogPath = "path_to_esrpFailedLogPath";
    private string EsrpPerformanceLogPath = "path_to_esrpPerformanceLogPath";

    /// <summary>
    /// Per test class initialization.
    /// </summary>
    /// <param name="context">Used to store information that is provided to unit tests.</param>
    [ClassInitialize]
    public static void ClassInitialize(TestContext context)
    {
        DeploymentDirectory = context.DeploymentDirectory;

        // Make a temp folders
        NtTreeTempFolder = Path.GetFullPath(Path.Combine(context.TestRunDirectory, TestConstantsRazzle.NtTreeEnv));
        Directory.CreateDirectory(NtTreeTempFolder);

        ObjectRootTempFolder = Path.GetFullPath(Path.Combine(context.TestRunDirectory, TestConstantsRazzle.ObjectRootEnv));
        Directory.CreateDirectory(ObjectRootTempFolder);

        SdxRootTempFolder = Path.GetFullPath(Path.Combine(context.TestRunDirectory, TestConstantsRazzle.SdxRootEnv));
        Directory.CreateDirectory(SdxRootTempFolder);

        // Create temp files for signing.
        for (int i = 0; i <= FilesCount; i++)
        {
            string tempFile = Path.Combine(SdxRootTempFolder, Path.GetRandomFileName());
            File.WriteAllText(tempFile, "PrsSignTests file.");
            TestSignInfos.Add(new SignInfo(tempFile, TestBinaryIdHash));
        }
        {
            string tempFile = Path.Combine(SdxRootTempFolder, Path.GetRandomFileName() + ".appx");
            File.WriteAllText(tempFile, "PrsSignTests file.");
            TestSignInfos.Add(new SignInfo(tempFile, TestBinaryIdHash));
        }
    }

    /// <summary>
    /// Per test class cleanup.
    /// </summary>
    [ClassCleanup]
    public static void ClassCleanup()
    {
        if (Directory.Exists(NtTreeTempFolder))
        {
            Directory.Delete(NtTreeTempFolder, true);
        }
        if (Directory.Exists(ObjectRootTempFolder))
        {
            Directory.Delete(ObjectRootTempFolder, true);
        }
        if (Directory.Exists(SdxRootTempFolder))
        {
            Directory.Delete(SdxRootTempFolder, true);
        }
    }

    /// <summary>
    /// Per test method initialization.
    /// </summary>
    [TestInitialize]
    public override void TestInitialize()
    {
        base.TestInitialize();

        // Point _NTTREE at the test temp folder so that SignInfo creation doesn't fail
        Variables._NTTREE = NtTreeTempFolder;
        Variables.OBJECT_ROOT = ObjectRootTempFolder;
        Variables.SDXROOT = SdxRootTempFolder;

        Variables.UrtRunPath = "dummy";
        Variables.UrtRunPath64 = "dummy";
        Variables.SigningPrssEsrpClientMaxAttempts = TestConstantsRazzle.MaxAttempts;
        Variables.SigningPrssMaxRetryWaitSeconds = TestConstantsRazzle.MaxRetryWaitTime;
        Variables.SigningPrssMinRetryWaitSeconds = TestConstantsRazzle.MinRetryWaitTime;
        Variables.SigningPrssEsrpClientPerformanceTarget = TestConstantsRazzle.EsrpClientPerformanceTargetConfigKey;
        Variables.SigningEsrpConfigDir = SdxRootTempFolder;
        Variables.SigningEsrpCopsOverrideFiles = [Path.Combine(SdxRootTempFolder, $"{TestCopsId}.json")];
        Variables.EsrpDefaultConfig = Path.Combine(Environment.CurrentDirectory, "ESRPConfig");
        Variables.EsrpClientAuthCertsDir = Path.Combine(Variables.EsrpDefaultConfig, "authcerts");
        BaseAutoMock = GetMockWithDefaultPolicyRegistrations();
        ProcessHelperMock = new Mock<IProcessHelper>();
        SigningTelemetryMock = new Mock<ISigningTelemetry>();
        CertificateFileAndStoreWrapperMock = new Mock<ICertificateFileAndStoreWrapper>();
    }

    /// <summary>
    /// Per test method cleanup.
    /// </summary>
    [TestCleanup]
    public override void TestCleanup()
    {
        base.TestCleanup();

        if (Directory.Exists(DefaultEsrpClientTestFolder))
        {
            Directory.Delete(DefaultEsrpClientTestFolder, true);
        }
    }

    /// <summary>
    /// Creates a minimal scenario handle with supplied signing type.
    /// </summary>
    private ScenarioHandle CreateScenarioHandle(SigningType signingType)
    {
        ScenarioHandle handle = TestHandle();
        handle.SigningType = signingType;
        return handle;
    }

    private EsrpSigner CreateEsrpSigner()
    {
        return new EsrpSigner(
            ProcessHelperMock.Object,
            SigningTelemetryMock.Object,
            CertificateFileAndStoreWrapperMock.Object,
            EsrpFailedLogPath,
            EsrpPerformanceLogPath,
            Variables.EsrpDefaultConfig);
    }

    [TestMethod]
    public void AuthenticationJsonDefault()
    {
        EsrpSigner esrpSigner = BaseAutoMock.Create<EsrpSigner>(ConstructorParameters(esrpConfigPath: Variables.EsrpDefaultConfig));
        string esrpAuthFilePath = Path.Combine(esrpSigner.EsrpConfigPath, "authcerts");

        string testAuthPath = esrpSigner.EsrpClientAuthenticationJsonFileNames(SigningType.TestSignOnly)[0];
        Assert.IsTrue(testAuthPath.StartsWith(esrpAuthFilePath), $"'{testAuthPath}' must start with {esrpAuthFilePath}");
        string fileNameFragment = "_test_";
        Assert.IsTrue(testAuthPath.Contains(fileNameFragment), $"'{testAuthPath}' must contain {fileNameFragment}");
    }

    [TestMethod]
    public void AuthenticationJsonOverride()
    {
        const string FileName = "fluffy.json";
        Variables.SigningPrssEsrpClientAuthJson = FileName;
        EsrpSigner esrpSigner = BaseAutoMock.Create<EsrpSigner>(ConstructorParameters(esrpConfigPath: ConfigurePolicyFragmentsAndGetFolder()));
        var testAuthPath = esrpSigner.EsrpClientAuthenticationJsonFileNames(SigningType.TestSignOnly)[0];
        Assert.AreEqual(FileName, testAuthPath);
    }

    [TestMethod]
    public void AuthenticationJsonLoadsListInRandomOrder()
    {
        const int jsonFilesCount = 1000;
        string FileName = Path.Combine(Environment.CurrentDirectory, Path.ChangeExtension(Path.GetRandomFileName(), ".list"));

        File.WriteAllLines(FileName, Enumerable.Range(0, jsonFilesCount).Select(i => $"{i}.json"));

        Variables.SigningPrssEsrpClientAuthJson = FileName;
        EsrpSigner esrpSigner = BaseAutoMock.Create<EsrpSigner>(ConstructorParameters(esrpConfigPath: ConfigurePolicyFragmentsAndGetFolder()));
        string[] testAuthPaths = esrpSigner.EsrpClientAuthenticationJsonFileNames(SigningType.TestSignOnly);

        Assert.AreEqual(testAuthPaths.Length, jsonFilesCount);
        int matched = 0;
        for (int i = 0; i < jsonFilesCount; i++)
        {
            int authI = int.Parse(Path.GetFileNameWithoutExtension(testAuthPaths[i]));
            if (i == authI) { matched++; }
        }

        // the files were not randomized
        Assert.AreNotEqual(matched, jsonFilesCount, "The files returned were not in random order (probably, odds of false positive is 1/1000!)");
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

        BaseAutoMock.Mock<IProcessHelper>().
                Setup(x => x.Execute(It.IsAny<TimeSpan>(), It.IsAny<string>(), It.IsAny<string>())).
                Returns((TimeSpan ts, string y, string z) =>
                FailAndWriteEsrpLogs(y, z, out outputPath, out responsePath));

        EsrpSigner esrpSigner = BaseAutoMock.Create<EsrpSigner>(ConstructorParameters(esrpConfigPath: ConfigurePolicyFragmentsAndGetFolder()));
        Assert.IsFalse(esrpSigner.AuthenticodeSign(TestHandle(), TestSignInfos), "Sign did not return false on EsrpSigner.AuthenticodeSign failing.");
        Assert.IsTrue(Directory.Exists(esrpSigner.EsrpFailedLogPath), "Log file folder does not exist.");
        var expectedOutputLogPath = Path.Combine(esrpSigner.EsrpFailedLogPath, Path.GetFileName(outputPath));
        Assert.IsTrue(File.Exists(expectedOutputLogPath), "EsrpClient output log does not exist.");
        Assert.IsTrue(string.IsNullOrEmpty(responsePath));
    }

    [TestMethod]
    public void AuthenticodeSignReturnsFalseWhenSigningFailsAndGeneratesResponseLog()
    {
        string outputPath = string.Empty;
        string responsePath = string.Empty;

        BaseAutoMock.Mock<IProcessHelper>().
                Setup(x => x.Execute(It.IsAny<TimeSpan>(), It.IsAny<string>(), It.IsAny<string>())).
                Returns((TimeSpan ts, string y, string z) =>
                    FailAndWriteEsrpLogs(y, z, out outputPath, out responsePath, true));

        EsrpSigner esrpSigner = BaseAutoMock.Create<EsrpSigner>(ConstructorParameters(esrpConfigPath: ConfigurePolicyFragmentsAndGetFolder()));
        Assert.IsFalse(esrpSigner.AuthenticodeSign(TestHandle(), TestSignInfos), "Sign did not return false on EsrpSigner.AuthenticodeSign failing.");
        Assert.IsTrue(Directory.Exists(esrpSigner.EsrpFailedLogPath), "Log file folder does not exist.");
        var expectedOutputLogPath = Path.Combine(esrpSigner.EsrpFailedLogPath, Path.GetFileName(outputPath));
        var expectedResponseLogPath = Path.Combine(esrpSigner.EsrpFailedLogPath, Path.GetFileName(responsePath));
        Assert.IsTrue(File.Exists(expectedOutputLogPath), "EsrpClient output log does not exist.");
        Assert.IsTrue(File.Exists(expectedResponseLogPath), "EsrpClient response log does not exist.");
        BaseAutoMock
            .Mock<IProcessHelper>()
            .Verify(x => x.Execute(It.IsAny<TimeSpan>(), It.IsAny<string>(), It.IsAny<string>()), Times.Exactly(2));
    }

    [TestMethod]
    public void TestEsrpClientRetry_OnReqSigningCertCheckFailure()
    {
        Variables.SigningPrssMinRetryWaitSeconds = 0;
        Variables.SigningPrssMaxRetryWaitSeconds = 0;
        string outputPath = string.Empty;
        string responsePath = string.Empty;

        BaseAutoMock.Mock<IProcessHelper>().
                Setup(x => x.Execute(It.IsAny<TimeSpan>(), It.IsAny<string>(), It.IsAny<string>())).
                Returns((TimeSpan ts, string y, string z) =>
                    FailAndWriteEsrpLogs(y, z, out outputPath, out responsePath, false, $"{EsrpSigner.ArgumentNotValidException}\n{EsrpSigner.ReqSigningCertCheckFailedErrorMessage}"));

        EsrpSigner esrpSigner = BaseAutoMock.Create<EsrpSigner>(ConstructorParameters(esrpConfigPath: ConfigurePolicyFragmentsAndGetFolder()));
        Assert.IsFalse(esrpSigner.AuthenticodeSign(TestHandle(), TestSignInfos), "Sign did not return false on EsrpSigner.AuthenticodeSign failing.");
        Assert.IsTrue(Directory.Exists(esrpSigner.EsrpFailedLogPath), "Log file folder does not exist.");
        var expectedOutputLogPath = Path.Combine(esrpSigner.EsrpFailedLogPath, Path.GetFileName(outputPath));
        Assert.IsTrue(File.Exists(expectedOutputLogPath), "EsrpClient output log does not exist.");
        BaseAutoMock
            .Mock<IProcessHelper>()
            .Verify(x => x.Execute(It.IsAny<TimeSpan>(), It.IsAny<string>(), It.IsAny<string>()), Times.Exactly(5));
    }

    [TestMethod]
    public void AuthenticodeSignReturnsFalseWhenSigningFailsAndCreatesCertsChainLog()
    {
        // Arrange
        BaseAutoMock.Mock<IProcessHelper>().
                Setup(x => x.Execute(It.IsAny<TimeSpan>(), It.IsAny<string>(), It.IsAny<string>())).
                Returns((TimeSpan ts, string y, string z) => new ProcessHelperResult { ReturnCode = -1 });
        EsrpSigner esrpSigner = BaseAutoMock.Create<EsrpSigner>(ConstructorParameters(esrpConfigPath: ConfigurePolicyFragmentsAndGetFolder()));

        // Act and Assert
        Assert.IsFalse(esrpSigner.AuthenticodeSign(TestHandle(), TestSignInfos), "Sign did not return false on EsrpSigner.AuthenticodeSign failing.");
        IEnumerable<string> files = Directory.EnumerateFiles(esrpSigner.EsrpFailedLogPath, "AuthFileCertsChainLog_*");
        Assert.IsTrue(files.Count() == 1);
    }

    [TestMethod]
    public void AuthenticodeSignReturnsTrueWhenFailThenPassOnRetry()
    {
        Variables.SigningPrssEsrpClientMaxAttempts = 2;
        Variables.SigningPrssEsrpClientPerformanceTarget = "00:02:00";
        BaseAutoMock.Mock<IProcessHelper>().
                SetupSequence(x => x.Execute(It.IsAny<TimeSpan>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Action<string>>()))
                .Returns(new ProcessHelperResult { ReturnCode = -1 })
                .Returns(new ProcessHelperResult { ReturnCode = 0, Succeeded = true });

        EsrpSigner esrpSigner = BaseAutoMock.Create<EsrpSigner>(ConstructorParameters(esrpConfigPath: ConfigurePolicyFragmentsAndGetFolder()));
        Assert.IsTrue(esrpSigner.AuthenticodeSign(TestHandle(), TestSignInfos), "Sign did not return true on EsrpSigner.AuthenticodeSign succeeding.");
    }

    [TestMethod]
    public void StrongNameSignReturnsTrueWhenSigningSucceeds()
    {
        EsrpSigner esrpSigner = BaseAutoMock.Create<EsrpSigner>(ConstructorParameters(esrpConfigPath: ConfigurePolicyFragmentsAndGetFolder()));
        Assert.IsTrue(esrpSigner.StrongNameSign(TestCopsId, TestSignInfos, SigningType.TestSignOnly), "Sign did not return true on EsrpSigner.StrongNameSign succeeding.");
    }

    [TestMethod]
    public void StrongNameSignReturnsFalseWhenSigningFails()
    {
        string outputPath = string.Empty;
        string responsePath = string.Empty;

        BaseAutoMock.Mock<IProcessHelper>().
                Setup(x => x.Execute(It.IsAny<TimeSpan>(), It.IsAny<string>(), It.IsAny<string>())).
                Returns((TimeSpan ts, string y, string z) =>
                FailAndWriteEsrpLogs(y, z, out outputPath, out responsePath));

        EsrpSigner esrpSigner = BaseAutoMock.Create<EsrpSigner>(ConstructorParameters(esrpConfigPath: ConfigurePolicyFragmentsAndGetFolder()));

        Assert.IsFalse(esrpSigner.StrongNameSign(TestCopsId, TestSignInfos, SigningType.TestSignOnly), "Sign did not return false on EsrpSigner.StrongNameSign failing.");
        Assert.IsTrue(Directory.Exists(esrpSigner.EsrpFailedLogPath), "Log file folder does not exist.");
        var expectedOutputLogPath = Path.Combine(esrpSigner.EsrpFailedLogPath, Path.GetFileName(outputPath));
        Assert.IsTrue(File.Exists(expectedOutputLogPath), "EsrpClient output log does not exist.");
        Assert.IsTrue(string.IsNullOrEmpty(responsePath));
    }

    [TestMethod]
    public void StrongNameSignReturnsTrueWhenFailThenPassOnRetry()
    {
        BaseAutoMock.Mock<IProcessHelper>().
                SetupSequence(x => x.Execute(It.IsAny<TimeSpan>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Action<string>>()))
                .Returns(new ProcessHelperResult { ReturnCode = -1 })
                .Returns(new ProcessHelperResult { ReturnCode = 0, Succeeded = true });

        EsrpSigner esrpSigner = BaseAutoMock.Create<EsrpSigner>(ConstructorParameters(esrpConfigPath: ConfigurePolicyFragmentsAndGetFolder()));

        Assert.IsTrue(esrpSigner.StrongNameSign(TestCopsId, TestSignInfos, SigningType.TestSignOnly), "Sign did not return true on EsrpSigner.StrongNameSign succeeding.");
    }

    [TestMethod]
    public void EsrpClientRetryBuildConfigurable()
    {
        const int ExpectedValue = 42;
        Variables.SigningPrssEsrpClientMaxAttempts = ExpectedValue;

        EsrpSigner esrpSigner = BaseAutoMock.Create<EsrpSigner>(ConstructorParameters());
        Assert.AreEqual(ExpectedValue, Variables.SigningPrssEsrpClientMaxAttempts);
    }

    [TestMethod]
    public void EsrpSignerMaxRetryWaitBuildConfigurable()
    {
        const int ExpectedValue = 42;
        Variables.SigningPrssMaxRetryWaitSeconds = ExpectedValue;

        EsrpSigner esrpSigner = BaseAutoMock.Create<EsrpSigner>(ConstructorParameters());
        Assert.AreEqual(ExpectedValue, Variables.SigningPrssMaxRetryWaitSeconds);
    }

    [TestMethod]
    public void EsrpMinRetryWaitBuildConfigurable()
    {
        const int ExpectedValue = 42;
        Variables.SigningPrssMinRetryWaitSeconds = ExpectedValue;

        EsrpSigner esrpSigner = BaseAutoMock.Create<EsrpSigner>(ConstructorParameters());
        Assert.AreEqual(ExpectedValue, Variables.SigningPrssMinRetryWaitSeconds);
    }

    [TestMethod]
    public void EsrpPerformanceGoalBuildConfigurable()
    {
        var expectedValue = TimeSpan.FromSeconds(30);
        Variables.SigningPrssEsrpClientPerformanceTarget = "00:00:30";

        EsrpSigner esrpSigner = BaseAutoMock.Create<EsrpSigner>(ConstructorParameters());
        Assert.AreEqual(esrpSigner.EsrpPerformanceTarget, expectedValue);
    }

    [TestMethod]
    public void EsrpEnabledFalseOnZeroLoad()
    {
        Variables.SigningPrssEsrpClientFlightLoadPercentage = 0;
        EsrpSigner esrpSigner = BaseAutoMock.Create<EsrpSigner>(ConstructorParameters());
        Assert.IsFalse(esrpSigner.EsrpEnabled(SigningType.FlightSignAlways));
    }

    [TestMethod]
    public void EsrpEnabledTrueOnNonZeroLoad()
    {
        // Use a value here 0 < x <= 100 to enable esrp
        Variables.SigningPrssEsrpClientFlightLoadPercentage = 23;
        EsrpSigner esrpSigner = BaseAutoMock.Create<EsrpSigner>(ConstructorParameters());
        Assert.IsTrue(esrpSigner.EsrpEnabled(SigningType.FlightSignAlways));
    }

    [TestMethod]
    public void EsrpEnabledFalseOnTestSigning()
    {
        Variables.SigningPrssEsrpClientFlightLoadPercentage = 23;
        EsrpSigner esrpSigner = BaseAutoMock.Create<EsrpSigner>(ConstructorParameters());
        Assert.IsFalse(esrpSigner.EsrpEnabled(SigningType.TestSignOnly));
    }

    [TestMethod]
    [DeploymentItem("TestData\\9996.json")]
    public void EsrpLoadPolicyFragmentFileFound()
    {
        Variables.SigningEsrpConfigDir = DeploymentDirectory;
        Variables.SigningEsrpCopsOverrideFiles = [Path.Combine(Variables.SigningEsrpConfigDir, $"{TestCopsId}.json")];
        string? esrpCopsFileContent = EsrpSigner.LoadPolicyFragment("9996");
        Assert.IsFalse(string.IsNullOrWhiteSpace(esrpCopsFileContent));

        JArray copsContent = JArray.Parse(esrpCopsFileContent);
        Assert.AreEqual("SigntoolSign", copsContent[0]?["OperationCode"]?.ToString());
        Assert.AreEqual("SigntoolVerify", copsContent[1]?["OperationCode"]?.ToString());
    }

    [TestMethod]
    [DeploymentItem("TestData\\9996.json")]
    public void EsrpLoadPolicyFragmentTestOperationCodeOverride()
    {
        Variables.SigningEsrpConfigDir = DeploymentDirectory;
        Variables.SigningEsrpCopsOverrideFiles = [Path.Combine(Variables.SigningEsrpConfigDir, $"{TestCopsId}.json")];
        string? esrpCopsFileContent = EsrpSigner.LoadPolicyFragment("9996", useTestOpCode: true);
        Assert.IsFalse(string.IsNullOrWhiteSpace(esrpCopsFileContent));

        JArray copsContent = JArray.Parse(esrpCopsFileContent);
        Assert.AreEqual("SigntoolvNextSign", copsContent[0]?["OperationCode"]?.ToString());
        Assert.AreEqual("SigntoolvNextVerify", copsContent[1]?["OperationCode"]?.ToString());
    }

    [TestMethod]
    [ExpectedException(typeof(FileNotFoundException))]
    public void EsrpLoadPolicyFragmentFileNotFound()
    {
        EsrpSigner.LoadPolicyFragment("123");
    }

    [TestMethod]
    [ExpectedException(typeof(FileNotFoundException))]
    public void EsrpLoadPolicyFragmentFileInOverrideListNotFound()
    {
        Variables.SigningEsrpConfigDir = DeploymentDirectory;
        Variables.SigningEsrpCopsOverrideFiles = [Path.Combine(Variables.SigningEsrpConfigDir, $"123.json")];
        EsrpSigner.LoadPolicyFragment("123");
    }

    [TestMethod]
    [DeploymentItem("TestData\\9996.json")]
    public void EsrpStaticSigningDataPaths()
    {
        EsrpSigner esrpSigner = BaseAutoMock.Create<EsrpSigner>(ConstructorParameters(esrpConfigPath: DeploymentDirectory));

        var policyFragment = EsrpSigner.LoadPolicyFragment("9996");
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
        Variables.WBABuildBranch = "building/rs5_release_svc_prod1/191021-0243";
        Variables.WBABuildGuid = Guid.NewGuid().ToString();
        EsrpSigner esrpSigner = BaseAutoMock.Create<EsrpSigner>(ConstructorParameters(esrpConfigPath: DeploymentDirectory));
        var policyFragment = EsrpSigner.LoadPolicyFragment("9996");
        var staticSigningData = EsrpSigner.GenerateStaticSigningData(policyFragment, false, TestSignInfos);

        Assert.IsNotNull(staticSigningData);
        Assert.IsNotNull(staticSigningData.ContextData);
        Assert.IsNotNull(staticSigningData.GroupId);
        Assert.AreEqual(Variables.WBABuildGuid, staticSigningData.ContextData[EsrpSigner.WbaBuildGuidEnv]);
        Assert.AreEqual(Variables.WBABuildBranch, staticSigningData.ContextData[EsrpSigner.WbaBuildBranchEnv]);
        Assert.AreEqual(Variables.WBABuildGuid, staticSigningData.GroupId);
    }

    [TestMethod]
    [DeploymentItem("TestData\\9996.json")]
    public void EsrpStaticSigningDataContextDataWhenBuildGuidAndBuildBranchAreEmpty()
    {
        EsrpSigner esrpSigner = BaseAutoMock.Create<EsrpSigner>(ConstructorParameters(esrpConfigPath: DeploymentDirectory));
        var policyFragment = EsrpSigner.LoadPolicyFragment("9996");
        var staticSigningData = EsrpSigner.GenerateStaticSigningData(policyFragment, false, TestSignInfos);

        Assert.IsNotNull(staticSigningData);
        Assert.IsNotNull(staticSigningData.ContextData);
        Assert.IsNotNull(staticSigningData.GroupId);
        Assert.IsFalse(staticSigningData.ContextData.ContainsKey(EsrpSigner.WbaBuildGuidEnv));
        Assert.IsFalse(staticSigningData.ContextData.ContainsKey(EsrpSigner.WbaBuildBranchEnv));
        Assert.AreEqual(Guid.Empty.ToString(), staticSigningData.GroupId);
    }

    [TestMethod]
    [DeploymentItem("TestData\\9996.json")]
    public void EsrpStaticSigningDataContextDataWhenBuildGuidAndBuildBranchAreNotSet()
    {
        EsrpSigner esrpSigner = BaseAutoMock.Create<EsrpSigner>(ConstructorParameters(esrpConfigPath: DeploymentDirectory));
        var policyFragment = EsrpSigner.LoadPolicyFragment("9996");
        var staticSigningData = EsrpSigner.GenerateStaticSigningData(policyFragment, false, TestSignInfos);

        Assert.IsNotNull(staticSigningData);
        Assert.IsNotNull(staticSigningData.ContextData);
        Assert.IsNotNull(staticSigningData.GroupId);
        Assert.IsFalse(staticSigningData.ContextData.ContainsKey(EsrpSigner.WbaBuildGuidEnv));
        Assert.IsFalse(staticSigningData.ContextData.ContainsKey(EsrpSigner.WbaBuildBranchEnv));
        Assert.AreEqual(Guid.Empty.ToString(), staticSigningData.GroupId);
    }

    [TestMethod]
    [DeploymentItem("TestData\\9996.json")]
    public void EsrpStaticSigningDataContextDataWhenBuildGuidIsSetAndBuildBranchIsNotSet()
    {
        Variables.WBABuildGuid = Guid.NewGuid().ToString();
        EsrpSigner esrpSigner = BaseAutoMock.Create<EsrpSigner>(ConstructorParameters(esrpConfigPath: DeploymentDirectory));
        var policyFragment = EsrpSigner.LoadPolicyFragment("9996");
        var staticSigningData = EsrpSigner.GenerateStaticSigningData(policyFragment, false, TestSignInfos);

        Assert.IsNotNull(staticSigningData);
        Assert.IsNotNull(staticSigningData.ContextData);
        Assert.IsNotNull(staticSigningData.GroupId);
        Assert.AreEqual(Variables.WBABuildGuid, staticSigningData.ContextData[EsrpSigner.WbaBuildGuidEnv]);
        Assert.IsFalse(staticSigningData.ContextData.ContainsKey(EsrpSigner.WbaBuildBranchEnv));
        Assert.AreEqual(Variables.WBABuildGuid, staticSigningData.GroupId);
    }

    [TestMethod]
    [DeploymentItem("TestData\\9996.json")]
    public void EsrpStaticSigningDataContextDataWhenBuildGuidIsEmptyAndBuildBranchIsSet()
    {
        Variables.WBABuildBranch = "building/rs5_release_svc_prod1/191021-0243";
        EsrpSigner esrpSigner = BaseAutoMock.Create<EsrpSigner>(ConstructorParameters(esrpConfigPath: DeploymentDirectory));
        var policyFragment = EsrpSigner.LoadPolicyFragment("9996");
        var staticSigningData = EsrpSigner.GenerateStaticSigningData(policyFragment, false, TestSignInfos);

        Assert.IsNotNull(staticSigningData);
        Assert.IsNotNull(staticSigningData.ContextData);
        Assert.IsNotNull(staticSigningData.GroupId);
        Assert.IsFalse(staticSigningData.ContextData.ContainsKey(EsrpSigner.WbaBuildGuidEnv));
        Assert.AreEqual(Variables.WBABuildBranch, staticSigningData.ContextData[EsrpSigner.WbaBuildBranchEnv]);
        Assert.AreEqual(Guid.Empty.ToString(), staticSigningData.GroupId);
    }

    [TestMethod]
    [DeploymentItem("TestData\\Flight_231093_P7.json")]
    public void EsrpStaticSigningDataDestinationPathWhenP7SignOperation()
    {
        EsrpSigner esrpSigner = BaseAutoMock.Create<EsrpSigner>(ConstructorParameters(esrpConfigPath: DeploymentDirectory));
        var policyFragment = EsrpSigner.LoadPolicyFragment("Flight_231093_P7");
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
        EsrpSigner esrpSigner = BaseAutoMock.Create<EsrpSigner>(ConstructorParameters(esrpConfigPath: DeploymentDirectory));
        var policyFragment = EsrpSigner.LoadPolicyFragment("901000000002");
        var staticSigningData = EsrpSigner.GenerateStaticSigningData(policyFragment, false, TestSignInfos);

        Assert.IsNotNull(staticSigningData);
        Assert.AreEqual(1, staticSigningData.SignBatches.Length, "Number of SigningBatches");
        foreach (var signRequestFiles in staticSigningData.SignBatches[0].SignRequestFiles)
        {
            Assert.AreEqual(".cose", System.IO.Path.GetExtension(signRequestFiles.DestinationLocation));
        }
    }

    [TestMethod]
    [DataRow(false, $"/sa {TestSignedAttributeValue37} /sa {TestSignedAttributeValue41}")]
    [DataRow(true, $"/sa 1.3.6.1.4.1.311.10.3.28 {TestBinaryIdHash} /sa {TestSignedAttributeValue37} /sa {TestSignedAttributeValue41}")]
    [DeploymentItem("TestData\\9996.json")]
    public void TestEsrpStaticSigningDataWithSignedAttributes(bool enableBinaryId, string expectedSignedAttributeValue)
    {
        EsrpSigner esrpSigner = BaseAutoMock.Create<EsrpSigner>(ConstructorParameters(esrpConfigPath: DeploymentDirectory));
        ScenarioHandle scenarioHandle = TestHandle();
        CertificateInfo certificateInfo = EsrpSigner.GetCertificateInfoFromScenarioHandle(scenarioHandle);
        string policyFragment = EsrpSigner.LoadPolicyFragment("9996");
        StaticSigningData staticSigningData = EsrpSigner.GenerateStaticSigningData(policyFragment, enableBinaryId, TestSignInfos);
        Assert.IsNotNull(staticSigningData);

        EsrpSigner.UpdateStaticSigntoolParameters(staticSigningData, certificateInfo, scenarioHandle);
        Assert.AreEqual(expectedSignedAttributeValue, staticSigningData.SignBatches[0].SigningInfo.Operations[0].Parameters["SIGNEDATTRIBUTE"]);
    }

    [TestMethod]
    [DeploymentItem("TestData\\20052.json")]
    public void EsrpDynamicSigningDataReplacesSubjectName()
    {
        EsrpSigner esrpSigner = BaseAutoMock.Create<EsrpSigner>(ConstructorParameters(esrpConfigPath: DeploymentDirectory));
        var subjectName = "fluffy_bunny";
        var policyFragment = EsrpSigner.LoadPolicyFragment("20052");
        var dynamicSigningData = EsrpSigner.GenerateDynamicSigningData(policyFragment, subjectName, false, TestSignInfos);
        Assert.IsNotNull(dynamicSigningData);

        foreach (var batch in dynamicSigningData.SignBatches)
        {
            foreach (var operation in batch.SigningInfo.Operations)
            {
                Assert.IsTrue(string.Equals(operation.CertSubjectName, subjectName, StringComparison.OrdinalIgnoreCase));
            }
        }
    }

    [TestMethod]
    [DeploymentItem("TestData\\20052.json")]
    public void EsrpDynamicSigningDataPaths()
    {
        EsrpSigner esrpSigner = BaseAutoMock.Create<EsrpSigner>(ConstructorParameters(esrpConfigPath: DeploymentDirectory));
        var policyFragment = EsrpSigner.LoadPolicyFragment("20052");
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
        Variables.WBABuildBranch = "building/rs5_release_svc_prod1/191021-0243";
        Variables.WBABuildGuid = Guid.NewGuid().ToString();
        EsrpSigner esrpSigner = BaseAutoMock.Create<EsrpSigner>(ConstructorParameters(esrpConfigPath: DeploymentDirectory));
        var policyFragment = EsrpSigner.LoadPolicyFragment("20052");
        var dynamicSigningData = EsrpSigner.GenerateDynamicSigningData(policyFragment, "subject_name", false, TestSignInfos);

        Assert.IsNotNull(dynamicSigningData);
        Assert.IsNotNull(dynamicSigningData.ContextData);
        Assert.AreEqual(Variables.WBABuildGuid, dynamicSigningData.ContextData[EsrpSigner.WbaBuildGuidEnv]);
        Assert.AreEqual(Variables.WBABuildBranch, dynamicSigningData.ContextData[EsrpSigner.WbaBuildBranchEnv]);
    }

    [TestMethod]
    [DeploymentItem("TestData\\20052.json")]
    public void EsrpDynamicSigningDataContextDataWhenBuildGuidAndBuildBranchAreEmpty()
    {
        EsrpSigner esrpSigner = BaseAutoMock.Create<EsrpSigner>(ConstructorParameters(esrpConfigPath: DeploymentDirectory));
        var policyFragment = EsrpSigner.LoadPolicyFragment("20052");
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
        EsrpSigner esrpSigner = BaseAutoMock.Create<EsrpSigner>(ConstructorParameters(esrpConfigPath: DeploymentDirectory));
        var policyFragment = EsrpSigner.LoadPolicyFragment("20052");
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
        Variables.WBABuildGuid = Guid.NewGuid().ToString();
        EsrpSigner esrpSigner = BaseAutoMock.Create<EsrpSigner>(ConstructorParameters(esrpConfigPath: DeploymentDirectory));
        var policyFragment = EsrpSigner.LoadPolicyFragment("20052");
        var dynamicSigningData = EsrpSigner.GenerateDynamicSigningData(policyFragment, "subject_name", false, TestSignInfos);

        Assert.IsNotNull(dynamicSigningData);
        Assert.IsNotNull(dynamicSigningData.ContextData);
        Assert.AreEqual(Variables.WBABuildGuid, dynamicSigningData.ContextData[EsrpSigner.WbaBuildGuidEnv]);
        Assert.IsFalse(dynamicSigningData.ContextData.ContainsKey(EsrpSigner.WbaBuildBranchEnv));
    }

    [TestMethod]
    [DeploymentItem("TestData\\20052.json")]
    public void EsrpDynamicSigningDataContextDataWhenBuildGuidIsEmptyAndBuildBranchIsSet()
    {
        Variables.WBABuildBranch = "building/rs5_release_svc_prod1/191021-0243";
        EsrpSigner esrpSigner = BaseAutoMock.Create<EsrpSigner>(ConstructorParameters(esrpConfigPath: DeploymentDirectory));
        var policyFragment = EsrpSigner.LoadPolicyFragment("20052");
        var dynamicSigningData = EsrpSigner.GenerateDynamicSigningData(policyFragment, "subject_name", false, TestSignInfos);

        Assert.IsNotNull(dynamicSigningData);
        Assert.IsNotNull(dynamicSigningData.ContextData);
        Assert.IsFalse(dynamicSigningData.ContextData.ContainsKey(EsrpSigner.WbaBuildGuidEnv));
        Assert.AreEqual(Variables.WBABuildBranch, dynamicSigningData.ContextData[EsrpSigner.WbaBuildBranchEnv]);
    }

    [TestMethod]
    [DataRow(false, $"/sa {TestSignedAttributeValue37} /sa {TestSignedAttributeValue41}")]
    [DataRow(true, $"/sa 1.3.6.1.4.1.311.10.3.28 {TestBinaryIdHash} /sa {TestSignedAttributeValue37} /sa {TestSignedAttributeValue41}")]
    [DeploymentItem("TestData\\20052.json")]
    public void TestEsrpDynamicSigningDataWithSignedAttributes(bool enableBinaryId, string expectedSignedAttributeValue)
    {
        EsrpSigner esrpSigner = BaseAutoMock.Create<EsrpSigner>(ConstructorParameters(esrpConfigPath: DeploymentDirectory));
        ScenarioHandle scenarioHandle = TestHandle();
        CertificateInfo certificateInfo = EsrpSigner.GetCertificateInfoFromScenarioHandle(scenarioHandle);
        string policyFragment = EsrpSigner.LoadPolicyFragment("20052");
        DynamicSigningData? dynamicSigningData = EsrpSigner.GenerateDynamicSigningData(policyFragment, "subject_name", enableBinaryId, TestSignInfos);
        Assert.IsNotNull(dynamicSigningData);

        EsrpSigner.UpdateDynamicSigntoolParameters(dynamicSigningData, certificateInfo, scenarioHandle);
        Assert.AreEqual(expectedSignedAttributeValue, dynamicSigningData.SignBatches[0].SigningInfo.Operations[0].Parameters["SIGNEDATTRIBUTE"]);
    }

    /// <summary>
    /// Test load of cops file with invalid cops id.
    /// </summary>
    /// <param name="copsId"></param>
    [TestMethod]
    [DataRow(null, DisplayName = $"{nameof(TestLoadPolicyFragmentWithInvalidCopsId)}_WithNull")]
    [DataRow("", DisplayName = $"{nameof(TestLoadPolicyFragmentWithInvalidCopsId)}_WithEmptyString")]
    [DataRow(" ")]
    public void TestLoadPolicyFragmentWithInvalidCopsId(string? copsId)
    {
        EsrpSigner esrpSigner = BaseAutoMock.Create<EsrpSigner>(ConstructorParameters(esrpConfigPath: DeploymentDirectory));
        Assert.ThrowsException<ArgumentException>(() => EsrpSigner.LoadPolicyFragment(copsId));
    }

    [TestMethod]
    public void ShouldUseEsrpTestOpCodes_WhenTestOpCodesAreSet_ShouldRedirect()
    {
        Variables.RedirectExtensionsToEsrpTestOperations = ".exe,.dll";
        List<SignInfo> hasRedirectExtensions = [
            new SignInfo("foo.exe"),
            new SignInfo("bar.dll"),
            new SignInfo("baz.sys")
        ];
        Assert.IsTrue(EsrpSigner.ShouldUseEsrpTestOpCodes(hasRedirectExtensions));
    }

    [TestMethod]
    public void ShouldUseEsrpTestOpCodes_WhenTestOpCodesAreSet_ShouldNotRedirect()
    {
        Variables.RedirectExtensionsToEsrpTestOperations = ".exe,.dll";
        List<SignInfo> hasNoRedirections = [
            new SignInfo("foo.sys"),
            new SignInfo("bar.appx"),
            new SignInfo("baz.json")
        ];
        Assert.IsFalse(EsrpSigner.ShouldUseEsrpTestOpCodes(hasNoRedirections));
    }

    [TestMethod]
    public void ShouldUseEsrpTestOpCodes_IsEmpty()
    {
        List<SignInfo> infoFiles = [
            new SignInfo("foo.exe"),
            new SignInfo("bar.dll"),
            new SignInfo("baz.sys")
        ];

        Variables.RedirectExtensionsToEsrpTestOperations = "";
        Assert.IsFalse(EsrpSigner.ShouldUseEsrpTestOpCodes(infoFiles));
    }

    [TestMethod]
    public void ShouldUseEsrpTestOpCodes_IsNull()
    {
        List<SignInfo> infoFiles = [
            new SignInfo("foo.exe"),
            new SignInfo("bar.dll"),
            new SignInfo("baz.sys")
        ];

        Variables.RedirectExtensionsToEsrpTestOperations = null;
        Assert.IsFalse(EsrpSigner.ShouldUseEsrpTestOpCodes(infoFiles));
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

    [TestMethod]
    public void EsrpClientAuthenticationJsonFileNames_DefaultPath_TestSignOnly()
    {
        Variables.SigningPrssEsrpClientAuthJson = null;
        Variables.SigningPrssEsrpClientAuthJsonTest = null;
        Variables.SigningPrssEsrpClientAuthJsonFlight = null;
        Variables.SigningPrssEsrpClientAuthJsonProduction = null;
        EsrpSigner esrpSigner = CreateEsrpSigner();
        SigningType signingType = SigningType.TestSignOnly;
        string[] expectedPaths =
            [
                Path.Combine(Variables.EsrpDefaultConfig, "authcerts", "windows_test_01.json"),
                Path.Combine(Variables.EsrpDefaultConfig, "authcerts", "windows_test_02.json"),
            ];

        var result = esrpSigner.EsrpClientAuthenticationJsonFileNames(signingType);

        CollectionAssert.AreEquivalent(expectedPaths, result);
    }

    [TestMethod]
    public void EsrpClientAuthenticationJsonFileNames_OverridePath_TestSignOnly()
    {
        Variables.SigningPrssEsrpClientAuthJson = "override_path.json";
        Variables.SigningPrssEsrpClientAuthJsonTest = null;
        Variables.SigningPrssEsrpClientAuthJsonFlight = null;
        Variables.SigningPrssEsrpClientAuthJsonProduction = null;
        EsrpSigner esrpSigner = CreateEsrpSigner();
        SigningType signingType = SigningType.TestSignOnly;
        string[] expectedPaths = { "override_path.json" };

        var result = esrpSigner.EsrpClientAuthenticationJsonFileNames(signingType);

        CollectionAssert.AreEqual(expectedPaths, result);
    }


    [TestMethod]
    public void EsrpClientAuthenticationJsonFileNames_OverridePath_ProductionSignOnly()
    {
        Variables.SigningPrssEsrpClientAuthJson = "override_path.json";
        Variables.SigningPrssEsrpClientAuthJsonTest = null;
        Variables.SigningPrssEsrpClientAuthJsonFlight = null;
        Variables.SigningPrssEsrpClientAuthJsonProduction = "override_path_production.json";
        EsrpSigner esrpSigner = CreateEsrpSigner();
        SigningType signingType = SigningType.ReleaseSignAlways;
        string[] expectedPaths = { "override_path_production.json" };

        var result = esrpSigner.EsrpClientAuthenticationJsonFileNames(signingType);

        CollectionAssert.AreEqual(expectedPaths, result);
    }


    [TestMethod]
    public void EsrpClientAuthenticationJsonFileNames_FlightSignAlways()
    {
        Variables.SigningPrssEsrpClientAuthJsonTest = null;
        Variables.SigningPrssEsrpClientAuthJsonProduction = null;
        Variables.SigningPrssEsrpClientAuthJsonFlight = "flight_path.json";
        EsrpSigner esrpSigner = CreateEsrpSigner();
        SigningType signingType = SigningType.FlightSignAlways;
        string[] expectedPaths = { "flight_path.json" };

        var result = esrpSigner.EsrpClientAuthenticationJsonFileNames(signingType);

        CollectionAssert.AreEqual(expectedPaths, result);
    }

    [TestMethod]
    public void EsrpClientAuthenticationJsonFileNames_ReleaseSignAlways()
    {
        Variables.SigningPrssEsrpClientAuthJsonTest = null;
        Variables.SigningPrssEsrpClientAuthJsonFlight = null;
        Variables.SigningPrssEsrpClientAuthJsonProduction = "production_path.json";
        EsrpSigner esrpSigner = CreateEsrpSigner();
        SigningType signingType = SigningType.ReleaseSignAlways;
        string[] expectedPaths = { "production_path.json" };

        var result = esrpSigner.EsrpClientAuthenticationJsonFileNames(signingType);

        CollectionAssert.AreEqual(expectedPaths, result);
    }

    [TestMethod]
    public void GetEsrpClientConfigFile_WithDefaultPath()
    {
        Variables.EsrpClientConfigurationFile = null;
        EsrpSigner esrpSigner = CreateEsrpSigner();
        string expectedPath = Path.Combine(Variables.EsrpDefaultConfig, GenericConstants.ConfigJson);
        string result = esrpSigner.GetEsrpClientConfigFile();
        Assert.AreEqual(expectedPath, result);
    }

    [TestMethod]
    public void GetEsrpClientConfigFile_WithOverride()
    {
        Variables.EsrpClientConfigurationFile = Path.Combine(SdxRootTempFolder, GenericConstants.ConfigJson);
        string existingPath = Path.Combine(Variables.EsrpDefaultConfig, GenericConstants.ConfigJson);
        File.Copy(existingPath, Variables.EsrpClientConfigurationFile, true);
        EsrpSigner esrpSigner = CreateEsrpSigner();
        string result = esrpSigner.GetEsrpClientConfigFile();
        Assert.AreEqual(Variables.EsrpClientConfigurationFile, result);
    }

    [TestMethod]
    [DataRow(SigningType.TestSignOnly, GenericConstants.PolicyDigestSignJson)]
    [DataRow(SigningType.ReleaseSignAlways, GenericConstants.PolicyJson)]
    [DataRow(SigningType.FlightSignAlways, GenericConstants.PolicyDigestLazyScanJson, "true")]
    [DataRow(SigningType.FlightSignAlways, GenericConstants.PolicyDigestOnlyJson)]
    public void GetEsrpClientPolicyFile_WithDefaultPath(SigningType signingType, string expectedPolicyFileName, string? signingPrssLazyScan = null)
    {
        Variables.EsrpClientPolicyFile = null;
        Variables.SigningPrssLazyScan = signingPrssLazyScan;
        EsrpSigner esrpSigner = BaseAutoMock.Create<EsrpSigner>(ConstructorParameters(esrpConfigPath: ConfigurePolicyFragmentsAndGetFolder()));
        string policyFile = esrpSigner.GetEsrpClientPolicyFile(signingType);
        Assert.AreEqual(Path.GetFileName(policyFile), expectedPolicyFileName, true);
    }

    [TestMethod]
    public void GetEsrpClientScanConfigFile_WithDefaultPath()
    {
        Variables.EsrpClientConfigurationFile = null;
        EsrpSigner esrpSigner = CreateEsrpSigner();
        string expectedPath = Path.Combine(Variables.EsrpDefaultConfig, GenericConstants.ConfigScanJson);
        string result = esrpSigner.GetEsrpClientScanConfigFile();
        Assert.AreEqual(expectedPath, result);
    }

    [TestMethod]
    [DataRow(GenericConstants.PolicyScanJson)]
    public void GetEsrpClientScanPolicyFile_WithDefaultPath(string expectedScanPolicyFileName)
    {
        Variables.EsrpClientScanPolicyFile = null;
        EsrpSigner esrpSigner = BaseAutoMock.Create<EsrpSigner>(ConstructorParameters(esrpConfigPath: ConfigurePolicyFragmentsAndGetFolder()));
        string policyFile = esrpSigner.GetEsrpClientScanPolicyFile();
        Assert.AreEqual(Path.GetFileName(policyFile), expectedScanPolicyFileName, true);
    }

    [TestMethod]
    [DataRow(SigningType.TestSignOnly)]
    [DataRow(SigningType.ReleaseSignAlways)]
    [DataRow(SigningType.FlightSignAlways)]
    public void GetEsrpClientPolicyFile_WithFullPathOverride(SigningType signingType)
    {
        Variables.EsrpClientPolicyFile = Path.Combine(SdxRootTempFolder, GenericConstants.PolicyJson);
        EsrpSigner esrpSigner = BaseAutoMock.Create<EsrpSigner>(ConstructorParameters(esrpConfigPath: ConfigurePolicyFragmentsAndGetFolder()));
        string policyFile = esrpSigner.GetEsrpClientPolicyFile(signingType);
        Assert.AreEqual(policyFile, Variables.EsrpClientPolicyFile);
    }

    [TestMethod]
    [DataRow(SigningType.TestSignOnly, "Test.json", false)]
    [DataRow(SigningType.TestSignOnly, "Test.json", true)]
    [DataRow(SigningType.FlightSignAlways, "Flight.json", false)]
    [DataRow(SigningType.FlightSignAlways, "Flight.json", true)]
    [DataRow(SigningType.ReleaseSignAlways, "Production.json", false)]
    [DataRow(SigningType.ReleaseSignAlways, "Production.json", true)]
    public void GetEsrpClientPolicyFile_OverrideIndividualTypes_NoGlobalOverride(SigningType signingType, string expected, bool useGlobalOverride)
    {
        // set the global override or not
        if (useGlobalOverride)
        {
            Variables.EsrpClientPolicyFile = Path.Combine(SdxRootTempFolder, GenericConstants.PolicyJson);
        }
        else
        {
            Variables.EsrpClientPolicyFile = null;
        }

        string expectedPath = Path.Combine(SdxRootTempFolder, expected);

        try
        {
            // create empty file
            File.WriteAllText(expectedPath, string.Empty);

            switch (signingType)
            {
                case SigningType.TestSignOnly:
                    Variables.EsrpClientPolicyFileTest = expectedPath;
                    break;
                case SigningType.FlightSignAlways:
                    Variables.EsrpClientPolicyFileFlight = expectedPath;
                    break;
                case SigningType.ReleaseSignAlways:
                    Variables.EsrpClientPolicyFileProduction = expectedPath;
                    break;
            }

            EsrpSigner esrpSigner = BaseAutoMock.Create<EsrpSigner>(ConstructorParameters(esrpConfigPath: ConfigurePolicyFragmentsAndGetFolder()));
            string policyFile = esrpSigner.GetEsrpClientPolicyFile(signingType);
            Assert.AreEqual(policyFile, expectedPath);
        }
        finally
        {
            // delete empty file
            if (File.Exists(expectedPath))
            {
                File.Delete(expectedPath);
            }
        }
    }

    [TestMethod]
    public void EsrpScanReturnsFalseWhenEsrpScanningEnabledSetToFalse()
    {
        Variables.EsrpScanningEnabled = false;
        List<string> inputFiles = new()
        {
            "fakePath",
        };

        EsrpSigner esrpSigner = BaseAutoMock.Create<EsrpSigner>(ConstructorParameters(esrpConfigPath: ConfigurePolicyFragmentsAndGetFolder()));
        Assert.IsFalse(esrpSigner.EsrpScan(inputFiles), "EsrpScanningEnabled set to false, scan did not run.");
        BaseAutoMock
            .Mock<IProcessHelper>()
            .Verify(x => x.Execute(It.IsAny<TimeSpan>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Action<string>>()), Times.Never);
    }

    [TestMethod]
    public void EsrpScanDoesNotRunScanStatusWhenEsrpScanningBlockIsFalse()
    {
        Variables.EsrpScanningEnabled = true;
        Variables.EsrpScanningBlockEnabled = false;
        string outputPath = string.Empty;
        string responsePath = string.Empty;
        string cmds = "SubmitScan";
        string args = "-i";
        List<string> inputFiles = new()
        {
            Path.Combine(SdxRootTempFolder,"EmptyFile")
        };

        BaseAutoMock.Mock<IProcessHelper>().
                SetupSequence(x => x.Execute(It.IsAny<TimeSpan>(), It.IsAny<string>(), It.IsAny<string>()))
                .Returns(ReturnSubmitScanResult(StatusCode.Inprogress, cmds, args, out outputPath, out responsePath, true))
                .Returns(ReturnScanStatusResult(StatusCode.Pass, cmds, args, out outputPath, out responsePath, true));

        EsrpSigner esrpSigner = BaseAutoMock.Create<EsrpSigner>(ConstructorParameters(esrpConfigPath: ConfigurePolicyFragmentsAndGetFolder()));
        Assert.IsTrue(esrpSigner.EsrpScan(inputFiles), "EsrpScanningBlockEnabled set to false, scan did not complete.");
        BaseAutoMock
            .Mock<IProcessHelper>()
            .Verify(x => x.Execute(It.IsAny<TimeSpan>(), It.IsAny<string>(), It.IsAny<string>()), Times.Once);
    }

    [TestMethod]
    public void EsrpScanReturnsFalseWhenSubmitScanSucceedsButBlockIsDisabled()
    {
        string outputPath = string.Empty;
        string responsePath = string.Empty;
        Variables.EsrpScanningEnabled = true;
        Variables.ScanWaitInitialSeconds = 0;
        Variables.ScanWaitSeconds = 1;
        List<string> inputFiles = new()
        {
            Path.Combine(SdxRootTempFolder,"EmptyFile")
        };

        BaseAutoMock.Mock<IProcessHelper>().
                Setup(x => x.Execute(It.IsAny<TimeSpan>(), It.IsAny<string>(), It.IsAny<string>())).
                Returns((TimeSpan ts, string y, string z) =>
                    ReturnSubmitScanResult(StatusCode.Pass, y, z, out outputPath, out responsePath, true));

        EsrpSigner esrpSigner = BaseAutoMock.Create<EsrpSigner>(ConstructorParameters(esrpConfigPath: ConfigurePolicyFragmentsAndGetFolder()));
        Assert.IsTrue(esrpSigner.EsrpScan(inputFiles), "SubmitScan returned pass results but block was not enabled so no malware results returned.");
        BaseAutoMock
            .Mock<IProcessHelper>()
            .Verify(x => x.Execute(It.IsAny<TimeSpan>(), It.IsAny<string>(), It.IsAny<string>()), Times.Once);
    }

    [TestMethod]
    public void EsrpScanThrowsExceptionWhenSubmitScanReturnsPendingAnalysis()
    {
        string outputPath = string.Empty;
        string responsePath = string.Empty;
        Variables.EsrpScanningEnabled = true;
        Variables.ScanWaitInitialSeconds = 0;
        Variables.ScanWaitSeconds = 1;
        List<string> inputFiles = new()
        {
            Path.Combine(SdxRootTempFolder,"EmptyFile")
        };

        BaseAutoMock.Mock<IProcessHelper>().
                Setup(x => x.Execute(It.IsAny<TimeSpan>(), It.IsAny<string>(), It.IsAny<string>())).
                Returns((TimeSpan ts, string y, string z) =>
                    ReturnSubmitScanResult(StatusCode.PendingAnalysis, y, z, out outputPath, out responsePath, true));

        EsrpSigner esrpSigner = BaseAutoMock.Create<EsrpSigner>(ConstructorParameters(esrpConfigPath: ConfigurePolicyFragmentsAndGetFolder()));
        Assert.ThrowsException<ScanningException>(() => esrpSigner.EsrpScan(inputFiles), "SubmitScan returned pending analysis.");
        BaseAutoMock
            .Mock<IProcessHelper>()
            .Verify(x => x.Execute(It.IsAny<TimeSpan>(), It.IsAny<string>(), It.IsAny<string>()), Times.Once);
    }

    [TestMethod]
    public void EsrpScanReturnsTrueWhenScanStatusResultsIndicatePass()
    {
        string outputPath = string.Empty;
        string responsePath = string.Empty;
        string cmds = "SubmitScan";
        string args = "-i";
        Variables.EsrpScanningEnabled = true;
        Variables.EsrpScanningBlockEnabled = true;
        Variables.ScanWaitInitialSeconds = 0;
        Variables.ScanWaitSeconds = 1;
        List<string> inputFiles = new()
        {
            Path.Combine(SdxRootTempFolder,"EmptyFile")
        };

        BaseAutoMock.Mock<IProcessHelper>().
                SetupSequence(x => x.Execute(It.IsAny<TimeSpan>(), It.IsAny<string>(), It.IsAny<string>()))
                .Returns(ReturnSubmitScanResult(StatusCode.Inprogress, cmds, args, out outputPath, out responsePath, true))
                .Returns(ReturnScanStatusResult(StatusCode.Inprogress, cmds, args, out outputPath, out responsePath, true))
                .Returns(ReturnScanStatusResult(StatusCode.Inprogress, cmds, args, out outputPath, out responsePath, true))
                .Returns(ReturnScanStatusResult(StatusCode.Pass, cmds, args, out outputPath, out responsePath, true));

        EsrpSigner esrpSigner = BaseAutoMock.Create<EsrpSigner>(ConstructorParameters(esrpConfigPath: ConfigurePolicyFragmentsAndGetFolder()));
        Assert.IsTrue(esrpSigner.EsrpScan(inputFiles), "Scan returned a successful response.");
        BaseAutoMock
            .Mock<IProcessHelper>()
            .Verify(x => x.Execute(It.IsAny<TimeSpan>(), It.IsAny<string>(), It.IsAny<string>()), Times.Exactly(4));
    }

    [TestMethod]
    public void EsrpScanThrowsExceptionWhenScanStatusReturnsDoNotRetry()
    {
        string outputPath = string.Empty;
        string responsePath = string.Empty;
        string cmds = "SubmitScan";
        string args = "-i";
        Variables.EsrpScanningEnabled = true;
        Variables.EsrpScanningBlockEnabled = true;
        Variables.ScanWaitInitialSeconds = 0;
        Variables.ScanWaitSeconds = 1;
        List<string> inputFiles = new()
        {
            Path.Combine(SdxRootTempFolder,"EmptyFile")
        };

        BaseAutoMock.Mock<IProcessHelper>().
                SetupSequence(x => x.Execute(It.IsAny<TimeSpan>(), It.IsAny<string>(), It.IsAny<string>()))
                .Returns(ReturnSubmitScanResult(StatusCode.Inprogress, cmds, args, out outputPath, out responsePath, true))
                .Returns(ReturnScanStatusResult(StatusCode.Inprogress, cmds, args, out outputPath, out responsePath, true))
                .Returns(ReturnScanStatusResult(StatusCode.Inprogress, cmds, args, out outputPath, out responsePath, true))
                .Returns(ReturnScanStatusResult(StatusCode.FailDoNotRetry, cmds, args, out outputPath, out responsePath, true));

        EsrpSigner esrpSigner = BaseAutoMock.Create<EsrpSigner>(ConstructorParameters(esrpConfigPath: ConfigurePolicyFragmentsAndGetFolder()));
        Assert.ThrowsException<ScanningException>(() => esrpSigner.EsrpScan(inputFiles), "Scan returned a successful response.");
    }

    [TestMethod]
    public void EsrpScanThrowsWhenScanStatusReturnsCanRetry()
    {
        string outputPath = string.Empty;
        string responsePath = string.Empty;
        string cmds = "SubmitScan";
        string args = "-i";
        Variables.EsrpScanningEnabled = true;
        Variables.EsrpScanningBlockEnabled = true;
        Variables.ScanWaitInitialSeconds = 0;
        Variables.ScanWaitSeconds = 1;
        List<string> inputFiles = new()
        {
            Path.Combine(SdxRootTempFolder,"EmptyFile")
        };

        BaseAutoMock.Mock<IProcessHelper>().
                SetupSequence(x => x.Execute(It.IsAny<TimeSpan>(), It.IsAny<string>(), It.IsAny<string>()))
                .Returns(ReturnSubmitScanResult(StatusCode.Inprogress, cmds, args, out outputPath, out responsePath, true))
                .Returns(ReturnScanStatusResult(StatusCode.Inprogress, cmds, args, out outputPath, out responsePath, true))
                .Returns(ReturnScanStatusResult(StatusCode.Inprogress, cmds, args, out outputPath, out responsePath, true))
                .Returns(ReturnScanStatusResult(StatusCode.FailCanRetry, cmds, args, out outputPath, out responsePath, true));

        EsrpSigner esrpSigner = BaseAutoMock.Create<EsrpSigner>(ConstructorParameters(esrpConfigPath: ConfigurePolicyFragmentsAndGetFolder()));
        Assert.ThrowsException<ScanningException>(() => esrpSigner.EsrpScan(inputFiles), "Scan threw ScanningException");
    }

    [TestMethod]
    public void EsrpScanReturnsFalseWhenTimeoutExceeds()
    {
        string outputPath = string.Empty;
        string responsePath = string.Empty;
        string cmds = "SubmitScan";
        string args = "-i";
        Variables.EsrpScanningEnabled = true;
        Variables.EsrpScanningBlockEnabled = true;
        Variables.ScanWaitInitialSeconds = 0;
        Variables.ScanWaitSeconds = 1;
        Variables.EsrpClientScanConfigurationFile = "PolicyScanOnly_shortTime.json";
        List<string> inputFiles = new()
        {
            Path.Combine(SdxRootTempFolder,"EmptyFile")
        };

        BaseAutoMock.Mock<IProcessHelper>().
                SetupSequence(x => x.Execute(It.IsAny<TimeSpan>(), It.IsAny<string>(), It.IsAny<string>()))
                .Returns(ReturnSubmitScanResult(StatusCode.Inprogress, cmds, args, out outputPath, out responsePath, true))
                .Returns(ReturnScanStatusResult(StatusCode.Inprogress, cmds, args, out outputPath, out responsePath, true))
                .Returns(ReturnScanStatusResult(StatusCode.Inprogress, cmds, args, out outputPath, out responsePath, true))
                .Returns(ReturnScanStatusResult(StatusCode.Pass, cmds, args, out outputPath, out responsePath, true));

        EsrpSigner esrpSigner = BaseAutoMock.Create<EsrpSigner>(ConstructorParameters(esrpConfigPath: ConfigurePolicyFragmentsAndGetFolder()));
        Assert.ThrowsException<ScanningException>(() => esrpSigner.EsrpScan(inputFiles), "EsrpScan did not complete in time, timeout exceeded.");
        BaseAutoMock
            .Mock<IProcessHelper>()
            .Verify(x => x.Execute(It.IsAny<TimeSpan>(), It.IsAny<string>(), It.IsAny<string>()), Times.Once);
    }

    [TestMethod]
    public void EsrpScanThrowsExceptionIfSubmitScanResultsIndicateFailure()
    {
        string outputPath = string.Empty;
        string responsePath = string.Empty;
        string cmds = "SubmitScan";
        string args = "-i";
        Variables.EsrpScanningEnabled = true;
        Variables.ScanWaitInitialSeconds = 0;
        Variables.ScanWaitSeconds = 1;
        List<string> inputFiles = new()
        {
            Path.Combine(SdxRootTempFolder,"EmptyFile")
        };

        BaseAutoMock.Mock<IProcessHelper>().
                SetupSequence(x => x.Execute(It.IsAny<TimeSpan>(), It.IsAny<string>(), It.IsAny<string>()))
                .Returns(ReturnSubmitScanResult(StatusCode.FailDoNotRetry, cmds, args, out outputPath, out responsePath, true));

        EsrpSigner esrpSigner = BaseAutoMock.Create<EsrpSigner>(ConstructorParameters(esrpConfigPath: ConfigurePolicyFragmentsAndGetFolder()));
        Assert.ThrowsException<ScanningException>(() => esrpSigner.EsrpScan(inputFiles), "EsrpScan threw an exception.");
        BaseAutoMock
            .Mock<IProcessHelper>()
            .Verify(x => x.Execute(It.IsAny<TimeSpan>(), It.IsAny<string>(), It.IsAny<string>()), Times.Once);
    }

    [TestMethod]
    public void EsrpScanThrowsExceptionWhenScanStatusResultsReturnPendingAnalysis()
    {
        string outputPath = string.Empty;
        string responsePath = string.Empty;
        string cmds = "SubmitScan";
        string args = "-i";
        Variables.EsrpScanningEnabled = true;
        Variables.EsrpScanningBlockEnabled = true;
        Variables.ScanWaitInitialSeconds = 0;
        Variables.ScanWaitSeconds = 1;
        List<string> inputFiles = new()
        {
            Path.Combine(SdxRootTempFolder,"EmptyFile")
        };

        BaseAutoMock.Mock<IProcessHelper>().
                SetupSequence(x => x.Execute(It.IsAny<TimeSpan>(), It.IsAny<string>(), It.IsAny<string>()))
                .Returns(ReturnSubmitScanResult(StatusCode.Inprogress, cmds, args, out outputPath, out responsePath, true))
                .Returns(ReturnScanStatusResult(StatusCode.Inprogress, cmds, args, out outputPath, out responsePath, true))
                .Returns(ReturnScanStatusResult(StatusCode.Inprogress, cmds, args, out outputPath, out responsePath, true))
                .Returns(ReturnScanStatusResult(StatusCode.PendingAnalysis, cmds, args, out outputPath, out responsePath, true));

        EsrpSigner esrpSigner = BaseAutoMock.Create<EsrpSigner>(ConstructorParameters(esrpConfigPath: ConfigurePolicyFragmentsAndGetFolder()));
        Assert.ThrowsException<ScanningException>(() => esrpSigner.EsrpScan(inputFiles), "Scan returned a pending analysis response.");
    }

    [TestMethod]
    public void AuthenticodeSign_UsesConfiguredShortTimeout()
    {
        // Arrange: create a custom config file with a very small EsrpSessionTimeoutInSec value.
        // GetEsrpTimeout adds 1.5 minutes to the configured value, so expected timeout ≈ 91 seconds.
        string shortConfigPath = Path.Combine(SdxRootTempFolder, "short_esrp_config.json");
        File.WriteAllText(shortConfigPath, "{\"EsrpSessionTimeoutInSec\":1}");

        // Ensure required policy/config/auth files are present in the folder.
        ConfigurePolicyFragmentsAndGetFolder();
        Variables.EsrpClientConfigurationFile = shortConfigPath;
        Variables.EsrpClientPolicyFile = Path.Combine(SdxRootTempFolder, GenericConstants.PolicyDigestSignJson);

        TimeSpan capturedTimeout = TimeSpan.Zero;
        // Override the default mock to capture the timeout passed to Execute.
        ProcessHelperMock
            .Setup(x => x.Execute(It.IsAny<TimeSpan>(), It.IsAny<string>(), It.IsAny<string>()))
            .Callback((TimeSpan ts, string exe, string args) => capturedTimeout = ts)
            .Returns(new ProcessHelperResult { ReturnCode = 0, Succeeded = true });

        EsrpSigner esrpSigner = CreateEsrpSigner();

        // Act
        bool result = esrpSigner.AuthenticodeSign(TestHandle(), TestSignInfos);

        // Assert
        Assert.IsTrue(result, "Signing should succeed with mocked process helper.");
        Assert.IsTrue(capturedTimeout.TotalSeconds is >= 90.5 and <= 91.5,
            $"Expected timeout around 91 seconds (1 + 90). Actual: {capturedTimeout.TotalSeconds} seconds");
    }

    private ScenarioHandle TestHandle()
    {
        ScenarioDescription scenarioDescription = new("TestScenario");

        Scenario testScenario = new()
        {
            Name = "TestScenario",
            EkuType = "cs",
            Algorithm = AlgorithmType.Sha2,
            Hash = Signing.Data.Enums.HashType.File,
            SignedAttributes = [TestSignedAttributeValue37, TestSignedAttributeValue41]
        };
        ScenarioHandle handle = new()
        {
            Scenario = testScenario,
            TimeStamp = false,
            Architecture = "any",
            CertificateRoot = "product"
        };
        if ((scenarioDescription != null) && (scenarioDescription.SigningType.HasValue))
        {
            handle.SigningType = scenarioDescription.SigningType.Value;
        }

        handle.PrsId = new PrsId { Id = "1", Policy = "testgenerated" };

        handle.CertificateInfos.Add(TestConstantsRazzle.TestCertificateInfo());
        handle.CertificateInfos.Add(TestConstantsRazzle.TestCertificateInfo2());

        handle.PrsId.Id = TestCopsId;

        return handle;
    }

    private static AutoMock GetMockWithDefaultPolicyRegistrations()
    {
        AutoMock mock = AutoMock.GetLoose();
        mock.Mock<IProcessHelper>().
                Setup(x => x.Execute(It.IsAny<TimeSpan>(), It.IsAny<string>(), It.IsAny<string>())).
                Returns((TimeSpan ts, string y, string z) => new ProcessHelperResult { ReturnCode = 0, Succeeded = true });

        mock.Mock<ICertificateFileAndStoreWrapper>();

        return mock;
    }

    /// <summary>
    /// The container will be unable to be built unless all named parameters are provided. This helps fill in the unused ones
    /// </summary>
    private NamedParameter[] ConstructorParameters(
        string? esrpFailedLogPath = null,
        string? esrpPerformanceLogPath = null,
        string? esrpConfigPath = null)
    {
        return
        [
            new("esrpFailedLogPath", esrpFailedLogPath ?? DefaultEsrpClientTestFolder),
            new("esrpPerformanceLogPath", esrpPerformanceLogPath ?? DefaultEsrpClientTestFolder),
            new("esrpConfigPath", esrpConfigPath ?? DefaultEsrpClientTestFolder),
        ];
    }

    private ProcessHelperResult FailAndWriteEsrpLogs(string command, string arguments,
        out string outputLog, out string responseLog, bool writeResponseLog = false, string? errorMessage = null)
    {
        errorMessage ??= "2022-04-07T14:20:52.0896553Z:Error: Exception";
        outputLog = string.Empty;
        responseLog = string.Empty;
        char[] trimChars = ['\\', '"'];

        var bits = arguments.Split(' ');
        for (var index = 0; index < bits.Length; index++)
        {
            if (bits[index].EqualsIgnoreCase("-f"))
            {
                string filePath = bits[index + 1].Trim(trimChars);
                File.WriteAllText(filePath, errorMessage);
                outputLog = filePath;
            }
            else if (writeResponseLog && string.Equals(bits[index], "-o", StringComparison.InvariantCultureIgnoreCase))
            {
                string filePath = bits[index + 1].Trim(trimChars);
                File.WriteAllText(filePath, FailedResponse);
                responseLog = filePath;
            }
        }
        return new ProcessHelperResult { ExecutablePath = command, Arguments = arguments, ReturnCode = -1 };
    }

    private ProcessHelperResult ReturnScanStatusResult(StatusCode statusCode, string command, string arguments,
        out string outputLog, out string responseLog, bool writeResponseLog = false, string? errorMessage = null)
    {
        outputLog = string.Empty;
        responseLog = string.Empty;
        char[] trimChars = ['\\', '"'];

        var bits = arguments.Split(' ');
        for (var index = 0; index < bits.Length; index++)
        {
            if (bits[index].EqualsIgnoreCase("-f"))
            {
                string filePath = bits[index + 1].Trim(trimChars);
                File.WriteAllText(filePath, errorMessage);
                outputLog = filePath;
            }
            else if (writeResponseLog && string.Equals(bits[index], "-o", StringComparison.InvariantCultureIgnoreCase))
            {
                string filePath = bits[index + 1].Trim(trimChars);
                File.WriteAllText(filePath, FailedResponse);
                responseLog = filePath;
            }
        }

        List<string> response = new();
        switch (statusCode)
        {
            case StatusCode.Inprogress:
                response.Add(ScanStatusInProgressResponse);
                return new ProcessHelperResult { ExecutablePath = command, Arguments = arguments, ReturnCode = 0, Succeeded = true, AllStandardOutputLines = response };
            case StatusCode.Pass:
                response.Add(ScanStatusSuccessResponse);
                return new ProcessHelperResult { ExecutablePath = command, Arguments = arguments, ReturnCode = 0, Succeeded = true, AllStandardOutputLines = response };
            case StatusCode.FailDoNotRetry:
                response.Add(ScanStatusDoNotRetryResponse);
                return new ProcessHelperResult { ExecutablePath = command, Arguments = arguments, ReturnCode = 0, Succeeded = true, AllStandardOutputLines = response };
            case StatusCode.FailCanRetry:
                response.Add(ScanStatusCanRetryResponse);
                return new ProcessHelperResult { ExecutablePath = command, Arguments = arguments, ReturnCode = 0, Succeeded = true, AllStandardOutputLines = response };
            case StatusCode.PendingAnalysis:
                response.Add(ScanStatusPendingAnalysisResponse);
                return new ProcessHelperResult { ExecutablePath = command, Arguments = arguments, ReturnCode = 0, Succeeded = true, AllStandardOutputLines = response };
            default:
                response.Add(ScanStatusInProgressResponse);
                return new ProcessHelperResult { ExecutablePath = command, Arguments = arguments, ReturnCode = 0, Succeeded = true, AllStandardOutputLines = response };
        }
    }

    private ProcessHelperResult ReturnSubmitScanResult(StatusCode statusCode, string command, string arguments,
       out string outputLog, out string responseLog, bool writeResponseLog = false, string? errorMessage = null)
    {
        outputLog = string.Empty;
        responseLog = string.Empty;
        char[] trimChars = ['\\', '"'];

        var bits = arguments.Split(' ');
        for (var index = 0; index < bits.Length; index++)
        {
            if (bits[index].EqualsIgnoreCase("-f"))
            {
                string filePath = bits[index + 1].Trim(trimChars);
                File.WriteAllText(filePath, errorMessage);
                outputLog = filePath;
            }
            else if (writeResponseLog && string.Equals(bits[index], "-o", StringComparison.InvariantCultureIgnoreCase))
            {
                string filePath = bits[index + 1].Trim(trimChars);
                File.WriteAllText(filePath, FailedResponse);
                responseLog = filePath;
            }
        }

        List<string> response = new();
        switch (statusCode)
        {
            case StatusCode.Inprogress:
                response.Add(SubmitScanInProgressResponse);
                return new ProcessHelperResult { ExecutablePath = command, Arguments = arguments, ReturnCode = 0, Succeeded = true, AllStandardOutputLines = response };
            case StatusCode.Pass:
                response.Add(SubmitScanSuccessResponse);
                return new ProcessHelperResult { ExecutablePath = command, Arguments = arguments, ReturnCode = 0, Succeeded = true, AllStandardOutputLines = response };
            case StatusCode.FailDoNotRetry:
                response.Add(SubmitScanDoNotRetryResponse);
                return new ProcessHelperResult { ExecutablePath = command, Arguments = arguments, ReturnCode = 0, Succeeded = true, AllStandardOutputLines = response };
            case StatusCode.FailCanRetry:
                response.Add(SubmitScanCanRetryResponse);
                return new ProcessHelperResult { ExecutablePath = command, Arguments = arguments, ReturnCode = 0, Succeeded = true, AllStandardOutputLines = response };
            case StatusCode.PendingAnalysis:
                response.Add(SubmitScanPendingAnalysisResponse);
                return new ProcessHelperResult { ExecutablePath = command, Arguments = arguments, ReturnCode = 0, Succeeded = true, AllStandardOutputLines = response };
            default:
                response.Add(SubmitScanInProgressResponse);
                return new ProcessHelperResult { ExecutablePath = command, Arguments = arguments, ReturnCode = 0, Succeeded = true, AllStandardOutputLines = response };
        }
    }

    private static string ConfigurePolicyFragmentsAndGetFolder()
    {
        var testPolicyFile = Path.ChangeExtension(TestCopsId.ToString(), ".json");
        var destinationPath = Path.Combine(SdxRootTempFolder, testPolicyFile);
        File.Copy(testPolicyFile, destinationPath, true);

        string esrpClientConfigurationFile = Path.Combine(SdxRootTempFolder, GenericConstants.ConfigJson);
        string esrpClientScanConfigurationFile = Path.Combine(SdxRootTempFolder, GenericConstants.ConfigScanJson);
        File.Copy(TestConstantsRazzle.AuthJson, Path.Combine(SdxRootTempFolder, TestConstantsRazzle.AuthJson), true);
        File.Copy(GenericConstants.ConfigJson, esrpClientConfigurationFile, true);
        File.Copy(GenericConstants.ConfigScanJson, esrpClientScanConfigurationFile, true);
        File.Copy(GenericConstants.PolicyJson, Path.Combine(SdxRootTempFolder, GenericConstants.PolicyJson), true);
        File.Copy(GenericConstants.PolicyScanJson, Path.Combine(SdxRootTempFolder, GenericConstants.PolicyScanJson), true);
        File.Copy(TestConstants.ScanPolicy_ShortWait, Path.Combine(SdxRootTempFolder, TestConstants.ScanPolicy_ShortWait), true);
        File.Copy(GenericConstants.PolicyDigestSignJson, Path.Combine(SdxRootTempFolder, GenericConstants.PolicyDigestSignJson), true);
        File.Copy(Path.Combine("ESRPConfig", GenericConstants.PolicyDigestLazyScanJson), Path.Combine(SdxRootTempFolder, GenericConstants.PolicyDigestLazyScanJson), true);
        File.Copy(Path.Combine("ESRPConfig", GenericConstants.PolicyDigestOnlyJson), Path.Combine(SdxRootTempFolder, GenericConstants.PolicyDigestOnlyJson), true);
        File.Copy("EmptyFile", Path.Combine(SdxRootTempFolder, "EmptyFile"), true);
        return SdxRootTempFolder;
    }

    /// <summary>
    /// Test: When SigningPrssEsrpClientUseTimeouts is false, RunEsrpClient uses session timeout (+1.5min) from config file instead of per-level overrides.
    /// </summary>
    [TestMethod]
    public void EsrpClientTimeouts_UseTimeoutsFalse_UsesSessionTimeout()
    {
        // Arrange
        Variables.SigningPrssEsrpClientUseTimeouts = false;
        int sessionSeconds = 10; // small value for test
        string customConfigPath = Path.Combine(SdxRootTempFolder, "custom_config.json");
        File.WriteAllText(customConfigPath, $"{{\"EsrpSessionTimeoutInSec\":{sessionSeconds}}}");
        Variables.EsrpClientConfigurationFile = customConfigPath;
        Variables.EsrpClientPath = "esrpclient.exe";
        Variables.SigningEsrpConfigDir = ConfigurePolicyFragmentsAndGetFolder();
        Variables.SigningEsrpCopsOverrideFiles = [Path.Combine(Variables.SigningEsrpConfigDir, $"{TestCopsId}.json")];
        Variables.SigningPrssEsrpClientMaxAttempts = 1;
        TimeSpan? capturedTimeout = null;
        BaseAutoMock.Mock<IProcessHelper>()
            .Setup(p => p.Execute(It.IsAny<TimeSpan>(), It.IsAny<string>(), It.IsAny<string>()))
            .Callback<TimeSpan, string, string>((t, exe, args) => capturedTimeout = t)
            .Returns(new ProcessHelperResult { ReturnCode = 0, Succeeded = true });

        EsrpSigner esrpSigner = BaseAutoMock.Create<EsrpSigner>(ConstructorParameters(esrpConfigPath: Variables.SigningEsrpConfigDir));

        // Act
        bool result = esrpSigner.AuthenticodeSign(CreateScenarioHandle(SigningType.TestSignOnly), TestSignInfos);

        // Assert
        Assert.IsTrue(result, "Expected signing to succeed");
        Assert.IsNotNull(capturedTimeout, "Timeout was not captured");
        var expected = TimeSpan.FromSeconds(sessionSeconds) + TimeSpan.FromMinutes(1.5);
        Assert.AreEqual(expected, capturedTimeout, "Expected session timeout (+1.5m) to be used when useTimeouts=false");
    }

    /// <summary>
    /// Test: When useTimeouts true and TestSign timeout set, that timeout is used.
    /// </summary>
    [TestMethod]
    public void EsrpClientTimeouts_UseTimeoutsTrue_TestSignTimeout()
    {
        Variables.SigningPrssEsrpClientUseTimeouts = true;
        Variables.SigningPrssEsrpClientTestSignTimeout = 30; // seconds
        Variables.SigningPrssEsrpClientFlightSignTimeout = null;
        Variables.SigningPrssEsrpClientProductionSignTimeout = null;
        Variables.EsrpClientPath = "esrpclient.exe";
        Variables.SigningEsrpConfigDir = ConfigurePolicyFragmentsAndGetFolder();
        Variables.SigningEsrpCopsOverrideFiles = [Path.Combine(Variables.SigningEsrpConfigDir, $"{TestCopsId}.json")];
        Variables.SigningPrssEsrpClientMaxAttempts = 1;
        Variables.EsrpClientConfigurationFile = Path.Combine(SdxRootTempFolder, "timeout_config_test.json");
        File.WriteAllText(Variables.EsrpClientConfigurationFile, "{\"EsrpSessionTimeoutInSec\":1000}"); // large value, should not be used
        TimeSpan? capturedTimeout = null;
        BaseAutoMock.Mock<IProcessHelper>()
            .Setup(p => p.Execute(It.IsAny<TimeSpan>(), It.IsAny<string>(), It.IsAny<string>()))
            .Callback<TimeSpan, string, string>((t, exe, args) => capturedTimeout = t)
            .Returns(new ProcessHelperResult { ReturnCode = 0, Succeeded = true });

        EsrpSigner esrpSigner = BaseAutoMock.Create<EsrpSigner>(ConstructorParameters(esrpConfigPath: Variables.SigningEsrpConfigDir));
        bool result = esrpSigner.AuthenticodeSign(CreateScenarioHandle(SigningType.TestSignOnly), TestSignInfos);
        Assert.IsTrue(result);
        Assert.AreEqual(TimeSpan.FromSeconds(Variables.SigningPrssEsrpClientTestSignTimeout.Value), capturedTimeout, "Expected test sign timeout to be used");
    }

    /// <summary>
    /// Test: When useTimeouts true and FlightSign timeout set, that timeout is used.
    /// </summary>
    [TestMethod]
    public void EsrpClientTimeouts_UseTimeoutsTrue_FlightSignTimeout()
    {
        Variables.SigningPrssEsrpClientUseTimeouts = true;
        Variables.SigningPrssEsrpClientFlightSignTimeout = 45;
        Variables.SigningPrssEsrpClientTestSignTimeout = null;
        Variables.SigningPrssEsrpClientProductionSignTimeout = null;
        Variables.EsrpClientPath = "esrpclient.exe";
        Variables.SigningEsrpConfigDir = ConfigurePolicyFragmentsAndGetFolder();
        Variables.SigningEsrpCopsOverrideFiles = [Path.Combine(Variables.SigningEsrpConfigDir, $"{TestCopsId}.json")];
        Variables.SigningPrssEsrpClientMaxAttempts = 1;
        Variables.EsrpClientConfigurationFile = Path.Combine(SdxRootTempFolder, "timeout_config_flight.json");
        File.WriteAllText(Variables.EsrpClientConfigurationFile, "{\"EsrpSessionTimeoutInSec\":1000}");
        TimeSpan? capturedTimeout = null;
        BaseAutoMock.Mock<IProcessHelper>()
            .Setup(p => p.Execute(It.IsAny<TimeSpan>(), It.IsAny<string>(), It.IsAny<string>()))
            .Callback<TimeSpan, string, string>((t, exe, args) => capturedTimeout = t)
            .Returns(new ProcessHelperResult { ReturnCode = 0, Succeeded = true });

        EsrpSigner esrpSigner = BaseAutoMock.Create<EsrpSigner>(ConstructorParameters(esrpConfigPath: Variables.SigningEsrpConfigDir));
        bool result = esrpSigner.AuthenticodeSign(CreateScenarioHandle(SigningType.FlightSignAlways), TestSignInfos);
        Assert.IsTrue(result);
        Assert.AreEqual(TimeSpan.FromSeconds(Variables.SigningPrssEsrpClientFlightSignTimeout.Value), capturedTimeout, "Expected flight sign timeout to be used");
    }

    /// <summary>
    /// Test: When useTimeouts true and ProductionSign timeout set, that timeout is used.
    /// </summary>
    [TestMethod]
    public void EsrpClientTimeouts_UseTimeoutsTrue_ProductionSignTimeout()
    {
        Variables.SigningPrssEsrpClientUseTimeouts = true;
        Variables.SigningPrssEsrpClientProductionSignTimeout = 90;
        Variables.SigningPrssEsrpClientTestSignTimeout = null;
        Variables.SigningPrssEsrpClientFlightSignTimeout = null;
        Variables.EsrpClientPath = "esrpclient.exe";
        Variables.SigningEsrpConfigDir = ConfigurePolicyFragmentsAndGetFolder();
        Variables.SigningEsrpCopsOverrideFiles = [Path.Combine(Variables.SigningEsrpConfigDir, $"{TestCopsId}.json")];
        Variables.SigningPrssEsrpClientMaxAttempts = 1;
        Variables.EsrpClientConfigurationFile = Path.Combine(SdxRootTempFolder, "timeout_config_prod.json");
        File.WriteAllText(Variables.EsrpClientConfigurationFile, "{\"EsrpSessionTimeoutInSec\":1000}");
        TimeSpan? capturedTimeout = null;
        BaseAutoMock.Mock<IProcessHelper>()
            .Setup(p => p.Execute(It.IsAny<TimeSpan>(), It.IsAny<string>(), It.IsAny<string>()))
            .Callback<TimeSpan, string, string>((t, exe, args) => capturedTimeout = t)
            .Returns(new ProcessHelperResult { ReturnCode = 0, Succeeded = true });

        EsrpSigner esrpSigner = BaseAutoMock.Create<EsrpSigner>(ConstructorParameters(esrpConfigPath: Variables.SigningEsrpConfigDir));
        bool result = esrpSigner.AuthenticodeSign(CreateScenarioHandle(SigningType.ReleaseSignAlways), TestSignInfos);
        Assert.IsTrue(result);
        Assert.AreEqual(TimeSpan.FromSeconds(Variables.SigningPrssEsrpClientProductionSignTimeout.Value), capturedTimeout, "Expected production sign timeout to be used");
    }

    /// <summary>
    /// Test: When useTimeouts true but specific timeout null, falls back to session timeout.
    /// </summary>
    [TestMethod]
    public void EsrpClientTimeouts_UseTimeoutsTrue_NullTimeoutFallsBackToSession()
    {
        Variables.SigningPrssEsrpClientUseTimeouts = true;
        Variables.SigningPrssEsrpClientTestSignTimeout = null;
        Variables.SigningPrssEsrpClientFlightSignTimeout = null;
        Variables.SigningPrssEsrpClientProductionSignTimeout = null;
        Variables.EsrpClientPath = "esrpclient.exe";
        Variables.SigningEsrpConfigDir = ConfigurePolicyFragmentsAndGetFolder();
        Variables.SigningEsrpCopsOverrideFiles = [Path.Combine(Variables.SigningEsrpConfigDir, $"{TestCopsId}.json")];
        Variables.SigningPrssEsrpClientMaxAttempts = 1;
        int sessionSeconds = 20;
        Variables.EsrpClientConfigurationFile = Path.Combine(SdxRootTempFolder, "timeout_config_fallback.json");
        File.WriteAllText(Variables.EsrpClientConfigurationFile, $"{{\"EsrpSessionTimeoutInSec\":{sessionSeconds}}}");
        TimeSpan? capturedTimeout = null;
        BaseAutoMock.Mock<IProcessHelper>()
            .Setup(p => p.Execute(It.IsAny<TimeSpan>(), It.IsAny<string>(), It.IsAny<string>()))
            .Callback<TimeSpan, string, string>((t, exe, args) => capturedTimeout = t)
            .Returns(new ProcessHelperResult { ReturnCode = 0, Succeeded = true });

        EsrpSigner esrpSigner = BaseAutoMock.Create<EsrpSigner>(ConstructorParameters(esrpConfigPath: Variables.SigningEsrpConfigDir));
        bool result = esrpSigner.AuthenticodeSign(CreateScenarioHandle(SigningType.FlightSignAlways), TestSignInfos);
        Assert.IsTrue(result);
        var expected = TimeSpan.FromSeconds(sessionSeconds) + TimeSpan.FromMinutes(1.5);
        Assert.AreEqual(expected, capturedTimeout, "Expected fallback to session timeout when per-level timeout null");
    }
}