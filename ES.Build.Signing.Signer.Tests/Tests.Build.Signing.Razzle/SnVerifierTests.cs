// <copyright file="SnVerifierTests.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Signer.Tests;

using System.IO;

[TestClass]
public sealed class SnVerifierTests : TestBase
{
    private AutoMock BaseAutoMock { get; set; }

    private static string NtTreeTempFolder;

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
    }

    [TestInitialize]
    public override void TestInitialize()
    {
        base.TestInitialize();
        BaseAutoMock = AutoMock.GetLoose();
    }

    [TestMethod]
    [ExpectedException(typeof(ArgumentException))]
    public void VerifyThrowsWhenFileNull()
    {
        var testVerifier = BaseAutoMock.Create<SnVerifier>();
        testVerifier.VerifyFileSigned(null);
    }

    [TestMethod]
    [ExpectedException(typeof(FileNotFoundException))]
    public void VerifyThrowsWhenFileNotExists()
    {
        var testVerifier = BaseAutoMock.Create<SnVerifier>();
        testVerifier.VerifyFileSigned("foo");
    }

    [TestMethod]
    public void VerifyReturnsTrueWhenSuccessful()
    {
        BaseAutoMock.Mock<IProcessHelper>()
            .Setup(x => x.Execute(It.IsAny<TimeSpan>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Action<string>>()))
            .Returns(new ProcessHelperResult { ReturnCode = 0, Succeeded = true });
        BaseAutoMock.Mock<ISnPathProvider>()
            .Setup(x => x.SnToolPath())
            .Returns("sn.exe");
        var testVerifier = BaseAutoMock.Create<SnVerifier>();
        string tmpFile = Path.Combine(NtTreeTempFolder, Path.GetRandomFileName());
        File.WriteAllText(tmpFile, "edwin was here");
        Assert.IsTrue(testVerifier.VerifyFileSigned(tmpFile), "Verify did not return true.");
    }

    [TestMethod]
    public void VerifyReturnsFalseWhenFailed()
    {
        BaseAutoMock.Mock<IProcessHelper>()
            .Setup(x => x.Execute(It.IsAny<TimeSpan>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Action<string>>()))
            .Returns(new ProcessHelperResult { ReturnCode = -1 });
        BaseAutoMock.Mock<ISnPathProvider>()
            .Setup(x => x.SnToolPath())
            .Returns("sn.exe");
        var testVerifier = BaseAutoMock.Create<SnVerifier>();
        string tmpFile = Path.Combine(NtTreeTempFolder, Path.GetRandomFileName());
        File.WriteAllText(tmpFile, "edwin was here");
        Assert.IsFalse(testVerifier.VerifyFileSigned(tmpFile), "Verify did not return false.");
    }
}