// <copyright file="RazzleKeyPathProviderTests.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Signer.Tests;

//using System.IO; Use Long versions of Path, Directory, and File
using System.Runtime.Serialization;

[TestClass]
[DeploymentItem("TestData\\TestVersions.xml")]
public sealed class RazzleKeyPathProviderTests : TestBase
{
    private const string TestVersions = "TestVersions.xml";

    private string[] TestRootPath;

    private const string KeyName = "Test";

    private const string KeyFileName = "SnTestsKey.snk";

    private RazzleKeyPathProvider? TestProvider;

    [TestInitialize]
    public override void TestInitialize()
    {
        base.TestInitialize();
        TestRootPath = [Path.GetTempPath()];
        TestProvider = new RazzleKeyPathProvider(TestVersions, TestRootPath, KeyName);
    }

    [TestMethod]
    [ExpectedException(typeof(ArgumentException))]
    public void ConstructorThrowsWhenVersionsFileNull()
    {
        TestProvider = new RazzleKeyPathProvider(null, TestRootPath, KeyName);
    }

    [TestMethod]
    [ExpectedException(typeof(ArgumentNullException))]
    public void ConstructorThrowsWhenKeyFileSearchPathsNull()
    {
        TestProvider = new RazzleKeyPathProvider(TestVersions, null, KeyName);
    }

    [TestMethod]
    public void ConstructorDoesNotThrowWhenAlternateKeyNull()
    {
        TestProvider = new RazzleKeyPathProvider(TestVersions, TestRootPath, null);
    }

    [TestMethod]
    [ExpectedException(typeof(ArgumentException))]
    public void GetKeyPathThrowsWhenKeyNull()
    {
        TestProvider.GetKeyPath(null);
    }

    [TestMethod]
    [ExpectedException(typeof(System.IO.FileNotFoundException))]
    public void GetKeyPathThrowsWhenVersionsNotFound()
    {
        TestProvider = new RazzleKeyPathProvider("foo", [], KeyName);
        TestProvider.GetKeyPath(KeyName);
    }

    [TestMethod]
    [DeploymentItem("TestData\\TestFakeSchema.xml")]
    [ExpectedException(typeof(ArgumentException))]
    public void GetKeyPathThrowsWhenSchemaBad()
    {
        TestProvider = new RazzleKeyPathProvider("TestFakeSchema.xml", TestRootPath, KeyName);
        TestProvider.GetKeyPath(KeyName);
    }

    [TestMethod]
    [ExpectedException(typeof(ArgumentException))]
    public void GetKeyPathThrowsWhenKeyNotFound()
    {
        TestProvider.GetKeyPath("foo");
    }

    [TestMethod]
    public void GetKeyPathReturnsCorrectly()
    {
        var keyName = KeyName;
        Variables.Temp = Path.GetTempPath().TrimEnd('\\');
        var fileName = Variables.ExpandVariables(Path.Combine(TestRootPath[0], KeyFileName));
        try
        {
            File.WriteAllText(fileName, "random file content");
            Assert.AreEqual(fileName, TestProvider.GetKeyPath(KeyName), "Key path did not correctly return path to '{0}' for '{1}'.", KeyFileName, keyName);
        }
        finally
        {
            if (File.Exists(fileName))
            {
                File.Delete(fileName);
            }
        }
    }

    [TestMethod]
    public void GetKeyPathReturnsAltKeyCorrectly()
    {
        Variables.Temp = Path.GetTempPath().TrimEnd('\\');
        var fileName = Path.Combine(TestRootPath[0], KeyFileName);
        var keyName = "windows";
        try
        {
            File.WriteAllText(fileName, "random file content");
            Assert.AreEqual(fileName, TestProvider.GetKeyPath(keyName), "Key path did not correctly return path to '{0}' for '{1}'.", KeyFileName, keyName);
        }
        finally
        {
            if (File.Exists(fileName))
            {
                File.Delete(fileName);
            }
        }
    }
}