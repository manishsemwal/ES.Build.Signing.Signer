// <copyright file="StrongNameTestSignerTests.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Signer.Tests;

/// <summary>
/// Tests for StrongNameTestSigner implementation.
/// </summary>
[TestClass]
[DeploymentItem("TestData\\LongPathExample.txt")]
public sealed class StrongNameTestSignerTests : TestBase
{
    private const int FilesCount = 10; // Random number to ensure threading works.
    private static string TestKey;
    private static readonly List<SignInfo> TestSignInfos = [];
    private static readonly List<SignInfo> LongPathTestSignInfos = [];
    private AutoMock BaseAutoMock;
    private static string NtTreeTempFolder;
    private static string SdxRootTempFolder;

    /// <summary>
    /// Per test class initialization.
    /// </summary>
    /// <param name="context">Used to store information that is provided to unit tests.</param>
    [ClassInitialize]
    public static void ClassInitialize(TestContext context)
    {
        // Make a temp folders
        NtTreeTempFolder = Path.GetFullPath(Path.Combine(context.TestRunDirectory, TestConstantsRazzle.NtTreeEnv));
        Directory.CreateDirectory(NtTreeTempFolder);

        SdxRootTempFolder = Path.GetFullPath(Path.Combine(context.TestRunDirectory, TestConstantsRazzle.SdxRootEnv));
        Directory.CreateDirectory(SdxRootTempFolder);

        TestKey = Path.Combine(context.TestRunDirectory, "SnTestsKey.snk");

        // Create temp files for signing.
        for (var i = 0; i <= FilesCount; i++)
        {
            string tempFile = Path.Combine(SdxRootTempFolder, Path.GetRandomFileName());
            File.WriteAllText(tempFile, "SnTests file.");
            TestSignInfos.Add(new SignInfo(tempFile));
        }

        // Create temp files on longpaths for signing
        var longDirectoryPath = File.ReadAllLines(@"LongPathExample.txt")[0];
        longDirectoryPath = Path.Combine(NtTreeTempFolder, longDirectoryPath);
        Directory.CreateDirectory(longDirectoryPath);
        for (var i = 0; i <= FilesCount; i++)
        {
            var tempFile = Path.Combine(longDirectoryPath, Path.GetRandomFileName());
            File.WriteAllText(tempFile, "SignToolTests file.");
            LongPathTestSignInfos.Add(new SignInfo(tempFile));
        }
        File.WriteAllText(TestKey, "SnTests Key File.");
    }

