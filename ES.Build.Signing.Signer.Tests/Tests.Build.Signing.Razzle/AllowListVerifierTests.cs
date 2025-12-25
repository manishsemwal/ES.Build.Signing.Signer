// <copyright file="AllowListVerifierTests.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Signer.Tests;

[TestClass]
public sealed class AllowListVerifierTests : TestBase
{
    private const string FakeRootPath = "S:\\testfoo";
    private const string TestFileAllowListDir = @"TestData\FileAllowList";

    private AutoMock BaseAutoMock { get; set; }

    [TestInitialize]
    public override void TestInitialize()
    {
        base.TestInitialize();
        Variables.SigningFileAllowListDir = TestFileAllowListDir;
        BaseAutoMock = AutoMock.GetLoose();
    }

    [TestMethod]
    public void ConstructorDefaultsBinaryRootToEmptyOnNull()
    {
        AllowListVerifier testVerifier = BaseAutoMock.Create<AllowListVerifier>(new TypedParameter(typeof(string), null));
        Assert.IsTrue(testVerifier.BinaryRoot.Equals(string.Empty), "Constructor did not initialize binary root to empty.");
    }

    [TestMethod]
    public void VerifyAllowListReturnsTrueWhenAllowListNull()
    {
        // The serialized XML has no FileAllowList, so FileAllowList will be null.
        CertificateInfo certificateInfo = TestUtilities.DeserializeCertificateInfoXml("TestData\\TestCertificateInfo2.xml");
        AllowListVerifier testVerifier = BaseAutoMock.Create<AllowListVerifier>(new TypedParameter(typeof(string), FakeRootPath));
        Assert.IsTrue(testVerifier.VerifyAllowList(certificateInfo, ["foo.exe"], false), "VerifyAllowList did not return true when allow list is null.");
    }

    [TestMethod]
    public void VerifyAllowListWithWildCard()
    {
        CertificateInfo certificateInfo = TestUtilities.DeserializeCertificateInfoXml("TestData\\TestCertificateInfoWithAllowListWildcard.xml");
        AllowListVerifier testVerifier = BaseAutoMock.Create<AllowListVerifier>(new TypedParameter(typeof(string), FakeRootPath));
        Assert.IsTrue(testVerifier.VerifyAllowList(certificateInfo, ["foo.exe", "bar.exe"], false), "VerifyAllowList did not return true when *.exe is used.");
        Assert.IsFalse(testVerifier.VerifyAllowList(certificateInfo, ["foo.exe", "bar.txt"], false), "VerifyAllowList did not return false when *.exe is used and bar.txt is added to the allow list.");
    }

    [TestMethod]
    public void VerifyAllowListWithDirWildCard()
    {
        CertificateInfo certificateInfo = TestUtilities.DeserializeCertificateInfoXml("TestData\\TestCertificateInfoWithAllowListWildcard.xml");
        AllowListVerifier testVerifier = BaseAutoMock.Create<AllowListVerifier>(new TypedParameter(typeof(string), FakeRootPath));
        Assert.IsTrue(testVerifier.VerifyAllowList(certificateInfo, ["fake/x86/foo.exe", "fake/amd64/foo.exe"], false), "VerifyAllowList did not return true when fake/*/foo.exe is used.");
        Assert.IsFalse(testVerifier.VerifyAllowList(certificateInfo, ["fake/x86/foo.exe", "fake/amd64/dir/foo.exe"], false), "VerifyAllowList did not return false when fake/*/foo.exe is used and fake/amd64/dir/foo.exe is added to the allow list.");
    }

    [TestMethod]
    public void VerifyAllowListArbitaryDepthWildCard()
    {
        CertificateInfo certificateInfo = TestUtilities.DeserializeCertificateInfoXml("TestData\\TestCertificateInfoWithAllowListArbitaryDepthWildcard.xml");
        AllowListVerifier testVerifier = BaseAutoMock.Create<AllowListVerifier>(new TypedParameter(typeof(string), FakeRootPath));
        Assert.IsTrue(testVerifier.VerifyAllowList(certificateInfo, ["fake/x86/foo.exe", "fake/amd64/dir/foo.exe"], false), "VerifyAllowList did not return true when fake fake/**/foo.exe is used.");
        Assert.IsFalse(testVerifier.VerifyAllowList(certificateInfo, ["fake/x86/foo.exe", "fake/amd64/dir/bar.exe"], false), "VerifyAllowList did not return false when fake/**/foo.exe is used and fake/amd64/dir/bar.exe is added to the allow list.");
    }

    [TestMethod]
    public void VerifyAllowListFileReturnsTrueWhenAllowListEmpty()
    {
        CertificateInfo certificateInfo = new();
        AllowListVerifier testVerifier = BaseAutoMock.Create<AllowListVerifier>(new TypedParameter(typeof(string), FakeRootPath));
        Assert.IsTrue(testVerifier.VerifyAllowList(certificateInfo, ["foo.exe"], false), "VerifyAllowList did not return true when no files in allow list.");
    }

    [TestMethod]
    public void VerifyAllowListFileReturnsTrueWhenFileInAllowList()
    {
        const string File = "foo.exe";
        CertificateInfo certificateInfo = new();
        certificateInfo.FileAllowList.Add(new() { File = File });
        AllowListVerifier testVerifier = BaseAutoMock.Create<AllowListVerifier>(new TypedParameter(typeof(string), FakeRootPath));
        Assert.IsTrue(testVerifier.VerifyAllowList(certificateInfo, [File], false), "VerifyAllowList did not return true when file was in allow list.");
    }

