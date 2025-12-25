// <copyright file="ToolWrapperTests.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Signer.Tests.ToolWrapper;

using ES.Build.Certificates;
using ES.Build.Signing.Utilities;
/// <summary>
/// Tests for tool wrapper implementations.
/// </summary>
[TestClass]
[DeploymentItem("TestData\\LongPathExample.txt")]
[DeploymentItem("TestData\\TestCertificate2030Expiration.cer")]
[DeploymentItem("TestData\\TestNuget.nupkg")]
[DeploymentItem("TestData\\TestSbom.spdx.json")]
public sealed class ToolWrapperTests : TestBase
{
    private const int FilesCount = 10; // Random number to ensure threading works.

    private static string? UserDomainName { get; set; }

    private static readonly List<SignInfo> TestSignInfos = [];

    private static readonly List<SignInfo> LongPathTestSignInfos = [];

    private const string TestBinaryFileIdHash = "testBinaryFileIdHash";

    private const string SignToolRingedPath = @"os\tools\Ringed\TheWays\external\DesktopSigningTools\signtool.exe";

    private static string? NtTreeTempFolder { get; set; }
    private static string? SignToolPath { get; set; }

    private static X509Certificate2? TestCert { get; set; }

    private static AutoMock? BaseAutoMock;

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

        string signingToolsFolder = Path.GetFullPath(Path.Combine(context.TestRunDirectory, Path.GetDirectoryName(SignToolRingedPath)));
        Directory.CreateDirectory(signingToolsFolder);
        SignToolPath = Path.GetFullPath(Path.Combine(context.TestRunDirectory, SignToolRingedPath));

        // Point _NTTREE at the test temp folder so that SignInfo creation doesn't fail
        Variables._NTTREE = NtTreeTempFolder;

        // Create fake signtool.exe (won't be used, but the file needs to exist)
        File.WriteAllBytes(SignToolPath, []);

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
        Directory.CreateDirectory(longDirectoryPath);
        for (int i = 0; i <= FilesCount; i++)
        {
            string tempFile = Path.Combine(longDirectoryPath, Path.GetRandomFileName());
            File.WriteAllText(tempFile, "SignToolTests file.");
            LongPathTestSignInfos.Add(new SignInfo(tempFile));
        }

        // Create a temp cert
        TestCert = X509CertificateLoader.LoadCertificate(File.ReadAllBytes("TestCertificate2030Expiration.cer"));
        string s = TestCert == null ? "TestCert could not be loaded." : "TestCert thumbprint is " + TestCert?.Thumbprint;
        Console.WriteLine(s);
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

