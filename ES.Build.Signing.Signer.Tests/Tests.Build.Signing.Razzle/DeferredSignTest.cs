// <copyright file="DeferredSignTest.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Signer.Tests;

//using System.IO; Use Long versions of Path, Directory, and File

[TestClass]
public sealed class DeferredSignTest : TestBase
{
    private static string NtTreeTempFolder { get; set; }
    private static string SdxRootTempFolder { get; set; }

    [ClassInitialize]
    public static void ClassInitialize(TestContext context)
    {
        // Make a temp folders
        NtTreeTempFolder = LongPath.GetFullPath(LongPath.Combine(context.TestRunDirectory, TestConstantsRazzle.NtTreeEnv));
        LongDirectory.CreateDirectory(NtTreeTempFolder);

        SdxRootTempFolder = LongPath.GetFullPath(LongPath.Combine(context.TestRunDirectory, TestConstantsRazzle.SdxRootEnv));
        LongDirectory.CreateDirectory(SdxRootTempFolder);

        // Point _NTTREE at the test temp folder so that SignInfo creation doesn't fail
        Variables._NTTREE = NtTreeTempFolder;
        Variables.SDXROOT = SdxRootTempFolder;
    }

    [TestCleanup]
    public void CleanupOnTestExit()
    {
        Variables.WSDDelaySign = null;
    }

    [TestMethod]
    [DeploymentItem("TestData\\SigningFilterOptions.json")]
    public void DeferredFilterSanityTest()
    {
        DeferredFilterMainPathTest("SigningFilterOptions.json");
    }

    [TestMethod]
    public void DeferredSigningFilterOptionsNonExistingConfigFileProceedSilently()
    {
        // proceeded silently
        new DeferredSign("DoesNotExist.json").FilterSignInfos(GetSignFilesForSanityTest());
    }

    [TestMethod]
    [DeploymentItem("TestData\\SigningFilterOptions.json")]
    public void IsEnabledReturnsFalseWhenEnvironmentVariableIsNotSet()
    {
        DeferredSign deferedSignRazzle = new("SigningFilterOptions.json");

        Variables.WSDDelaySign = null;
        Assert.IsFalse(deferedSignRazzle.IsEnabled());

        Variables.WSDDelaySign = "  ";
        Assert.IsFalse(deferedSignRazzle.IsEnabled());

        Variables.WSDDelaySign = string.Empty;
        Assert.IsFalse(deferedSignRazzle.IsEnabled());
    }

    [TestMethod]
    [DeploymentItem("TestData\\SigningFilterOptions.json")]
    public void IsEnabledReturnsTrueWhenEnvVariableAndConfigExists()
    {
        Variables.WSDDelaySign = "true";
        DeferredSign deferedSignRazzle = new("SigningFilterOptions.json");
        Assert.IsTrue(deferedSignRazzle.IsEnabled());
    }

    [TestMethod]
    [DeploymentItem("TestData\\SigningFilterOptions.json")]
    public void IsEnabledReturnsFalseWhenConfigExistsButNotEnvVariable()
    {
        Variables.WSDDelaySign = null;
        DeferredSign deferedSignRazzle = new("SigningFilterOptions.json");
        Assert.IsFalse(deferedSignRazzle.IsEnabled());
    }

    [TestMethod]
    public void IsEnabledReturnsFalseWhenConfigDoesNotExist()
    {
        Variables.WSDDelaySign = "true";
        DeferredSign deferedSignRazzle = new("file_should_never_exist.json");
        Assert.IsFalse(deferedSignRazzle.IsEnabled());
    }

    [TestMethod]
    [DeploymentItem("TestData\\SigningFilterOptions_Empty_json.json")]
    public void IsEnabledReturnsTrueWhenConfigExistsButEmptyJson()
    {
        Variables.WSDDelaySign = "true";
        DeferredSign deferedSignRazzle = new("SigningFilterOptions_Empty_json.json");
        Assert.IsTrue(deferedSignRazzle.IsEnabled());

        deferedSignRazzle.FilterSignInfos(GetSignFilesForSanityTest());
    }

    [TestMethod]
    [DeploymentItem("TestData\\SigningFilterOptions_Empty.json")]
    public void IsEnabledReturnsTrueWhenConfigExistsButEmpty()
    {
        Variables.WSDDelaySign = "true";
        DeferredSign deferedSignRazzle = new("SigningFilterOptions_Empty.json");
        Assert.IsTrue(deferedSignRazzle.IsEnabled());

        deferedSignRazzle.FilterSignInfos(GetSignFilesForSanityTest());
    }

    private static List<SignInfo> GetSignFilesForSanityTest()
    {
        return [
            new SignInfo("Test1.dll"), new SignInfo("Test2.dll"), new SignInfo("Test3.bin"), new SignInfo("Test4.dat")
        ];
    }

    private static void DeferredFilterMainPathTest(string signingOptionsFilePath)
    {
        List<SignInfo> filesToSign = GetSignFilesForSanityTest();

        DeferredSign deferedSignRazzle = new(signingOptionsFilePath);

        List<SignInfo> filteredFiles = deferedSignRazzle.FilterSignInfos(filesToSign);

        Assert.AreEqual<int>(2, filteredFiles.Count());

        //Only Test1.dll and Test2.dll files should remain in the list.
        Assert.IsTrue(filteredFiles.Any(e => e.FileName.Equals("Test1.dll", StringComparison.InvariantCultureIgnoreCase)));
        Assert.IsTrue(filteredFiles.Any(e => e.FileName.Equals("Test2.dll", StringComparison.InvariantCultureIgnoreCase)));

        Assert.IsFalse(filteredFiles.Any(e => e.FileName.Equals("Test3.bin", StringComparison.InvariantCultureIgnoreCase)));
    }
}