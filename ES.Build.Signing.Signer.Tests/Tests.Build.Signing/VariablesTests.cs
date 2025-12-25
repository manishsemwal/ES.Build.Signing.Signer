// <copyright file="VariablesTests.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Signer.Tests;

using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;

[TestClass]
public sealed class VariablesTests : TestBase
{
    /// <summary>
    /// Tests GetVariable behavior when the option is not set and hence the option name is not available in the dictionary.
    /// </summary>
    [TestMethod]
    public void TestGetVariableWithoutSettingOptionName()
    {
        Assert.IsNull(Variables.Temp);
    }

    /// <summary>
    /// Tests GetVariable behavior when an option is set.
    /// </summary>
    [TestMethod]
    public void TestGetVariableWhenOptionIsSet()
    {
        Variables.Temp = "tempPath";
        Assert.AreEqual("tempPath", Variables.Temp);
    }

    /// <summary>
    /// Tests the behavior of clearing all the variables.
    /// </summary>
    [TestMethod]
    public void TestClear()
    {
        Variables.Temp = "tempPath";
        Variables.SigningPrssEsrpClientFlightLoadPercentage = 50;

        Variables.Clear();

        Assert.IsNull(Variables.Temp);
        Assert.IsTrue(Variables.SigningPrssEsrpClientFlightLoadPercentage == 0);
    }

    /// <summary>
    /// Ensures we can set and read each type
    /// </summary>
    [TestMethod]
    public void GetAndSetVariable_ForEachType()
    {
        // Get and Set methods are private, so we can only test indirectly

        // string?
        Variables.Temp = "A";
        Assert.AreEqual("A", Variables.Temp);

        // int
        Variables.SigningPrssMinRetryWaitSeconds = 5;
        Assert.AreEqual(5, Variables.SigningPrssMinRetryWaitSeconds);

        // string[]?
        Variables.SignInfoPublishRoots = ["Hello"];
        Assert.AreEqual("Hello", Variables.SignInfoPublishRoots[0]);

        // bool
        Variables.SignInfoHashEnabled = true;
        Assert.AreEqual(true, Variables.SignInfoHashEnabled);
    }

    /// <summary>
    /// Tests null throw for expanding variables
    /// </summary>
    [TestMethod]
    [ExpectedException(typeof(ArgumentNullException))]
    public void VariablesTests_ThrowsOnNull()
    {
        // We need to disable this as we are literally checking to ensure the null case is handled here
        // We can't totally rely on correct caller language feature behaviors :)
#pragma warning disable CS8625 // Cannot convert null literal to non-nullable reference type.
        string result = Variables.ExpandVariables(null);
#pragma warning restore CS8625 // Cannot convert null literal to non-nullable reference type.
    }

    /// <summary>
    /// Tests empty string doesn't throw
    /// </summary>
    [TestMethod]
    public void VariablesTests_NothingToExpand()
    {
        string path = string.Empty;

        string result = Variables.ExpandVariables(path);

        Assert.AreEqual(path, result);
    }

    /// <summary>
    /// Tests expanding variables
    /// </summary>
    [TestMethod]
    public void VariablesTests_ExpansionExists()
    {
        Variables.Temp = "A";
        Variables._BuildType = "B";
        Variables._BuildArch = "C";
        Variables._BuildBranch = "D";

        string input = @$"%{nameof(Variables.Temp)}%\%{nameof(Variables._BuildType)}%\%{nameof(Variables._BuildArch)}%\%{nameof(Variables._BuildBranch)}%";
        string expected = @"A\B\C\D";

        string result = Variables.ExpandVariables(input);

        Assert.AreEqual(expected, result);
    }

    /// <summary>
    /// Tests variables that don't exist don't get expanded
    /// </summary>
    [TestMethod]
    public void VariablesTests_ExpansionNoneAvailable()
    {
        Variables.Temp = "A";
        Variables._BuildType = "B";
        Variables._BuildArch = "C";
        Variables._BuildBranch = "D";

        string input = @$"%notA%\%notB%\%notC%\%notD%";

        string result = Variables.ExpandVariables(input);

        Assert.AreEqual(input, result);
    }

    /// <summary>
    /// Tests when the a % might be shared
    /// </summary>
    [TestMethod]
    public void VariablesTests_SharedSeperator()
    {
        Variables.Temp = "A";
        Variables._BuildType = "B";
        Variables._BuildArch = "C";
        Variables._BuildBranch = "D";

        string input = @$"%{nameof(Variables.Temp)}%{nameof(Variables._BuildType)}%{nameof(Variables._BuildArch)}%{nameof(Variables._BuildBranch)}%";
        string expected = @$"A{nameof(Variables._BuildType)}C{nameof(Variables._BuildBranch)}%";

        string result = Variables.ExpandVariables(input);

        Assert.AreEqual(expected, result);
    }

