// <copyright file="SignToolTests.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Signer.Tests;

using ES.Build.Signing.Library;

/// <summary>
/// Tests for SignTool implementation.
/// </summary>
[TestClass]
[DeploymentItem("TestData\\LongPathExample.txt")]
[DeploymentItem("TestData\\TestCertificateInfo.xml")]
[DeploymentItem("TestData\\TestCertificateInfo2.xml")]
public sealed class SignToolTests : TestBase
{
    private static AutoMock BaseAutoMock;

    private const int FilesCount = 10; // Random number to ensure threading works.

    private static readonly List<SignInfo> LongPathTestSignInfos = [];

    private static string NtTreeTempFolder { get; set; }

    private static readonly List<SignInfo> TestSignInfos = [];

    /// <summary>
    /// Per test class initialization.
    /// </summary>
    /// <param name="context">Object used to store information that is provided to unit tests.</param>
    [ClassInitialize]
    public static void ClassInitialize(TestContext context)
    {
        // Make a temp folders
        NtTreeTempFolder = Path.GetFullPath(Path.Combine(context.TestRunDirectory, TestConstantsRazzle.NtTreeEnv));
        Directory.CreateDirectory(NtTreeTempFolder);

        // Point _NTTREE at the test temp folder so that SignInfo creation doesn't fail
        Variables._NTTREE = NtTreeTempFolder;

        // Create temp files for signing.
        for (var i = 0; i <= FilesCount; i++)
        {
            string tempFile = Path.Combine(NtTreeTempFolder, Path.GetRandomFileName());
            File.WriteAllText(tempFile, "SignToolTests file.");
            TestSignInfos.Add(new SignInfo(tempFile));
        }

        // Create temp files on longpaths for signing
        string longDirectoryPath = File.ReadAllLines(@"LongPathExample.txt")[0];
        longDirectoryPath = Path.Combine(NtTreeTempFolder, longDirectoryPath);
        for (var i = 0; i <= FilesCount; i++)
        {
            Directory.CreateDirectory(longDirectoryPath);
            string tempFile = Path.Combine(longDirectoryPath, Path.GetRandomFileName());
            File.WriteAllText(tempFile, "SignToolTests file.");
            LongPathTestSignInfos.Add(new SignInfo(tempFile));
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

        Variables._NTTREE = null;
    }

    public static CertificateInfo GetTestCertificateInfo(HashAlgorithm? hashAlgorithm = HashAlgorithm.Sha256, AlgorithmType algorithmType = AlgorithmType.Sha2)
    {
        var certificateInfo = new CertificateInfo
        {
            HashAlgorithm = hashAlgorithm,
            AlgorithmType = algorithmType,
            EkuType = "unknown",
            TestCertificateDetails = new TestCertificateDetails(),
            FlightCertificateDetails = new FlightCertificateDetails()
            {
                SignToolCommandArguments = "command"
            },
            Subject = new CertificateSubject()
            {
                CommonName = "Microsoft Corporation",
                CountryOrRegion = "US",
                Location = "Redmond",
                Origin = "Microsoft Corporation",
                State = "Washington"
            }
        };

        EnhancedKeyUsage eku = new()
        {
            Type = "Cs",
            Value = "1.3.6.1.5.5.7.3.3"
        };
        certificateInfo.Ekus.Add(eku);

        return certificateInfo;
    }

    [TestInitialize]
    public override void TestInitialize()
    {
        base.TestInitialize();
        BaseAutoMock = DefaultAutoMock();

        // Environment variables may be set and changed as part of the tests, ensure that they can be restored to their original values.
        Variables.BuildSignedWithPrsFlightCert = null;
    }

    [TestMethod]
    public void SignToolSignPathDefault()
    {
        SignTool testSignTool = BaseAutoMock.Create<SignTool>();
        Assert.IsTrue(string.IsNullOrEmpty(testSignTool.SignToolPath));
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
        Assert.IsFalse(testSignTool.AuthenticodeSign(TestHandle(), []));
    }

    [TestMethod]
    public void SignThrowsWhenFileNotFound()
    {
        SignTool testSignTool = BaseAutoMock.Create<SignTool>();
        Assert.IsFalse(testSignTool.AuthenticodeSign(TestHandle(), [new SignInfo("foo")]));
    }

    [TestMethod]
    public void SignReturnsTrueWhenSigningSucceedsWithEkuLookup()
    {
        BaseAutoMock.Mock<IThumbprintProvider>()
            .Setup(x => x.GetTestCertThumbprint(It.IsAny<CertificateInfo>()))
            .Returns("0987654321"); // Different value from what's in the certinfo

        BaseAutoMock.Mock<IToolWrapperFactory>()
            .Setup(x => x.GetSigningTool(It.IsAny<ScenarioHandle>(), It.IsAny<ISigningTelemetry>()))
            .Returns(BaseAutoMock.Mock<IToolWrapper>().Object);

        SignTool testSignTool = BaseAutoMock.Create<SignTool>();
        Assert.IsTrue(testSignTool.AuthenticodeSign(TestHandle(), TestSignInfos), "Sign did not return true on SignTool succeeding.");
    }

    [TestMethod]
    public void SignCanTargetFilesOnLongPaths()
    {
        BaseAutoMock.Mock<IToolWrapperFactory>()
            .Setup(x => x.GetSigningTool(It.IsAny<ScenarioHandle>(), It.IsAny<ISigningTelemetry>()))
            .Returns(BaseAutoMock.Mock<IToolWrapper>().Object);

        SignTool testSignTool = BaseAutoMock.Create<SignTool>();

        Assert.IsTrue(testSignTool.AuthenticodeSign(TestHandle(), LongPathTestSignInfos), "Sign was unable to target a file on a longpath.");
    }

    [TestMethod]
    public void SignReturnsFalseWhenSigningFails()
    {
        BaseAutoMock.Mock<IProcessHelper>().
            Setup(x => x.Execute(It.IsAny<TimeSpan>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Action<string>>(), It.IsAny<bool>(), It.IsAny<bool>(), It.IsAny<bool>())).
            Returns((TimeSpan timeout, string command, string arguments, Action<string> traceMethod, bool saveStandardOutput, bool logTimeoutAsError, bool runAsAdmin) => new ProcessHelperResult
            {
                ExecutablePath = command, Arguments = arguments, ReturnCode = -1, AllStandardOutputLines = ["SignTool Error:", "Invalid SHA1 hash format: ABCD"]
            });

        BaseAutoMock.Mock<IToolWrapperFactory>()
            .Setup(x => x.GetSigningTool(It.IsAny<ScenarioHandle>(), It.IsAny<ISigningTelemetry>()))
            .Returns(BaseAutoMock.Mock<IToolWrapper>().Object);


        SignTool testSignTool = BaseAutoMock.Create<SignTool>();
        Assert.IsFalse(testSignTool.AuthenticodeSign(TestHandle(), TestSignInfos.Take(1).ToList()), "Sign did not return false on SignTool failing.");
    }

    [TestMethod]
    public void SignReturnsFalseWhenParallelSigningFails()
    {
        BaseAutoMock.Mock<IProcessHelper>().
            Setup(x => x.Execute(It.IsAny<TimeSpan>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Action<string>>(), It.IsAny<bool>(), It.IsAny<bool>(), It.IsAny<bool>())).
            Returns((TimeSpan timeout, string command, string arguments, Action<string> traceMethod, bool saveStandardOutput, bool logTimeoutAsError, bool runAsAdmin) => new ProcessHelperResult { ExecutablePath = command, Arguments = arguments, ReturnCode = -1 });

        BaseAutoMock.Mock<IToolWrapperFactory>()
            .Setup(x => x.GetSigningTool(It.IsAny<ScenarioHandle>(), It.IsAny<ISigningTelemetry>()))
            .Returns(BaseAutoMock.Mock<IToolWrapper>().Object);
        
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
        Assert.IsFalse(testSignTool.AuthenticodeDigestSign(TestHandle(), []));
    }

    [TestMethod]
    public void DigestSignFailsWhenFileNotFound()
    {
        SignTool testSignTool = BaseAutoMock.Create<SignTool>();
        Assert.IsFalse(testSignTool.AuthenticodeDigestSign(TestHandle(), [new ("foo")]));
    }

    [TestMethod]
    public void DigestSignReturnsTrueWhenSigningSucceeds()
    {
        BaseAutoMock.Mock<IAuthenticodeEsrpSign>().
            Setup(x => x.AuthenticodeSign(It.IsAny<ScenarioHandle>(), It.IsAny<List<SignInfo>>())).
            Returns(true);

        SignTool testSignTool = BaseAutoMock.Create<SignTool>();
        Assert.IsTrue(testSignTool.AuthenticodeDigestSign(TestHandle(), TestSignInfos), "Sign did not return true on SignTool succeeding.");
    }

    [TestMethod]
    public void DigestSignReturnsFalseWhenSigningFails()
    {
        BaseAutoMock.Mock<IProcessHelper>().
                Setup(x => x.Execute(It.IsAny<TimeSpan>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Action<string>>())).
                Returns((Action<string> x, string command, string arguments) => new ProcessHelperResult { ExecutablePath = command, Arguments = arguments, ReturnCode = -1 });

        SignTool testSignTool = BaseAutoMock.Create<SignTool>();
        Assert.IsFalse(testSignTool.AuthenticodeDigestSign(TestHandle(), TestSignInfos), "Sign did not return false on SignTool failing.");
    }

    [TestMethod]
    public void IsEnvironmentFlightSignConfiguredReturnsTrueWhenConfigured()
    {
        Variables.BuildSignedWithPrsFlightCert = "1";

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

    [TestMethod]
    public void VsixSignToolIsExecutedWithTraceMethod()
    {
        IVsixToolWrapper vsixToolWrapper = BaseAutoMock.Create<VsixToolWrapper>();
        BaseAutoMock.Mock<IVsixToolWrapper>()
            .Setup(x => x.TraceFunction)
            .Returns(vsixToolWrapper.TraceFunction);

        BaseAutoMock.Mock<IToolWrapperFactory>()
            .Setup(x => x.GetSigningTool(It.IsAny<ScenarioHandle>(), It.IsAny<ISigningTelemetry>()))
            .Returns(BaseAutoMock.Mock<IVsixToolWrapper>().Object);

        ScenarioHandle scenarioHandle = TestHandle();
        scenarioHandle.Scenario!.SigningTool = "VSIXSIGNTOOL";

        SignTool testSignTool = BaseAutoMock.Create<SignTool>();
        Assert.IsTrue(testSignTool.AuthenticodeSign(scenarioHandle, TestSignInfos.Take(1).ToList()), "Sign did not return true on VsixSignTool success.");
        BaseAutoMock.Mock<IProcessHelper>()
            .Verify(x => x.Execute(It.IsAny<TimeSpan>(), It.IsAny<string>(), It.IsAny<string>(), It.IsNotNull<Action<string>>(), It.IsAny<bool>(), It.IsAny<bool>(), It.IsAny<bool>()), "Process execute not called with expected arguments.");
    }

    [TestMethod]
    [DataRow(ErrorCodes.CoseSignEmptySourceFileError, "")]
    [DataRow(ErrorCodes.UnhandledException, "The payload to sign is empty.")]
    public void TestCoseSignToolRetry(int coseSignErrorCode, string coseSignErrorMessage)
    {
        Variables.CoseSignExePath = Path.Combine(Environment.CurrentDirectory, "external", "CoseSignTool", "CoseSignTool.exe");
        ICoseToolWrapper coseToolWrapper = BaseAutoMock.Create<CoseToolWrapper>();
        BaseAutoMock.Mock<IToolWrapperFactory>()
            .Setup(x => x.GetSigningTool(It.IsAny<ScenarioHandle>(), It.IsAny<ISigningTelemetry>()))
            .Returns(coseToolWrapper);

        BaseAutoMock.Mock<IProcessHelper>().
                SetupSequence(x => x.Execute(It.IsAny<TimeSpan>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Action<string>>(), It.IsAny<bool>(), It.IsAny<bool>(), It.IsAny<bool>()))
                .Returns(new ProcessHelperResult { ReturnCode = coseSignErrorCode, OutputErrorLines = [coseSignErrorMessage] })
                .Returns(new ProcessHelperResult { ReturnCode = 0, Succeeded = true });

        ScenarioHandle scenarioHandle = new() { Scenario = new() };
        scenarioHandle.CertificateInfos.Add(TestConstantsRazzle.TestCertificateInfo());
        scenarioHandle.Scenario!.SigningTool = "COSESIGNTOOL";

        SignTool testSignTool = BaseAutoMock.Create<SignTool>();
        bool result = testSignTool.AuthenticodeSign(scenarioHandle, TestSignInfos.Take(1).ToList());
        Assert.IsTrue(result, "Sign did not return true on CoseSignTool AuthenticodeSign.");
    }

    [TestMethod]
    public void TestToolRetry_WithWin32Exception()
    {
        BaseAutoMock.Mock<IToolWrapperFactory>()
            .Setup(x => x.GetSigningTool(It.IsAny<ScenarioHandle>(), It.IsAny<ISigningTelemetry>()))
            .Returns(BaseAutoMock.Mock<IToolWrapper>().Object);

        BaseAutoMock.Mock<IProcessHelper>().
                SetupSequence(x => x.Execute(It.IsAny<TimeSpan>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Action<string>>(), It.IsAny<bool>(), It.IsAny<bool>(), It.IsAny<bool>()))
                .Returns(new ProcessHelperResult { ReturnCode = (int) ErrorCodes.WIN32_ERROR_SXS_CANT_GEN_ACTCTX, })
                .Returns(new ProcessHelperResult { ReturnCode = 0, Succeeded = true });

        ScenarioHandle scenarioHandle = new() { Scenario = new() };
        scenarioHandle.CertificateInfos.Add(TestConstantsRazzle.TestCertificateInfo());

        SignTool testSignTool = BaseAutoMock.Create<SignTool>();
        bool result = testSignTool.AuthenticodeSign(scenarioHandle, TestSignInfos.Take(1).ToList());
        Assert.IsTrue(result, "Sign did not return true.");
        BaseAutoMock
            .Mock<IProcessHelper>()
            .Verify(x => x.Execute(It.IsAny<TimeSpan>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Action<string>>(), It.IsAny<bool>(), It.IsAny<bool>(), It.IsAny<bool>()), Times.Exactly(2));
    }

    private static ScenarioHandle TestHandle()
    {
        ScenarioDescription scenarioDescription = new("TestScenario");

        Scenario testScenario = new()
        {
            Name = "TestScenario",
            EkuType = "cs",
            Algorithm = AlgorithmType.Sha2,
            Hash = HashType.File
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

        return handle;
    }

    private static AutoMock DefaultAutoMock()
    {
        string? storeName = string.Empty;
        AutoMock mock = AutoMock.GetLoose();
        mock.Mock<IProcessHelper>().
            Setup(x => x.Execute(It.IsAny<TimeSpan>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Action<string>>(), It.IsAny<bool>(), It.IsAny<bool>(), It.IsAny<bool>())).
            Returns((TimeSpan timeout, string command, string arguments, Action<string> traceMethod, bool saveStandardOutput, bool logTimeoutAsError, bool runAsAdmin) => new ProcessHelperResult { ExecutablePath = command, Arguments = arguments, ReturnCode = 0, Succeeded = true });
        mock.Mock<IThumbprintProvider>().
            Setup(x => x.GetTestCertThumbprint(It.IsAny<CertificateInfo>())).
            Returns("1234567890");
        mock.Mock<IThumbprintProvider>().
            Setup(x => x.GetTestCertThumbprint(It.IsAny<CertificateInfo>(), It.IsAny<X509Certificate2Collection>(), It.IsAny<X509Certificate2Collection>(),
            out storeName, It.IsAny<string>())).
            Returns("1234567890");

        return mock;
    }
}