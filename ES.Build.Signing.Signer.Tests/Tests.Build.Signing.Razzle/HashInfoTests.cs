// <copyright file="HashInfoTests.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Signer.Tests;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

/// <summary>
/// Tests for HashInfo implementation.
/// </summary>
[TestClass]
[DeploymentItem("TestData\\TestEkuValues.xml")]
public class HashInfoTests : TestBase
{
    private static string TestFileName;
    private const string TestEkuValuesFileName = "TestEkuValues.xml";

    private static string NtTreeTempFolder;
    private static string SdxRootTempFolder;

    #region Init & Cleanup

    [ClassInitialize]
    public static void ClassInitialize(TestContext context)
    {
        NtTreeTempFolder = Path.GetFullPath(Path.Combine(context.TestRunDirectory, TestConstantsRazzle.NtTreeEnv));
        Directory.CreateDirectory(NtTreeTempFolder);

        SdxRootTempFolder = Path.GetFullPath(Path.Combine(context.TestRunDirectory, TestConstantsRazzle.SdxRootEnv));
        Directory.CreateDirectory(SdxRootTempFolder);

        TestFileName = Path.Combine(NtTreeTempFolder, TestEkuValuesFileName);
        File.Copy(TestEkuValuesFileName, TestFileName, true);

    }

    [ClassCleanup]
    public static void ClassCleanup()
    {
        if (Directory.Exists(NtTreeTempFolder))
        {
            Directory.Delete(NtTreeTempFolder, true);
        }
        if (Directory.Exists(SdxRootTempFolder))
        {
            Directory.Delete(SdxRootTempFolder, true);
        }
    }

    [TestInitialize]
    public override void TestInitialize()
    {
        base.TestInitialize();

        Variables._BuildArch = "x86";

        // Point _NTTREE at the test temp folder so that SignInfo creation doesn't fail
        Variables._NTTREE = NtTreeTempFolder;
        Variables.SDXROOT = SdxRootTempFolder;

        List<string?> signInfoPublishRoots = [Variables._NTTREE_BAK, Variables._NTTREE];
        Variables.SignInfoPublishRoots = signInfoPublishRoots
            .Where(r => r is not null)
            .ToArray();
    }
    #endregion

    /// <summary>
    /// Test method to test GetHashInfo method
    /// </summary>
    //[TestMethod]
    public void HashInfo_GetHashInfoFileTest()
    {
        //Arrange
        LongFileInfo signInfoFile = new(TestFileName);

        HashInfo hashInfo = HashInfo.GetHashInfo(signInfoFile, SHA256.Create());

        //print the binary value of the file
        byte[] fileBytes = File.ReadAllBytes(TestFileName);
        string fileBinary = string.Join("", fileBytes.Select(b => Convert.ToString(b, 2).PadLeft(8, '0')));

        string contents = File.ReadAllText(TestFileName);

        string message = $"Binary:{fileBinary}\nString:{contents}";

        Assert.AreEqual("SHA256", hashInfo.HashType);
        Assert.AreEqual("NCnnMe57VD7UwGWa5OFo8/43qUGYJOiiR4P05MyP5ks=", hashInfo.HashValue, message);
    }

    /// <summary>
    /// Test method to test GetHashInfo method
    /// </summary>
    [TestMethod]
    public void HashInfo_GetHashInfoStringTest()
    {
        //Arrange
        string data = "Microsoft Corporation";

        //Act
        HashInfo hashInfo = HashInfo.GetHashInfo(data, SHA256.Create());

        //Assert
        Assert.AreEqual("SHA256", hashInfo.HashType);
        Assert.AreEqual("8J6AlZzKGLisULHKP7lM0MjECzY6StmRzygfvs9EQgg=", hashInfo.HashValue);
    }

    [TestMethod]
    public void HashInfo_GetHashInfoStringSha512()
    {
        //Arrange
        string data = "Microsoft Corporation";

        //Act
        HashInfo hashInfo = HashInfo.GetHashInfo(data, SHA512.Create());

        //Assert
        Assert.AreEqual("SHA512", hashInfo.HashType);
        Assert.AreEqual("892xYBMF+B4xFoGRrAzX+DJkLGB8j7VlqqtuuY15Nl2XujeJD9Bnv7F1y50tBpOGxacc30GnOkInLcNGm8Lrzg==", hashInfo.HashValue);
    }

    /// <summary>
    /// Test equals method for success case
    /// </summary>
    [TestMethod]
    public void HashInfo_EqualsTest()
    {
        //Arrange
        HashInfo hashInfo1 = new("SHA256", "NCnnMe57VD7UwGWa5OFo8/43qUGYJOiiR4P05MyP5ks=");
        HashInfo hashInfo2 = new("SHA256", "NCnnMe57VD7UwGWa5OFo8/43qUGYJOiiR4P05MyP5ks=");

        //Assert
        Assert.IsTrue(hashInfo1.Equals(hashInfo2));
    }

    /// <summary>
    /// Test equals method for failure case
    /// </summary>
    [TestMethod]
    public void HashInfo_UnequalsTest()
    {
        //Arrange
        HashInfo hashInfo1 = new("SHA256", "43qUGYJOiiR4P05MyP5ks43qUGYJOiiR4P05MyP5ks=");
        HashInfo hashInfo2 = new("SHA256", "NCnnMe57VD7UwGWa5OFo8/43qUGYJOiiR4P05MyP5ks=");

        //Assert
        Assert.IsFalse(hashInfo1.Equals(hashInfo2));
    }

}
