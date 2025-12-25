// <copyright file="AllowListFileTests.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Signer.Tests;

[TestClass]
public sealed class AllowListFileTests : TestBase
{
    [TestMethod]
    public void ConstructorThrowsWhenFileNull()
    {
        AllowListFile allowList = new();
        Assert.IsNull(allowList.File);
    }

    [TestMethod]
    public void ObjectsAreNotEqualWhenDescriptionIsDifferent()
    {
        const string FileName = "foo.exe";
        AllowListFile file1 = new()
        {
            File = FileName,
            Description = "foo"
        };

        AllowListFile file2 = new()
        {
            File = FileName,
            Description = "bar"
        };

        Assert.AreNotEqual(file1, file2, "Instances are equal even when files are different");
    }

    [TestMethod]
    public void ObjectsAreNotEqualWhenFilesAreNotEqualButDescriptionAreSame()
    {
        AllowListFile file1 = new()
        {
            File = "foo.exe",
            Description = "foo"
        };

        AllowListFile file2 = new()
        {
            File = "bar.exe",
            Description = "foo"
        };

        Assert.AreNotEqual(file1, file2, "Instances are equal, even though files are different.");
    }

    [TestMethod]
    [DataRow("TestData\\TestCertificateInfoAllowList.xml")]
    [DataRow("TestData\\TestCertificateInfoWithAllowListOnly.xml")]
    public void CertificateInfoWithFileAllowListDeserializesCorrectly(string filePath)
    {
        CertificateInfo certificateInfo = TestUtilities.DeserializeCertificateInfoXml(filePath);
        Assert.IsNotNull(certificateInfo);

        AllowListFile expectedResult = new()
        {
            Description = "This is a test allow list file.",
            File = "foo.exe"
        };
        AllowListFile actualResult = certificateInfo.FileAllowList.FirstOrDefault();
        Assert.IsNotNull(actualResult);

        Assert.AreEqual(expectedResult, actualResult, "Certificate info did not deserialize allow list file correctly.");
    }

    [TestMethod]
    public void CertificateInfoWithOwnerDeserializesCorrectly()
    {
        CertificateInfo certificateInfo = TestUtilities.DeserializeCertificateInfoXml("TestData\\TestCertificateInfoAllowListWithOwner.xml");
        Assert.IsNotNull(certificateInfo);

        AllowListFile expectedResult = new()
        {
            Description = "This is a test allow list file.",
            File = "foo.exe"
        };
        AllowListFile actualResult = certificateInfo.FileAllowList.FirstOrDefault();
        Assert.IsNotNull(actualResult);

        Assert.AreEqual(expectedResult, actualResult, "Certificate info did not deserialize allow list file correctly.");
    }

    /// <summary>
    /// Merges the file allow list into the CertificateInfo object.
    /// This functionality has to be split because we are moving the data out of the OS repo
    /// to follow signer, however, the FileAllowList is feature team owned data and not owned by
    /// the signing team and must remaining in the OS repo. Merge the data so we have parity with the legacy
    /// version of the CertificateInfo data object
    /// </summary>
    [TestMethod]
    [DataRow("Scenarios.CertificateInfo.3rdParty.xml", "TestData\\FileAllowList\\3rdParty.xml")]
    [DataRow("Scenarios.CertificateInfo.CsSha2.xml", "TestData\\FileAllowList\\CsSha2.xml")]
    [DeploymentItem(@"TestData\FileAllowList\3rdParty.xml")]
    [DeploymentItem(@"TestData\FileAllowList\CsSha2.xml")]
    public void MergeFileAllowList(string resourcePath, string filePath)
    {
        const int expectedFileAllowListCount = 17;

        CertificateInfo thirdPartyCertificateInfoFromResource = CertificateInfo.Deserialize(resourcePath);
        Assert.IsNotNull(thirdPartyCertificateInfoFromResource);

        // Load the 3rd party Certificate info from TestData that has a FileAllowList to mimic loading this from the OS repo
        string allowListPath = Path.Combine(TestContext!.DeploymentDirectory, filePath);
        VerifyFileExists(allowListPath);
        CertificateInfo certificateInfoWithAllowList = CertificateInfo.Deserialize(allowListPath);
        Assert.IsNotNull(certificateInfoWithAllowList);
        Assert.AreEqual(expectedFileAllowListCount, certificateInfoWithAllowList.FileAllowList.Count);

        // Now attempt to merge the [certificateInfoWithAllowList].FileAllowList into the [thirdPartyCertificateInfoFromResource].FileAllowList
        AllowListVerifier allowListVerifier = new(@"z:\foo\bar");
        const string secondAllowList = @"d:\tools\config\SomeAmazingFileAllowListOf100PercentMoreAwesome.xml";
        string fileAllowList = Path.Combine(TestContext!.DeploymentDirectory, filePath);
        Variables.FileAllowListPaths = [fileAllowList, secondAllowList];
        Assert.AreEqual(0, thirdPartyCertificateInfoFromResource.FileAllowList.Count);
        CertificateInfo mergedCertificateInfo = allowListVerifier.MergeFileAllowList(thirdPartyCertificateInfoFromResource);
        Assert.AreEqual(expectedFileAllowListCount, mergedCertificateInfo.FileAllowList.Count);
    }
}