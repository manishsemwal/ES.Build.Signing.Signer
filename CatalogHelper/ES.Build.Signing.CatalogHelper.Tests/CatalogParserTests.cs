// <copyright file="CatalogParserTests.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.CatalogHelper.Tests;

using System;
using System.Linq;
using ES.Build.Signing.CatalogHelper.DataModels;

[TestClass]
public class CatalogParserTests
{
    [TestMethod]
    public void TestCatalogParse()
    {
        ParseInfo catalogParseInfo = CatalogParser.Parse(@"TestData\CatalogTestData\valid-v1.cat");

        Assert.IsTrue(catalogParseInfo.CatalogMembers.Count == 2);

        string file1Hash = TestHelper.ComputeSha1Hex(@"TestData\CatalogTestData\TestFile1");
        string file2Hash = TestHelper.ComputeSha1Hex(@"TestData\CatalogTestData\TestFile2");

        foreach (CatalogMemberInfo member in catalogParseInfo.CatalogMembers)
        {
            if (member.ReferenceTag.Equals(file1Hash, StringComparison.OrdinalIgnoreCase))
            {
                Assert.IsTrue(member.Attributes.Any(attr => attr.ReferenceTag.Equals("file", StringComparison.OrdinalIgnoreCase) && attr.Value.Equals("TestFile1", StringComparison.OrdinalIgnoreCase)));
            }
            else if (member.ReferenceTag.Equals(file2Hash, StringComparison.OrdinalIgnoreCase))
            {
                Assert.IsTrue(member.Attributes.Any(attr => attr.ReferenceTag.Equals("file", StringComparison.OrdinalIgnoreCase) && attr.Value.Equals("TestFile2", StringComparison.OrdinalIgnoreCase)));
            }
        }
    }

    [TestMethod]
    public void TestCatalogParse_V2()
    {
        ParseInfo catalogParseInfo = CatalogParser.Parse(@"TestData\CatalogTestData\valid-v2.cat");

        Assert.IsTrue(catalogParseInfo.CatalogMembers.Count == 4);

        string file1Sha1Hash = TestHelper.ComputeSha1Hex(@"TestData\CatalogTestData\TestFile1");
        string file2Sha1Hash = TestHelper.ComputeSha1Hex(@"TestData\CatalogTestData\TestFile2");
        string file1Sha256Hash = TestHelper.ComputeSha256Hex(@"TestData\CatalogTestData\TestFile1");
        string file2Sha256Hash = TestHelper.ComputeSha256Hex(@"TestData\CatalogTestData\TestFile2");

        foreach (CatalogMemberInfo member in catalogParseInfo.CatalogMembers)
        {
            if (member.ReferenceTag.Equals(file1Sha1Hash, StringComparison.OrdinalIgnoreCase))
            {
                Assert.IsTrue(member.Attributes.Any(attr => attr.ReferenceTag.Equals("file", StringComparison.OrdinalIgnoreCase) && attr.Value.Equals("TestFile1", StringComparison.OrdinalIgnoreCase)));
            }
            else if (member.ReferenceTag.Equals(file2Sha1Hash, StringComparison.OrdinalIgnoreCase))
            {
                Assert.IsTrue(member.Attributes.Any(attr => attr.ReferenceTag.Equals("file", StringComparison.OrdinalIgnoreCase) && attr.Value.Equals("TestFile2", StringComparison.OrdinalIgnoreCase)));
            }
            else if (member.ReferenceTag.Equals(file1Sha256Hash, StringComparison.OrdinalIgnoreCase))
            {
                Assert.IsTrue(member.Attributes.Any(attr => attr.ReferenceTag.Equals("file", StringComparison.OrdinalIgnoreCase) && attr.Value.Equals("TestFile1", StringComparison.OrdinalIgnoreCase)));
            }
            else if (member.ReferenceTag.Equals(file2Sha256Hash, StringComparison.OrdinalIgnoreCase))
            {
                Assert.IsTrue(member.Attributes.Any(attr => attr.ReferenceTag.Equals("file", StringComparison.OrdinalIgnoreCase) && attr.Value.Equals("TestFile2", StringComparison.OrdinalIgnoreCase)));
            }
        }
    }

    [TestMethod]
    [DataRow("")]
    [DataRow(" ")]
    [DataRow(@"InvalidPath\TestCatFile.cat")]
    public void TestExceptionWhenCatFileIsNotFound(string catFilePath)
    {
        Assert.ThrowsException<FileNotFoundException>(() => CatalogParser.Parse(catFilePath));
        Assert.ThrowsException<FileNotFoundException>(() => CatalogParser.IsCatalogFile(catFilePath));
    }

    [TestMethod]
    public void TestExceptionWhenCatFilePathIsNull()
    {
        Assert.ThrowsException<ArgumentNullException>(() => CatalogParser.Parse(null));
        Assert.ThrowsException<ArgumentNullException>(() => CatalogParser.IsCatalogFile(null));
    }

    [TestMethod]
    [DataRow(@"TestData\CatalogTestData\valid-v1.cat", true)]
    [DataRow(@"TestData\CatalogTestData\TestFile1", false)]
    public void TestIsCatalogFile(string catalogFilePath, bool expectedResult)
    {
        Assert.AreEqual(expectedResult, CatalogParser.IsCatalogFile(catalogFilePath));
    }
}