    [TestMethod]
    public void VerifyAllowListFileReturnsFalseWhenFilesNotInAllowList()
    {
        Variables.FileAllowListPaths = [@"TestData\FileAllowList\3rdParty.xml"];
        CertificateInfo? certificateInfo = TestUtilities.DeserializeCertificateInfoXml("Scenarios.CertificateInfo.3rdParty.xml");
        AllowListVerifier testVerifier = BaseAutoMock.Create<AllowListVerifier>(new TypedParameter(typeof(string), FakeRootPath));
        Assert.IsFalse(testVerifier.VerifyAllowList(certificateInfo, ["foo.dll", "bar.exe", $"{FakeRootPath}\\adobe\\flash\\Flash.ocx"], false), "VerifyAllowList did not return false when files were not in allow list.");
    }

    [TestMethod]
    public void VerifyAllowListFileReturnsTrueWhenFileInAllowListWithMultipleEntries()
    {
        const string File = "foo.exe";
        CertificateInfo certificateInfo = new();
        certificateInfo.FileAllowList.Add(new() { File = File });
        certificateInfo.FileAllowList.Add(new() { File = "bar.exe" });
        AllowListVerifier testVerifier = BaseAutoMock.Create<AllowListVerifier>(new TypedParameter(typeof(string), FakeRootPath));
        Assert.IsTrue(testVerifier.VerifyAllowList(certificateInfo, [File], false), "VerifyAllowList did not return true when file was in allow list.");
    }

    [TestMethod]
    public void VerifyAllowListTrimsBinaryRootForFile()
    {
        const string File = "foo.exe";
        CertificateInfo certificateInfo = new();
        certificateInfo.FileAllowList.Add(new() { File = File });
        AllowListVerifier testVerifier = BaseAutoMock.Create<AllowListVerifier>(new TypedParameter(typeof(string), FakeRootPath));
        Assert.IsTrue(testVerifier.VerifyAllowList(certificateInfo, new[] { Path.Combine(FakeRootPath, File) }, false), "VerifyAllowList did not return true when file was in allow list with binary root path.");
    }

    [TestMethod]
    public void VerifyAllowListTrimsInstrumentationPrefixForFile()
    {
        const string File = "foo.exe";
        CertificateInfo certificateInfo = new();
        certificateInfo.FileAllowList.Add(new() { File = File });
        Variables.InstrumentationPrefixes = new[] { "nopogo" };
        AllowListVerifier testVerifier = BaseAutoMock.Create<AllowListVerifier>(new TypedParameter(typeof(string), FakeRootPath));
        Assert.IsTrue(testVerifier.VerifyAllowList(certificateInfo, new[] { Path.Combine("nopogo", File) }, false), "VerifyAllowList did not return true when file was in allow list with an instrumentation prefix.");
    }

    [TestMethod]
    public void VerifyAllowListTrimsBinaryRootAndInstrumentationPrefixForFile()
    {
        const string File = "foo.exe";
        CertificateInfo certificateInfo = new();
        certificateInfo.FileAllowList.Add(new() { File = File });
        Variables.InstrumentationPrefixes = new[] { "nopogo" };
        AllowListVerifier testVerifier = BaseAutoMock.Create<AllowListVerifier>(new TypedParameter(typeof(string), FakeRootPath));
        Assert.IsTrue(testVerifier.VerifyAllowList(certificateInfo, new[] { Path.Combine(FakeRootPath, "nopogo", File) }, false), "VerifyAllowList did not return true when file was in allow list with binary root path and instrumentation prefix.");
    }

    [TestMethod]
    public void VerifyAllowListFileReturnsTrue_ForTempFileAndRandomGuid_WithBinaryRoot_WhenFileInAllowList()
    {
        const string File = "foo.exe";
        string? tmp = @"c:\users\windowsuser\appdata\local\temp";
        Variables.Temp = tmp;
        string fullPath = Path.Combine(tmp, Guid.NewGuid().ToString(), File);
        CertificateInfo certificateInfo = new();
        certificateInfo.FileAllowList.Add(new() { File = File });
        AllowListVerifier testVerifier = BaseAutoMock.Create<AllowListVerifier>(new TypedParameter(typeof(string), tmp));
        Assert.IsTrue(testVerifier.VerifyAllowList(certificateInfo, [fullPath], false), "VerifyAllowList did not return true when a file was in allow list and it's root included a random GUID.");
    }

    [TestMethod]
    public void VerifyAllowListFileReturnsTrue_ForTempFileAndRandomGuid_WithoutBinaryRoot_WhenFileInAllowList()
    {
        const string File = "foo.exe";
        string? tmp = @"c:\users\windowsuser\appdata\local\temp";
        Variables.Temp = tmp;
        string fullPath = Path.Combine(tmp, Guid.NewGuid().ToString(), File);
        CertificateInfo certificateInfo = new();
        certificateInfo.FileAllowList.Add(new() { File = File });
        AllowListVerifier testVerifier = BaseAutoMock.Create<AllowListVerifier>(new TypedParameter(typeof(string), null));
        Assert.IsTrue(testVerifier.VerifyAllowList(certificateInfo, [fullPath], false), "VerifyAllowList did not return true when a file was in allow list and it's root included a random GUID.");
    }
}