    /// <summary>
    /// Tests expanding temp with $(temp) and %temp%
    /// </summary>
    [TestMethod]
    public void VariablesTests_ExpandTemp()
    {
        Variables.Temp = "myTempDirectory";

        string testString = Path.Combine("%temp%", "whatever");
        string expected = Path.Combine(Variables.Temp, "whatever");

        Assert.AreEqual(expected, Variables.ExpandVariables(testString));

        testString = Path.Combine("$(temp)", "whatever");
        Assert.AreEqual(expected, Variables.ExpandVariables(testString));
    }

    /// <summary>
    /// Tests expanding temp with $(temp) and %temp%
    /// </summary>
    [TestMethod]
    public void VariablesTests_ExpandAllStrings()
    {
        Variables.Temp = "myTempDirectory";
        string directoryName = "whatever";
        string expected = Path.Combine(Variables.Temp, directoryName);

        // Try setting non string value
        Variables.SignInfoHashEnabled = false;

        Variables.MakeDir = Path.Combine("%temp%", directoryName);
        Variables.ExpandAllStringVariables();
        Assert.AreEqual(expected, Variables.MakeDir);

        // Try setting null
        Variables.NuGetExePath = null;

        Variables.MakeDir = Path.Combine("$(temp)", directoryName);
        Variables.ExpandAllStringVariables();
        Assert.AreEqual(expected, Variables.MakeDir);
    }

    /// <summary>
    /// Tests getting the branch
    /// </summary>
    [TestMethod]
    public void VariablesTests_Branch()
    {
        Variables.BuildOfficialBranch = null;
        Variables._BuildBranch = string.Empty;
        Variables._BuildBranch = null;
        Assert.AreEqual(Variables.Branch, LogConstants.Unknown);

        Variables.BuildOfficialBranch = string.Empty;
        Variables._BuildBranch = "GitEnlistment";
        Assert.AreEqual(Variables.Branch, LogConstants.Unknown);

        Variables.WBABranch = "rs_es_data";
        Assert.AreEqual(Variables.Branch, "rs_es_data");

        Variables.BuildOfficialBranch = "rs_es_worf";
        Variables._BuildBranch = "rs_es_troy";
        Assert.AreEqual(Variables.Branch, "rs_es_worf");

        Variables.BuildOfficialBranch = "rs_es_picard";
        Variables._BuildBranch = "GitEnlistment";
        Assert.AreEqual(Variables.Branch, "rs_es_picard");
    }

    /// <summary>
    /// Test recursive expansion of variables.
    /// </summary>
    [TestMethod]
    public void VariablesTests_RecursiveExpansion()
    {
        Variables.Clear();
        Variables.OSBuildToolsRoot = @"d:\os\tools";
        Variables.CacheConfigPath = $@"$({nameof(Variables.CacheFolderPath)})\cache.config";
        Variables.CacheFolderPath = $@"$({nameof(Variables.MachineDataSigning)})\cache";
        Variables.MachineDataSigning = @$"$({nameof(Variables.OSBuildToolsRoot)})\{GenericConstants.MachineDataFolderName}\$({nameof(Variables._BuildArch)})$({nameof(Variables._BuildType)})\{GenericConstants.Signing}";
        Variables._BuildArch = "amd64";
        Variables._BuildType = "fre";
        Variables.TheWaysDir = $@"$({nameof(Variables.OSBuildToolsRoot)})\ringed\theways";

        Variables.ExpandAllStringVariables();

        Assert.AreEqual(@"d:\os\tools\.machinedata\amd64fre\signing\cache\cache.config", Variables.CacheConfigPath);
        Assert.AreEqual(@"d:\os\tools\.machinedata\amd64fre\signing\cache", Variables.CacheFolderPath);
        Assert.AreEqual(@"d:\os\tools\.machinedata\amd64fre\signing", Variables.MachineDataSigning);
        Assert.AreEqual(@"d:\os\tools", Variables.OSBuildToolsRoot);
        Assert.AreEqual("amd64", Variables._BuildArch);
        Assert.AreEqual("fre", Variables._BuildType);
        Assert.AreEqual(@"d:\os\tools\ringed\theways", Variables.TheWaysDir);
    }

