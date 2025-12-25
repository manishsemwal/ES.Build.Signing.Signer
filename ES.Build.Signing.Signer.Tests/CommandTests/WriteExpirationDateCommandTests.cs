// <copyright file="WriteExpirationDateCommandTests.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Signer.Tests.Command;

using System.IO.Compression;
using ES.Build.Signing.Library.Commands;

/// <summary>
/// This class tests the write expiration date command extract expiration date method
/// Integration test for the entire flow is in SignerExeTest.ps1
/// </summary>
[TestClass]
public sealed class WriteExpirationDateCommandTests : CommandTestBase
{
    private string TestDataDir = Path.Combine(Environment.CurrentDirectory, "TestData");
    private const string DefaultTestFileName = "ES.Build.Signing.Library.dll";

    [TestMethod]
    public void ExtractExpirationDate_Cose()
    {
        var command = new WriteExpirationDateCommand();
        var input = "Not After: 5/16/2024 11:33:18 AM";

        var result = command.ExtractExpirationDate(input);

        Assert.AreEqual(new DateTime(2024, 5, 16, 11, 33, 18), result);
    }

    [TestMethod]
    public void ExtractExpirationDate_Nuget()
    {
        var command = new WriteExpirationDateCommand();
        var input = "Valid from: 2/16/2023 10:34:14 AM to 5/16/2024 11:34:14 AM";

        var result = command.ExtractExpirationDate(input);

        Assert.AreEqual(new DateTime(2024, 5, 16, 11, 34, 14), result);
    }

    [TestMethod]
    public void ExtractExpirationDate_signtool()
    {
        var command = new WriteExpirationDateCommand();
        var input = "Expires:   Mon Sep 15 13:16:55 2025";

        var result = command.ExtractExpirationDate(input);

        Assert.AreEqual(new DateTime(2025, 9, 15, 13, 16, 55), result);
    }

    [TestMethod]
    public void ExtractExpirationDate_InvalidDate()
    {
        var command = new WriteExpirationDateCommand();
        var input = "invalid date";

        var result = command.ExtractExpirationDate(input);
        Assert.IsNull(result);
    }

    [TestMethod]
    public void GetExpirationDate()
    {
        var command = new WriteExpirationDateCommand();

        var result = command.GetExpirationDate("WindowsSystemComponentP7", string.Empty);
        Assert.IsNull(result);
    }

    /// <summary>
    /// Execute WriteExpirationDateCommand when cert xml with FileAllowList is available.
    /// WriteExpirationDateCommand should ignore the FileAllowList and not fail due to sample file not being in the AllowList.
    /// </summary>
    [TestMethod]
    public void WriteExpirationDateCommandTest_WithFileAllowListInCertInfoFile()
    {
        string osBuildToolsRoot = CommandLineArgs["OSBuildToolsRoot"];
        string cacheSampleFilesDir = Path.Combine(osBuildToolsRoot, "CacheSampleFiles");
        Directory.CreateDirectory(cacheSampleFilesDir);

        string expirationDateFolderPath = Path.Combine(osBuildToolsRoot, "ExpirationDate");

        // Copy test file to sign with name format defined in WriteExpirationDateCommand command: <scenarioName>.*
        // to the test run directory and used by the command.
        File.Copy($"{DefaultTestFileName}", Path.Combine(cacheSampleFilesDir, "MicrosoftCorporation.dll"), true);

        // Set path to test certificate info file containing FileAllowList corresponding to MicrosoftCorporation scenario.
        CommandLineArgs.Add("FileAllowListPaths", Path.Combine(Environment.CurrentDirectory, "TestData", "FileAllowList", "CsSha2.xml"));
        CommandLineArgs.Add("CacheSampleFilesPath", cacheSampleFilesDir);
        CommandLineArgs.Add("ExpirationDateFolderPath", expirationDateFolderPath);
        string responseFilePath = WriteCommandLineArgsToVarsFile();

        int result = CommandLine.Execute(["writeexpirationdate", $"@{responseFilePath}"]);
        Assert.AreEqual(0, result);
        Assert.IsTrue(File.Exists(Path.Combine(expirationDateFolderPath, "TestSignOnly", "MicrosoftCorporation")));
    }

    [TestMethod]
    [DataRow(ResourceConstants.CertificateInfoFolderPath)]
    [DataRow(ResourceConstants.Sha384CertificateInfoFolderPath)]
    public void WriteExpirationDateCommandTest(string certInfoDir)
    {
        string osBuildToolsRoot = CommandLineArgs["OSBuildToolsRoot"];
        string cacheSampleFilesDir = Path.Combine(osBuildToolsRoot, "CacheSampleFiles");
        ZipFile.ExtractToDirectory(Path.Combine(TestDataDir, "CacheSampleFiles.zip"), osBuildToolsRoot, true);

        string expirationDateFolderPath = Path.Combine(osBuildToolsRoot, "ExpirationDate");

        CommandLineArgs.Add("CertificateInfoFolderPath", certInfoDir);
        CommandLineArgs.Add("CacheSampleFilesPath", cacheSampleFilesDir);
        CommandLineArgs.Add("ExpirationDateFolderPath", expirationDateFolderPath);

        string responseFilePath = WriteCommandLineArgsToVarsFile();

        int result = CommandLine.Execute(["writeexpirationdate", $"@{responseFilePath}"]);
        Assert.AreEqual(0, result);
    }

    [TestMethod]
    public void FilterScenariosTest()
    {
        ScenarioProvider scenarioProvider = new();
        var command = new WriteExpirationDateCommand();

        Scenario[] scenarios = scenarioProvider.GetScenarios();
        Assert.AreEqual(87, scenarios.Length);
        // deltas to the quantity of all scenarios are retained
        Assert.AreEqual(87-4, command.FilterScenarios(scenarios, SigningType.TestSignOnly).Length);
        Assert.AreEqual(87-15, command.FilterScenarios(scenarios, SigningType.FlightSignAlways).Length);
        Assert.AreEqual(87-4, command.FilterScenarios(scenarios, SigningType.ReleaseSignAlways).Length);
    }
}