        TestCert?.Dispose();
    }

    /// <summary>
    /// Per test method initialization.
    /// </summary>
    [TestInitialize]
    public override void TestInitialize()
    {
        base.TestInitialize();
        BaseAutoMock = DefaultAutoMock();
        Variables.Temp = TestContext!.TestRunDirectory;

        // set up user variables
        Variables.UserName = "testuser";
        Variables.UserDomain = "testdomain";
        UserDomainName = Path.Combine(Variables.UserDomain, Variables.UserName);
    }

    [TestMethod]
    public void GetsCorrectSignToolForGivenScenario()
    {
        Dictionary<string, Type> toolNameAndToolWrapperType = new()
        {
            { "VsixSignTool", typeof(IVsixToolWrapper) },
            { "Nuget", typeof(INugetToolWrapper) },
            { "SignTool", typeof(ISignToolWrapper) },
            { "CoseSignTool", typeof(ICoseToolWrapper) },
            { "CoseSignToolEmbed", typeof(ICoseEmbedToolWrapper) }
        };

        foreach (KeyValuePair<string, Type> pair in toolNameAndToolWrapperType)
        {
            ScenarioHandle scenarioHandle = TestHandle(HashType.File, null, pair.Key);
            ISigningTelemetry signingTelemetry = new SigningTelemetry();

            ToolWrapperFactory toolWrapperFactory = new();
            IToolWrapper toolWrapper = toolWrapperFactory.GetSigningTool(scenarioHandle, signingTelemetry);

            Assert.IsInstanceOfType(toolWrapper, pair.Value);
        }
    }

    [TestMethod]
    public void UseCoseSignToolWhenSetInScenario()
    {
        BaseAutoMock?.Mock<IToolWrapperFactory>()
            .Setup(x => x.GetSigningTool(It.IsAny<ScenarioHandle>(), It.IsAny<ISigningTelemetry>()))
            .Returns(BaseAutoMock.Mock<ICoseToolWrapper>().Object);

        BaseAutoMock?.Mock<IThumbprintProvider>()
            .Setup(x => x.GetTestCertThumbprint(It.IsAny<CertificateInfo>()))
            .Returns(TestConstantsRazzle.TestCertificateThumbprint);

        SignTool? testSignTool = BaseAutoMock?.Create<SignTool>();
        _ = testSignTool?.AuthenticodeSign(TestHandle(HashType.File, null, "CoseSignTool"), TestSignInfos);

        BaseAutoMock?.Mock<ICoseToolWrapper>().Verify(x => x.GenerateTestSignCommandArguments(
            It.IsAny<SignInfo>(), It.IsAny<bool>()), Times.AtLeastOnce);
        BaseAutoMock?.Mock<IVsixToolWrapper>().Verify(x => x.GenerateTestSignCommandArguments(
            It.IsAny<SignInfo>(), It.IsAny<bool>()), Times.Never);
        BaseAutoMock?.Mock<INugetToolWrapper>().Verify(x => x.GenerateTestSignCommandArguments(
            It.IsAny<SignInfo>(), It.IsAny<bool>()), Times.Never);
        BaseAutoMock?.Mock<ISignToolWrapper>().Verify(x => x.GenerateTestSignCommandArguments(
            It.IsAny<SignInfo>(), It.IsAny<bool>()), Times.Never);
    }

    [TestMethod]
    public void UseVsixSignToolWhenSetInScenario()
    {
        BaseAutoMock?.Mock<IToolWrapperFactory>()
            .Setup(x => x.GetSigningTool(It.IsAny<ScenarioHandle>(), It.IsAny<ISigningTelemetry>()))
            .Returns(BaseAutoMock.Mock<IVsixToolWrapper>().Object);

        BaseAutoMock?.Mock<IThumbprintProvider>()
            .Setup(x => x.GetTestCertThumbprint(It.IsAny<CertificateInfo>()))
            .Returns(TestConstantsRazzle.TestCertificateThumbprint);

        SignTool? testSignTool = BaseAutoMock?.Create<SignTool>();
        _ = testSignTool?.AuthenticodeSign(TestHandle(HashType.File, null, "VsixSignTool"), TestSignInfos);

        BaseAutoMock?.Mock<IVsixToolWrapper>().Verify(x => x.GenerateTestSignCommandArguments(
            It.IsAny<SignInfo>(), It.IsAny<bool>()), Times.AtLeastOnce);
        BaseAutoMock?.Mock<INugetToolWrapper>().Verify(x => x.GenerateTestSignCommandArguments(
            It.IsAny<SignInfo>(), It.IsAny<bool>()), Times.Never);
        BaseAutoMock?.Mock<ISignToolWrapper>().Verify(x => x.GenerateTestSignCommandArguments(
            It.IsAny<SignInfo>(), It.IsAny<bool>()), Times.Never);
        BaseAutoMock?.Mock<ICoseToolWrapper>().Verify(x => x.GenerateTestSignCommandArguments(
            It.IsAny<SignInfo>(), It.IsAny<bool>()), Times.Never);
    }

    [TestMethod]
    public void UseNugetExeWhenSetInScenario()
    {
        BaseAutoMock?.Mock<IToolWrapperFactory>()
            .Setup(x => x.GetSigningTool(It.IsAny<ScenarioHandle>(), It.IsAny<ISigningTelemetry>()))
            .Returns(BaseAutoMock.Mock<INugetToolWrapper>().Object);

        BaseAutoMock?.Mock<IThumbprintProvider>()
            .Setup(x => x.GetTestCertThumbprint(It.IsAny<CertificateInfo>()))
            .Returns(TestConstantsRazzle.TestCertificateThumbprint);

        SignTool? testSignTool = BaseAutoMock?.Create<SignTool>();
        _ = testSignTool?.AuthenticodeSign(TestHandle(HashType.File, null, "Nuget"), TestSignInfos);

        BaseAutoMock?.Mock<INugetToolWrapper>().Verify(x => x.GenerateTestSignCommandArguments(
            It.IsAny<SignInfo>(), It.IsAny<bool>()), Times.AtLeastOnce);
        BaseAutoMock?.Mock<IVsixToolWrapper>().Verify(x => x.GenerateTestSignCommandArguments(
            It.IsAny<SignInfo>(), It.IsAny<bool>()), Times.Never);
        BaseAutoMock?.Mock<ISignToolWrapper>().Verify(x => x.GenerateTestSignCommandArguments(
            It.IsAny<SignInfo>(), It.IsAny<bool>()), Times.Never);
        BaseAutoMock?.Mock<ICoseToolWrapper>().Verify(x => x.GenerateTestSignCommandArguments(
            It.IsAny<SignInfo>(), It.IsAny<bool>()), Times.Never);
    }

    [TestMethod]
    public void NugetGenerateTestSignCommandArguments_ExpectedOutput()
    {
        Variables.NuGetExePath = @"c:\nugetpath\nuget.exe";
        string expectedValue = $"sign \"c:\\filename\" -CertificateFingerprint {TestConstantsRazzle.TestCertificateThumbprint} -CertificateStoreName My -NonInteractive -Overwrite";
        CertificateInfo testCertificate = SignToolTests.GetTestCertificateInfo();
        SignInfo signInfo = new(@"c:\filename");

        NugetToolWrapper? tool = BaseAutoMock?.Create<NugetToolWrapper>();
        tool?.Prepare(testCertificate, TestConstantsRazzle.TestCertificateThumbprint, CertStoreNames.Test);

        string? actualValue = tool?.GenerateTestSignCommandArguments(signInfo, false);
        Assert.AreEqual(expectedValue, actualValue);
    }

    [TestMethod]
    public void CoseGenerateTestSignCommandArguments_ExpectedOutput()
    {
        Variables.TestCertificatesStoreName ??= CertStoreNames.My;

        string filePath = Path.Combine(Environment.CurrentDirectory, "sourceFile.json");
        File.WriteAllText(filePath, "{}");
        string cosePath = Path.ChangeExtension(filePath, ".cose");

        string expectedValue = $@"Sign /Payload ""{filePath}"" /SignatureFile ""{cosePath}"" /Thumbprint {TestConstantsRazzle.TestCertificateThumbprint} /StoreName {Variables.TestCertificatesStoreName} /ContentType application/spdx+json";
        CertificateInfo testCertificate = SignToolTests.GetTestCertificateInfo();

        SignInfo signInfo = new(filePath);

        CoseToolWrapper? tool = BaseAutoMock?.Create<CoseToolWrapper>();
        tool?.Prepare(testCertificate, TestConstantsRazzle.TestCertificateThumbprint, CertStoreNames.My);

        string? actualValue = tool?.GenerateTestSignCommandArguments(signInfo, false);
        Assert.AreEqual(expectedValue, actualValue);
    }

    [TestMethod]
    public void CoseEmbedGenerateTestSignCommandArguments_ExpectedOutput()
    {
        Variables.TestCertificatesStoreName ??= CertStoreNames.My;

        string filePath = Path.Combine(Environment.CurrentDirectory, "sourceFile.json");
        File.WriteAllText(filePath, "{}");
        string cosePath = Path.ChangeExtension(filePath, ".csm");

        string expectedValue = $@"Sign /Payload ""{filePath}"" /SignatureFile ""{cosePath}"" /Thumbprint {TestConstantsRazzle.TestCertificateThumbprint} /StoreName {Variables.TestCertificatesStoreName} /EmbedPayload /ContentType application/spdx+json";
        CertificateInfo testCertificate = SignToolTests.GetTestCertificateInfo();
        SignInfo signInfo = new(filePath);

        CoseEmbedToolWrapper? tool = BaseAutoMock?.Create<CoseEmbedToolWrapper>();
        tool?.Prepare(testCertificate, TestConstantsRazzle.TestCertificateThumbprint, CertStoreNames.My);

        string? actualValue = tool?.GenerateTestSignCommandArguments(signInfo, false);
        Assert.AreEqual(expectedValue, actualValue);
    }

    [TestMethod]
    public void WriteCertToFileAndDelete()
    {
        X509Certificate2? cert = CertificateRequestHelper.CreateECDsaTestCertificate("CN=TestingCertOfAwesome");
        BaseAutoMock?.Mock<ICertificateFileAndStoreWrapper>().Setup(x => x.GetCertByThumbprint(It.IsAny<string>())).Returns(cert);

        // Force the mock to execute real code
        SignCertificateFileAndStoreWrapper certStoreWrapper = new();
        string pwd = TestCertificatePasswordProvider.GeneratePasswordString();
        BaseAutoMock?.Mock<ICertificateFileAndStoreWrapper>().Setup(x => x.WriteCertToRandomTempFolder(It.IsAny<X509Certificate2>(), It.IsAny<string>()))
            .Returns(() => certStoreWrapper.WriteCertToRandomTempFolder(cert!, pwd));

        // Write the cert to file
        VsixToolWrapper? toolWrapper = BaseAutoMock?.Create<VsixToolWrapper>();
        CertificateInfo certInfo = SignToolTests.GetTestCertificateInfo();
        toolWrapper?.Prepare(certInfo, "thumbprint", CertStoreNames.Test);
        Assert.IsTrue(File.Exists(toolWrapper?.CertFilePath), $"The cert at {toolWrapper?.CertFilePath} should exist.");

        // Now delete it on cleanup
        toolWrapper?.Cleanup();
        Assert.IsFalse(File.Exists(toolWrapper?.CertFilePath), $"The cert at {toolWrapper?.CertFilePath} should not exist.");
    }

    [TestMethod]
    [ExpectedException(typeof(SignerException))]
    public void WriteCertToFileThrowsOnNonExportableCert()
    {
        SignCertificateFileAndStoreWrapper? wrapper = BaseAutoMock?.Create<SignCertificateFileAndStoreWrapper>();
        wrapper?.WriteCertToRandomTempFolder(TestCert!, "password");
    }

    [TestMethod]
    [ExpectedException(typeof(SignerException))]
    public void GenerateTestSignCommandArgumentsThrowsWhenCertificateDetailsNull()
    {
        ScenarioHandle handle = TestHandle();
        SignToolWrapper? tool = BaseAutoMock?.Create<SignToolWrapper>(new NamedParameter[] { new("handle", handle) });
        tool?.GenerateTestSignCommandArguments(TestSignInfos[0], false);
    }

    [TestMethod]
    public void GenerateTestSignCommandArguments_HashTypeFile()
    {
        Variables.SignToolPath = SignToolPath;

        string expectedValue = $"sign /v /debug /nph /a /r \"Microsoft Testing Root Certificate Authority 2010\" /sha1 {TestConstantsRazzle.TestCertificateThumbprint} /fd certHash /s {CertStoreNames.Test} /d \"{UserDomainName}\"";
        CertificateInfo testCertificate = SignToolTests.GetTestCertificateInfo();
        SignInfo signInfo = new(string.Empty);

        SignToolWrapper? tool = BaseAutoMock?.Create<SignToolWrapper>(new NamedParameter[] { new("handle", TestHandle(HashType.File)) });
        tool?.Prepare(testCertificate, TestConstantsRazzle.TestCertificateThumbprint, CertStoreNames.Test);

        string? actualValue = tool?.GenerateTestSignCommandArguments(signInfo, false);
        Assert.AreEqual(expectedValue, actualValue);
    }

    [TestMethod]
    public void GenerateTestSignCommandArguments_HashTypeBlock()
    {
        Variables.SignToolPath = SignToolPath;

        string expectedValue = $"sign /v /debug /a /r \"Microsoft Testing Root Certificate Authority 2010\" /sha1 {TestConstantsRazzle.TestCertificateThumbprint} /fd certHash /s {CertStoreNames.Test} /d \"{UserDomainName}\"";
        CertificateInfo testCertificate = SignToolTests.GetTestCertificateInfo();
        SignInfo signInfo = new(string.Empty);

        SignToolWrapper? tool = BaseAutoMock?.Create<SignToolWrapper>(new NamedParameter[] { new("handle", TestHandle(HashType.Block)) });
        tool?.Prepare(testCertificate, TestConstantsRazzle.TestCertificateThumbprint, CertStoreNames.Test);

        string? actualValue = tool?.GenerateTestSignCommandArguments(signInfo, false);
        Assert.AreEqual(expectedValue, actualValue);
    }

    [TestMethod]
    public void GenerateTestSignCommandArguments_HashTypePage()
    {
        Variables.SignToolPath = SignToolPath;

        string expectedValue = $"sign /v /debug /ph /a /r \"Microsoft Testing Root Certificate Authority 2010\" /sha1 {TestConstantsRazzle.TestCertificateThumbprint} /fd certHash /s {CertStoreNames.Test} /d \"{UserDomainName}\"";
        CertificateInfo testCertificate = SignToolTests.GetTestCertificateInfo();
        SignInfo signInfo = new(string.Empty);

        SignToolWrapper? tool = BaseAutoMock?.Create<SignToolWrapper>(new NamedParameter[] { new("handle", TestHandle(HashType.Page)) });
        tool?.Prepare(testCertificate, TestConstantsRazzle.TestCertificateThumbprint, CertStoreNames.Test);

        string? actualValue = tool?.GenerateTestSignCommandArguments(signInfo, false);
        Assert.AreEqual(expectedValue, actualValue);
    }

    [TestMethod]
    public void GenerateTestSignCommandArguments_AdditionalSignature()
    {
        Variables.SignToolPath = SignToolPath;

        string expectedValue = $"sign /v /debug /as /a /r \"Microsoft Testing Root Certificate Authority 2010\" /sha1 {TestConstantsRazzle.TestCertificateThumbprint} /fd certHash /s {CertStoreNames.Test} /d \"{UserDomainName}\"";
        CertificateInfo testCertificate = SignToolTests.GetTestCertificateInfo();

        SignToolWrapper? tool = BaseAutoMock?.Create<SignToolWrapper>(new NamedParameter[] { new("handle", TestHandle(HashType.Block)) });
        tool?.Prepare(testCertificate, TestConstantsRazzle.TestCertificateThumbprint, CertStoreNames.Test);

        string? actualValue = tool?.GenerateTestSignCommandArguments(new SignInfo(string.Empty), true);
        Assert.AreEqual(expectedValue, actualValue);
    }

    [TestMethod]
    public void GenerateTestSignCommandArguments_BinaryFileIdHash()
    {
        Variables.SignToolPath = SignToolPath;

        string expectedValue = $"sign /v /debug /a /r \"Microsoft Testing Root Certificate Authority 2010\" /sha1 {TestConstantsRazzle.TestCertificateThumbprint} /fd certHash /s {CertStoreNames.Test} /d \"{UserDomainName}\" /sa 1.3.6.1.4.1.311.10.3.28 testBinaryFileIdHash";
        CertificateInfo testCertificate = SignToolTests.GetTestCertificateInfo();

        SignToolWrapper? tool = BaseAutoMock?.Create<SignToolWrapper>(new NamedParameter[] { new("handle", TestHandle(HashType.Block)) });
        tool?.Prepare(testCertificate, TestConstantsRazzle.TestCertificateThumbprint, CertStoreNames.Test);

        string? actualValue = tool?.GenerateTestSignCommandArguments(new SignInfo(string.Empty, TestBinaryFileIdHash), false);
        Assert.AreEqual(expectedValue, actualValue);
    }

    [TestMethod]
    public void GenerateTestSignCommandArguments_File()
    {
        Variables.SignToolPath = SignToolPath;

        string expectedValue = $"sign /v /debug /a /r \"Microsoft Testing Root Certificate Authority 2010\" /sha1 {TestConstantsRazzle.TestCertificateThumbprint} /fd certHash /s {CertStoreNames.Test} /d \"{UserDomainName}\" \"\\\\?\\c:\\filetosign.exe\"";
        CertificateInfo testCertificate = SignToolTests.GetTestCertificateInfo();
        SignInfo signInfo = new("c:\\filetosign.exe");

        SignToolWrapper? tool = BaseAutoMock?.Create<SignToolWrapper>(new NamedParameter[] { new("handle", TestHandle(HashType.Block)) });
        tool?.Prepare(testCertificate, TestConstantsRazzle.TestCertificateThumbprint, CertStoreNames.Test);

        string? actualValue = tool?.GenerateTestSignCommandArguments(signInfo, false);
        Assert.AreEqual(expectedValue, actualValue);
    }

    [TestMethod]
    public void GenerateTestSignCommandArguments_AlternativeRoot()
    {
        Variables.SignToolPath = SignToolPath;

        string alternativeRoot = "Windows OEM Root 2017 (TEST ONLY)";
        string expectedValue = $"sign /v /debug /a /r \"{alternativeRoot}\" /sha1 {TestConstantsRazzle.TestCertificateThumbprint} /fd certHash /s {CertStoreNames.Test} /d \"{UserDomainName}\" \"\\\\?\\c:\\filetosign.exe\"";
        CertificateInfo testCertificate = SignToolTests.GetTestCertificateInfo();
        testCertificate.RootSubjectName = alternativeRoot;
        SignInfo signInfo = new("c:\\filetosign.exe");

        SignToolWrapper? tool = BaseAutoMock?.Create<SignToolWrapper>(new NamedParameter[] { new("handle", TestHandle(HashType.Block, alternativeRoot: alternativeRoot)) });
        tool?.Prepare(testCertificate, TestConstantsRazzle.TestCertificateThumbprint, CertStoreNames.Test);

        string? actualValue = tool?.GenerateTestSignCommandArguments(signInfo, false);
        Assert.AreEqual(expectedValue, actualValue);
    }

    [TestMethod]
    public void GenerateTestSignCommandArguments_EccChain()
    {
        Variables.SignToolPath = SignToolPath;

        // no actual changes are actually required for the /fd command, as that is just the hash algorithm
        // ECC doesn't need anything further than the correct root
        string alternativeRoot = "Microsoft ECC Testing PCA 2018";
        string expectedValue = $"sign /v /debug /a /r \"{alternativeRoot}\" /sha1 {TestConstantsRazzle.TestCertificateThumbprint} /fd certHash /s {CertStoreNames.Test} /d \"{UserDomainName}\" \"\\\\?\\c:\\filetosign.exe\"";
        CertificateInfo testCertificate = SignToolTests.GetTestCertificateInfo(algorithmType: AlgorithmType.Ecc);
        testCertificate.RootSubjectName = alternativeRoot;
        SignInfo signInfo = new("c:\\filetosign.exe");

        SignToolWrapper? tool = BaseAutoMock?.Create<SignToolWrapper>(new NamedParameter[] { new("handle", TestHandle(HashType.Block, alternativeRoot: alternativeRoot)) });
        tool?.Prepare(testCertificate, TestConstantsRazzle.TestCertificateThumbprint, CertStoreNames.Test);

        string? actualValue = tool?.GenerateTestSignCommandArguments(signInfo, false);
        Assert.AreEqual(expectedValue, actualValue);
    }

    [TestMethod]
    public void GenerateTestSignCommandArguments_Sha384()
    {
        Variables.SignToolPath = SignToolPath;

        string expectedValue = $"sign /v /debug /a /r \"Microsoft Testing Root Certificate Authority 2010\" /sha1 {TestConstantsRazzle.TestCertificateThumbprint} /fd certHash /s {CertStoreNames.Test} /d \"{UserDomainName}\" \"\\\\?\\c:\\filetosign.exe\"";
        CertificateInfo testCertificate = SignToolTests.GetTestCertificateInfo(hashAlgorithm: HashAlgorithm.Sha384);
        SignInfo signInfo = new("c:\\filetosign.exe");

        SignToolWrapper? tool = BaseAutoMock?.Create<SignToolWrapper>(new NamedParameter[] { new("handle", TestHandle(HashType.Block)) });
        tool?.Prepare(testCertificate, TestConstantsRazzle.TestCertificateThumbprint, CertStoreNames.Test);

        string? actualValue = tool?.GenerateTestSignCommandArguments(signInfo, false);
        Assert.AreEqual(expectedValue, actualValue);
    }

    [TestMethod]
    public void GenerateTestSignCommandArguments_FullArgs()
    {
        Variables.SignToolPath = SignToolPath;

        string expectedValue = $"sign /v /debug /nph /as /a /r \"Microsoft Testing Root Certificate Authority 2010\" /sha1 {TestConstantsRazzle.TestCertificateThumbprint} /fd certHash /s {CertStoreNames.Test} /d \"{UserDomainName}\" /sa 1.3.6.1.4.1.311.10.3.28 testBinaryFileIdHash \"\\\\?\\c:\\filetosign.exe\"";
        CertificateInfo testCertificate = SignToolTests.GetTestCertificateInfo();
        SignInfo signInfo = new("c:\\filetosign.exe", TestBinaryFileIdHash);

        SignToolWrapper? tool = BaseAutoMock?.Create<SignToolWrapper>(new NamedParameter[] { new("handle", TestHandle(HashType.File)) });
        tool?.Prepare(testCertificate, TestConstantsRazzle.TestCertificateThumbprint, CertStoreNames.Test);

        string? actualValue = tool?.GenerateTestSignCommandArguments(signInfo, true);
        Assert.AreEqual(expectedValue, actualValue);
    }

    [TestMethod]
    public void GenerateTestSignCommandArguments_NullSignedAttribute()
    {
        Variables.SignToolPath = SignToolPath;

        string expectedValue = $"sign /v /debug /ph /a /r \"Microsoft Testing Root Certificate Authority 2010\" /sha1 {TestConstantsRazzle.TestCertificateThumbprint} /fd certHash /s {CertStoreNames.Test} /d \"{UserDomainName}\"";
        CertificateInfo testCertificate = SignToolTests.GetTestCertificateInfo();
        List<string>? attributes = null;

        SignToolWrapper? tool = BaseAutoMock?.Create<SignToolWrapper>(new NamedParameter[] { new("handle", TestHandle(HashType.Page, attributes)) });
        tool?.Prepare(testCertificate, TestConstantsRazzle.TestCertificateThumbprint, CertStoreNames.Test);

        string? actualValue = tool?.GenerateTestSignCommandArguments(new SignInfo(string.Empty), false);
        Assert.AreEqual(expectedValue, actualValue);
    }

    [TestMethod]
    public void GenerateTestSignCommandArguments_EmptySignedAttribute()
    {
        Variables.SignToolPath = SignToolPath;

        string expectedValue = $"sign /v /debug /ph /a /r \"Microsoft Testing Root Certificate Authority 2010\" /sha1 {TestConstantsRazzle.TestCertificateThumbprint} /fd certHash /s {CertStoreNames.Test} /d \"{UserDomainName}\"";
        CertificateInfo testCertificate = SignToolTests.GetTestCertificateInfo();
        List<string> attributes = [];

        SignToolWrapper? tool = BaseAutoMock?.Create<SignToolWrapper>(new NamedParameter[] { new("handle", TestHandle(HashType.Page, attributes)) });
        tool?.Prepare(testCertificate, TestConstantsRazzle.TestCertificateThumbprint, CertStoreNames.Test);

        string? actualValue = tool?.GenerateTestSignCommandArguments(new SignInfo(string.Empty), false);
        Assert.AreEqual(expectedValue, actualValue);
    }

    [TestMethod]
    public void GenerateTestSignCommandArguments_OneSignedAttribute()
    {
        Variables.SignToolPath = SignToolPath;

        string expectedValue = $"sign /v /debug /ph /sa fluffy 1 /a /r \"Microsoft Testing Root Certificate Authority 2010\" /sha1 {TestConstantsRazzle.TestCertificateThumbprint} /fd certHash /s {CertStoreNames.Test} /d \"{UserDomainName}\"";
        CertificateInfo testCertificate = SignToolTests.GetTestCertificateInfo();
        List<string> attributes = ["fluffy 1"];

        SignToolWrapper? tool = BaseAutoMock?.Create<SignToolWrapper>(new NamedParameter[] { new("handle", TestHandle(HashType.Page, attributes)) });
        tool?.Prepare(testCertificate, TestConstantsRazzle.TestCertificateThumbprint, CertStoreNames.Test);

        string? actualValue = tool?.GenerateTestSignCommandArguments(new SignInfo(string.Empty), false);
        Assert.AreEqual(expectedValue, actualValue);
    }

    [TestMethod]
    public void GenerateTestSignCommandArguments_TwoSignedAttributes()
    {
        Variables.SignToolPath = SignToolPath;

        string expectedValue = $"sign /v /debug /ph /sa fluffy 1 /sa bunny 1 /a /r \"Microsoft Testing Root Certificate Authority 2010\" /sha1 {TestConstantsRazzle.TestCertificateThumbprint} /fd certHash /s {CertStoreNames.Test} /d \"{UserDomainName}\"";
        CertificateInfo testCertificate = SignToolTests.GetTestCertificateInfo();
        List<string> attributes = ["fluffy 1", "bunny 1"];

        SignToolWrapper? tool = BaseAutoMock?.Create<SignToolWrapper>(new NamedParameter[] { new("handle", TestHandle(HashType.Page, attributes)) });
        tool?.Prepare(testCertificate, TestConstantsRazzle.TestCertificateThumbprint, CertStoreNames.Test);

        string? actualValue = tool?.GenerateTestSignCommandArguments(new SignInfo(string.Empty), false);
        Assert.AreEqual(expectedValue, actualValue);
    }

    [TestMethod]
    public void VsixToolWrapperStripsPasswordFromArgumentStringLog()
    {
        string argString = @"sign /f cert /p SuperSecretPassword c:\my\file.ext";
        IVsixToolWrapper? vsixToolWrapper = BaseAutoMock?.Create<VsixToolWrapper>();
        Assert.IsNotNull(vsixToolWrapper?.TraceFunction);
        vsixToolWrapper.TraceFunction(argString);
        Assert.IsNotNull(LogInfoMessages);
        Assert.IsTrue(LogInfoMessages.Count > 0);
        Assert.IsFalse(LogInfoMessages[0].Contains("SuperSecretPassword"), "Log contains password string.");
    }

    [TestMethod]
    public void IsCertStoreErrorCose()
    {
        // Arrange
        Variables.CoseSignExePath = Path.Combine(AppContext.BaseDirectory, "external\\cosesigntool\\cosesigntool.exe");
        ToolWrapperFactory factory = new();
        ScenarioHandle handle = TestHandle("CoseSignTool");
        CoseToolWrapper tool = (CoseToolWrapper)factory.GetSigningTool(handle, new SigningTelemetry());
        SignInfo signInfo = new("TestData\\testsbom.spdx.json");
        Library.ProcessHelper processHelper = new();

        // Act
        tool.Prepare(null, "notarealthumbprint", CertStoreNames.Test);
        string arguments = tool.GenerateTestSignCommandArguments(signInfo, false);
        ProcessHelperResult result = processHelper.Execute(tool.ToolPath, arguments);

        // Assert
        Assert.IsTrue(tool.IsCertStoreError(result));
    }

    [TestMethod]
    public void IsCertStoreErrorSignTool()
    {
        // Arrange
        Variables.SignToolPath = Path.Combine(AppContext.BaseDirectory, "external\\DesktopSigningTools\\signtool.exe");
        ToolWrapperFactory factory = new();
        ScenarioHandle handle = TestHandle("SignTool");
        SignToolWrapper tool = (SignToolWrapper)factory.GetSigningTool(handle, new SigningTelemetry());
        SignInfo signInfo = new("TestData\\testnuget.nupkg");
        CertificateInfo testCertInfo = SignToolTests.GetTestCertificateInfo();
        Library.ProcessHelper processHelper = new();
        string fakeThumbprint = "FC688C531D6A77ED777777777777777777333B10";

        // Act
        tool.Prepare(testCertInfo, fakeThumbprint, CertStoreNames.My);
        string arguments = tool.GenerateTestSignCommandArguments(signInfo, false);
        ProcessHelperResult result = processHelper.Execute(tool.ToolPath, arguments);

        // Assert
        Assert.IsTrue(tool.IsCertStoreError(result));
    }

    private static AutoMock DefaultAutoMock()
    {
        AutoMock mock = AutoMock.GetLoose();
        mock.Mock<IProcessHelper>().
            Setup(x => x.Execute(It.IsAny<TimeSpan>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Action<string>>(), It.IsAny<bool>(), It.IsAny<bool>(), It.IsAny<bool>())).
            Returns((TimeSpan timeout, string command, string arguments, Action<string> traceMethod, bool saveStandardOutput, bool logTimeoutAsError, bool runAsAdmin) => new ProcessHelperResult { ExecutablePath = command, Arguments = arguments, ReturnCode = 0 });

        return mock;
    }

    private static ScenarioHandle TestHandle(HashType hash, List<string>? signedAttributes = null, string? tool = null, string? alternativeRoot = null)
    {
        ScenarioHandle handle = TestHandle(tool);
        handle.Scenario!.Hash = hash;
        handle.Scenario.SignedAttributes = signedAttributes ?? [];
        foreach (CertificateInfo certInfo in handle.CertificateInfos)
        {
            certInfo.RootSubjectName = alternativeRoot ?? certInfo.RootSubjectName;
        }
        return handle;
    }

    private static ScenarioHandle TestHandle(string? tool = null)
    {
        ScenarioDescription scenarioDescription = new("TestScenario");

        Scenario testScenario = new()
        {
            Name = "TestScenario",
            EkuType = "cs",
            Algorithm = AlgorithmType.Sha2,
            Hash = HashType.File,
            SigningTool = tool ?? "SignTool",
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
}