    /// <summary>
    /// Per test class cleanup.
    /// </summary>
    [ClassCleanup]
    public static void ClassCleanup()
    {
        File.Delete(TestKey);

        if (Directory.Exists(NtTreeTempFolder))
        {
            Directory.Delete(NtTreeTempFolder, true);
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
        Variables.SDXROOT = SdxRootTempFolder;
        BaseAutoMock = AutoMock.GetLoose();
    }

    [TestMethod]
    [ExpectedException(typeof(ArgumentException))]
    public void SignThrowsWhenKeyNull()
    {
        var testProcess = BaseAutoMock.Create<StrongNameTestSigner>();
        testProcess.StrongNameSign(null, TestSignInfos, SigningType.TestSignOnly);
    }

    [TestMethod]
    [ExpectedException(typeof(ArgumentNullException))]
    public void SignThrowsWhenKeyNotExists()
    {
        var testProcess = BaseAutoMock.Create<StrongNameTestSigner>();
        testProcess.StrongNameSign("foo", TestSignInfos, SigningType.TestSignOnly);
    }

    [TestMethod]
    public void SignFailsWhenFilesIsEmpty()
    {
        BaseAutoMock.Mock<IKeyPathProvider>()
            .Setup(x => x.GetKeyPath(It.IsAny<string>()))
            .Returns(TestKey);
        var testProcess = BaseAutoMock.Create<StrongNameTestSigner>();
        Assert.IsFalse(testProcess.StrongNameSign(TestKey, [], SigningType.TestSignOnly));
    }

    [TestMethod]
    public void SignFailsWhenFileNotFound()
    {
        BaseAutoMock.Mock<IKeyPathProvider>()
            .Setup(x => x.GetKeyPath(It.IsAny<string>()))
            .Returns(TestKey);
        var testProcess = BaseAutoMock.Create<StrongNameTestSigner>();
        Assert.IsFalse(testProcess.StrongNameSign(TestKey, [new SignInfo("foo")], SigningType.TestSignOnly));
    }

    [TestMethod]
    public void SignReturnsTrueWhenFileVerified()
    {
        BaseAutoMock.Mock<IKeyPathProvider>()
            .Setup(x => x.GetKeyPath(It.IsAny<string>()))
            .Returns(TestKey);
        BaseAutoMock.Mock<IProcessHelper>()
            .Setup(x => x.Execute(It.IsAny<TimeSpan>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Action<string>>()))
            .Returns(new ProcessHelperResult { ReturnCode = 0, Succeeded = true });
        BaseAutoMock.Mock<ISnPathProvider>()
            .Setup(x => x.SnToolPath())
            .Returns("sn.exe");
        var testProcess = BaseAutoMock.Create<StrongNameTestSigner>();
        Assert.IsTrue(testProcess.StrongNameSign(TestKey, TestSignInfos, SigningType.TestSignOnly), "Sign did not return true on verification succeeding.");
    }

    [TestMethod]
    public void SignReturnsTrueWhenFileWithLongPathVerified()
    {
        BaseAutoMock.Mock<IKeyPathProvider>()
            .Setup(x => x.GetKeyPath(It.IsAny<string>()))
            .Returns(TestKey);
        BaseAutoMock.Mock<IStrongNameTestVerifier>()
            .Setup(x => x.VerifyFileSigned(It.IsAny<string>()))
            .Returns(true);
        var testProcess = BaseAutoMock.Create<StrongNameTestSigner>();
        Assert.IsTrue(testProcess.StrongNameSign(TestKey, LongPathTestSignInfos, SigningType.TestSignOnly), "Sign did not return true on verification succeeding with file on long path.");
    }

    [TestMethod]
    public void SignReturnsTrueWhenFileNotVerifiedAndSigningSucceeds()
    {
        BaseAutoMock.Mock<IKeyPathProvider>()
            .Setup(x => x.GetKeyPath(It.IsAny<string>()))
            .Returns(TestKey);
        BaseAutoMock.Mock<IProcessHelper>()
            .Setup(x => x.Execute(It.IsAny<TimeSpan>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Action<string>>()))
            .Returns(new ProcessHelperResult { ReturnCode = 0, Succeeded = true });
        BaseAutoMock.Mock<ISnPathProvider>()
            .Setup(x => x.SnToolPath())
            .Returns("sn.exe");
        var testProcess = BaseAutoMock.Create<StrongNameTestSigner>();
        Assert.IsTrue(testProcess.StrongNameSign(TestKey, TestSignInfos, SigningType.TestSignOnly), "Sign did not return true on SN succeeding.");
    }

    [TestMethod]
    public void SignReturnsFalseWhenFileNotVerifiedAndSigningFails()
    {
        BaseAutoMock.Mock<IKeyPathProvider>()
            .Setup(x => x.GetKeyPath(It.IsAny<string>()))
            .Returns(TestKey);
        BaseAutoMock.Mock<IProcessHelper>()
            .Setup(x => x.Execute(It.IsAny<TimeSpan>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Action<string>>()))
            .Returns(new ProcessHelperResult { ReturnCode = -1 });
        BaseAutoMock.Mock<ISnPathProvider>()
            .Setup(x => x.SnToolPath())
            .Returns("sn.exe");
        var testProcess = BaseAutoMock.Create<StrongNameTestSigner>();
        Assert.IsFalse(testProcess.StrongNameSign(TestKey, TestSignInfos, SigningType.TestSignOnly), "Sign did not return false on SN failing.");
    }
}