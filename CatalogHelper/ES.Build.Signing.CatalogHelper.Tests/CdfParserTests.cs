// <copyright file="CdfParserTests.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.CatalogHelper.Tests;

using System.Security.Cryptography;
using ES.Build.Signing.CatalogHelper.DataModels;

[TestClass]
public sealed class CdfParserTests
{
    public TestContext TestContext { get; set; }

    [TestMethod]
    public void TestCdfFileParse_WithValidContent()
    {
        string cdfFileContent = """
            [CatalogHeader]
            Name=Test.cat
            PublicVersion=0x0000001
            EncodingType=0x00010001
            CATATTR1=0x10010001:OSAttr:2:6.0

            [CatalogFiles]
            <hash>File1=TestData\TestFile1
            <hash>File1ATTR1=0x10010001:Filename:TestFile1
            <hash>File2=TestData\TestFile2
            <hash>File2ATTR1=0x10010001:Filename:TestFile2
            """;
        string cdfFilePath = @$"{TestContext.TestRunDirectory}\valid.cdf";
        File.WriteAllText($"{cdfFilePath}", cdfFileContent);
        ParseInfo parseInfo = CdfParser.Parse(cdfFilePath);

        Assert.IsTrue(parseInfo.Errors.Count == 0);
        Assert.IsTrue(parseInfo.CatalogMembers.Count == 2);

        CatalogMemberInfo member1 = parseInfo.CatalogMembers[0];
        CatalogMemberInfo member2 = parseInfo.CatalogMembers[1];
        Assert.AreEqual(@"TestData\TestFile1", member1.File);
        Assert.AreEqual($"{TestHelper.ComputeSha1Hex(member1.File)}", member1.ReferenceTag);
        Assert.AreEqual(@"TestData\TestFile2", member2.File);
        Assert.AreEqual($"{TestHelper.ComputeSha1Hex(member2.File)}", member2.ReferenceTag);
    }

    [TestMethod]
    public void TestErrorWhenCdfFileIsNotFound()
    {
        string cdfFilePath = @"InvalidPath\TestCdfFile.cdf";
        Assert.ThrowsException<FileNotFoundException>(() => CdfParser.Parse(cdfFilePath));
    }

    [TestMethod]
    public void TestErrorInOpeningCdfFile_WithMissingHeaderSection()
    {
        string cdfFileContent = """
            Name=Test.cat
            PublicVersion=0x0000001
            EncodingType=0x00010001
            CATATTR1=0x10010001:OSAttr:2:6.0
            """;
        string cdfFilePath = @$"{TestContext.TestRunDirectory}\missing_header_section.cdf";
        File.WriteAllText($"{cdfFilePath}", cdfFileContent);
        ParseInfo parseInfo = CdfParser.Parse(cdfFilePath);

        Assert.IsTrue(parseInfo.Errors.Count > 0);
        string error = parseInfo.Errors[0];
        Assert.IsTrue(
            error.Contains(CdfParseErrorCode.CRYPTCAT_E_AREA_HEADER.ToString()) &&
            error.Contains(CdfParseErrorCode.CRYPTCAT_E_CDF_TAGNOTFOUND.ToString()) &&
            error.Contains("[CatalogHeader]"));
    }

    [TestMethod]
    public void TestErrorInOpeningCdfFile_WithMissingCatalogFileSection()
    {
        string cdfFileContent = """
            [CatalogHeader]
            Name=Test.cat
            PublicVersion=0x0000001
            EncodingType=0x00010001
            CATATTR1=0x10010001:OSAttr:2:6.0

            <hash>File1=TestData\TestFile1
            <hash>File1ATTR1=0x10010001:Filename:TestFile1
            """;
        string cdfFilePath = @$"{TestContext.TestRunDirectory}\missing_catalogfile_section.cdf";
        File.WriteAllText($"{cdfFilePath}", cdfFileContent);
        ParseInfo parseInfo = CdfParser.Parse(cdfFilePath);

        Assert.IsTrue(parseInfo.Errors.Count == 0);
        Assert.IsTrue(parseInfo.CatalogMembers.Count == 0);
    }

    [TestMethod]
    public void TestErrorInOpeningCdfFile_WithIncorrectFileMember()
    {
        string cdfFileContent = """
            [CatalogHeader]
            Name=Test.cat
            PublicVersion=0x0000001
            EncodingType=0x00010001
            CATATTR1=0x10010001:OSAttr:2:6.0

            [CatalogFiles]
            <hash>File1=File1
            """;
        string cdfFilePath = @$"{TestContext.TestRunDirectory}\incorrect_file_member.cdf";
        File.WriteAllText($"{cdfFilePath}", cdfFileContent);
        ParseInfo parseInfo = CdfParser.Parse(cdfFilePath);

        Assert.IsTrue(parseInfo.Errors.Count > 0);
        string error = parseInfo.Errors[0];
        Assert.IsTrue(
            error.Contains(CdfParseErrorCode.CRYPTCAT_E_AREA_MEMBER.ToString()) &&
            error.Contains(CdfParseErrorCode.CRYPTCAT_E_CDF_MEMBER_FILENOTFOUND.ToString()) &&
            error.Contains("File1"));
    }
}