    /// <summary>
    /// Test expansion of variables in an array.
    /// </summary>
    [TestMethod]
    public void VariablesTests_ExpandArray()
    {
        Variables.Clear();
        Variables.SigningEsrpCopsOverrideFiles = [$@"$({nameof(Variables.SigningEsrpConfigDir)})\755021502.json", $@"$({nameof(Variables.SigningEsrpConfigDir)})\855021502.json", $@"$({nameof(Variables.SigningEsrpConfigDir)})\955021502.json"];
        Variables.SigningEsrpConfigDir = $@"$({nameof(Variables.OSBuildBranchConfig)})\{GenericConstants.Signing}\esrp";
        Variables.OSBuildBranchConfig = @"d:\os\src\build\config";

        Variables.ExpandAllStringVariables();

        string[] expectedSigningEsrpCopsOverrideFiles =
            [
                @"d:\os\src\build\config\signing\esrp\755021502.json",
                @"d:\os\src\build\config\signing\esrp\855021502.json",
                @"d:\os\src\build\config\signing\esrp\955021502.json"
            ];
        CollectionAssert.AreEqual(expectedSigningEsrpCopsOverrideFiles, Variables.SigningEsrpCopsOverrideFiles);
        Assert.AreEqual(@"d:\os\src\build\config", Variables.OSBuildBranchConfig);
        Assert.AreEqual(@"d:\os\src\build\config\signing\esrp", Variables.SigningEsrpConfigDir);
    }

    /// <summary>
    /// Test expand variables containing environment variables.
    /// </summary>
    [TestMethod]
    public void TestExpandVariables_WithEnvVars()
    {
        string expected = Environment.GetEnvironmentVariable("temp");
        string result = Variables.ExpandVariables("%temp%");
        Assert.AreEqual(expected, result);

        Variables.EkuValuesFilePath = "%temp%";
        Variables.KeyFileSearchPaths = ["%temp%"];
        Variables.ExpandAllStringVariables();

        Assert.AreEqual(expected, Variables.EkuValuesFilePath);
        Assert.AreEqual(expected, Variables.KeyFileSearchPaths[0]);
    }

    /// <summary>
    /// Test expand variables containing cyclic references.
    /// </summary>
    [TestMethod]
    public void TestExpandVariables_WithCyclicReferences()
    {
        string tempEnvVar = Environment.GetEnvironmentVariable("temp");

        Variables.Clear();
        Variables.Temp = @"%temp%\tmp";
        string result = Variables.ExpandVariables(Variables.Temp);
        Assert.AreEqual($@"{tempEnvVar}\tmp\tmp", Variables.Temp);
        Assert.AreEqual($@"{tempEnvVar}\tmp\tmp\tmp", result);

        Variables.Clear();
        Variables.Temp = @"$(temp)\tmp";
        result = Variables.ExpandVariables(Variables.Temp);
        Assert.AreEqual(@"$(temp)\tmp\tmp", Variables.Temp);
        Assert.AreEqual(@"$(temp)\tmp\tmp\tmp", result);

        Variables.Clear();
        Variables.Temp = @"$(EkuValuesFilePath)\tmp";
        Variables.EkuValuesFilePath = @"%temp%\eku";
        result = Variables.ExpandVariables(Variables.Temp);
        Assert.AreEqual($@"{tempEnvVar}\eku\tmp\eku\tmp", result);
        Assert.AreEqual($@"{tempEnvVar}\eku\tmp", Variables.Temp);
        Assert.AreEqual($@"{tempEnvVar}\eku\tmp\eku", Variables.EkuValuesFilePath);

        Variables.Clear();
        Variables.Temp = @"$(EkuValuesFilePath)\tmp";
        Variables.EkuValuesFilePath = @"$(temp)\eku";
        result = Variables.ExpandVariables(Variables.EkuValuesFilePath);
        Assert.AreEqual(@"$(EkuValuesFilePath)\tmp\eku\tmp\eku", result);
        Assert.AreEqual(@"$(EkuValuesFilePath)\tmp\eku", Variables.EkuValuesFilePath);
        Assert.AreEqual(@"$(EkuValuesFilePath)\tmp\eku\tmp", Variables.Temp);
    }

    [TestMethod]
    public void TestExpandAllStringVariables_WithCyclicReferences()
    {
        string tempEnvVar = Environment.GetEnvironmentVariable("temp");

        Variables.Clear();
        Variables.Temp = @"%temp%\tmp";
        Variables.ExpandAllStringVariables();
        Assert.AreEqual($@"{tempEnvVar}\tmp\tmp", Variables.Temp);

        Variables.Clear();
        Variables.Temp = @"$(temp)\tmp";
        Variables.ExpandAllStringVariables();
        Assert.AreEqual(@"$(temp)\tmp\tmp", Variables.Temp);
    }
}