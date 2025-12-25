// <copyright file="CommandLineTests.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

// Ignore Spelling: req

namespace ES.Build.Signing.Signer.Tests.Command;

using System;
using System.Reflection;
using System.Security.Cryptography.Cose;
using System.Security.Cryptography.Pkcs;
using System.Security.Cryptography.X509Certificates;
using CoseIndirectSignature.Extensions;
using CoseSign1.Certificates.Local.Validators;
using CoseX509;
using ES.Build.Signing.Library;
using ES.Build.Signing.Library.Telmetry;
using ES.Build.TestExtensions;

/// <summary>
/// End-to-end command tests.
/// </summary>
[TestClass]
public class CommandLineTests : CommandTestBase
{
    private const string TestAppxPackage = "TestAppx.appx";
    private const string TestSbomFile = "TestSbom.spdx.json";
    private const string TestVsixFile = "testvsix.vsix";
    private const string TestAssembly = "ES.Build.Signing.Library.dll";
    private const string TestNugetPackage = "testnuget.nupkg";
    private const string TestP7InputFile = "TestP7.bin";
    private const string TestRootCertPath = "Microsoft_Testing_Root_Certificate_Authority_2010.cer";
    private bool WriteThumbprintsDone;
    private static string? ThumbprintsFolder;
    private static Dictionary<string, string> OIDMap = new()
    {
        { "InternalName", "1.3.6.1.4.1.311.2.7.1" },
        { "OriginalFilename", "1.3.6.1.4.1.311.2.7.6" },
        { "FileVersion", "1.3.6.1.4.1.311.2.7.2" },
        { "FileDescription", "1.3.6.1.4.1.311.2.7.3" },
        { "Product", "1.3.6.1.4.1.311.2.7.4" },
        { "ProductVersion", "1.3.6.1.4.1.311.2.7.5" },
        { "Language", "1.3.6.1.4.1.311.2.7.7" },
        { "Author", "1.3.6.1.4.1.311.2.7.8" },
        { "EmailAddress", "1.2.840.113549.1.9.1" },
        { "SourceUrl", "1.3.6.1.4.1.311.2.7.10" },
        { "PublishTime", "1.3.6.1.4.1.311.2.7.9"}
    };

    /// <summary>
    /// Per test initialization.
    /// </summary>
    /// <param name="context"></param>
    [TestInitialize]
    public override void TestInitialize()
    {
        base.TestInitialize();

        // Write thumbprints so that cert rotation doesn't break tests.
        // Write thumbprints writes the last update token thumbprint data to a disk cache.
        // The last update token is the evidence written by SignCertInstaller after installing certs from staging key vault.
        // When tests run after this, they pick the cert corresponding to thumbprint as installed from key vault and not cert xml file.
        if (!WriteThumbprintsDone)
        {
            //TODO:We have to make Signcertinstaller.exe call to place token in the below path before this writethumbprints execution. Follow up in work item: #45765425(Toolbenders Board)
            //For now its working because it takes checked-in token file from test data, but issue will raise certs are rotated.
            CommandLineArgs["LastUpdateTokenDirectory"] = @"TestData\SignCertInstallerTestTokens";

            string responseFilePath = WriteCommandLineArgsToVarsFile();

            int result = CommandLine.Execute(
            [
                "writethumbprints", $"@{responseFilePath}",
            ]);

            Assert.IsTrue(result == 0, "Write thumbprints failed. Further tests may fail due to cert thumbprint mismatch.");
            WriteThumbprintsDone = true;
            ThumbprintsFolder = Variables.ThumbprintsFolderPath;
        }
    }

    /// <summary>
    /// Cleanup after all the tests in this class are done.
    /// </summary>
    [ClassCleanup(ClassCleanupBehavior.EndOfClass)]
    public static void ClassCleanup()
    {
        if (!string.IsNullOrWhiteSpace(ThumbprintsFolder) && Directory.Exists(ThumbprintsFolder))
        {
            Directory.Delete(ThumbprintsFolder, true);
        }
    }

    /// <summary>
    /// Test certsubjectname signer verb[Get the subject name for a signing scenario] ---- WORKING
    /// </summary>
    [TestMethod]
    public void CertSubjectName_Tests()
    {
        CommandLineArgs["ScenarioName"] = "WindowsKitsPage";
        const string ExpectedSubjectName = "CN=Microsoft Windows Kits Publisher Test Certificate, O=Microsoft Corporation, L=Redmond, S=Washington, C=US";

        // Write the response file
        string responseFilePath = WriteCommandLineArgsToVarsFile();

        int result = CommandLine.Execute(
        [
            "certsubjectname",
            $"@{responseFilePath}",
        ]);
        Assert.IsTrue(result == 0, "An error occurred during CertSubjectName_Tests command test execution");
        Assert.IsTrue(CommandOutputMessages.Count > 0);
        Assert.AreEqual(ExpectedSubjectName, CommandOutputMessages[0]);
    }

    /// <summary>
    /// Checks if the specified scenario is enabled on this code
    /// Pass SigningScenario as <EkuType>-<Algorithm>-<HashType> , given combination should be present in scenarios.xml
    /// and scenariosfilter.xml(with given build branch)
    /// </summary>
    [TestMethod]
    public void CheckScenarioSigner_MSCorpTest_Tests()
    {
        const string ExpectedOutput = "ScenarioEnabled=True";
        CommandLineArgs["SigningScenario"] = "Cs-Sha2-File";

        // Write the response file
        string responseFilePath = WriteCommandLineArgsToVarsFile();

        int result = CommandLine.Execute(
        [
            "check",
            $"@{responseFilePath}",
        ]);
        Assert.IsTrue(result == 0, "An error occurred during AuthentiCodeSigner_MSCorpFlight_Tests command test execution");
        Assert.IsTrue(CommandOutputMessages.Count > 0);
        Assert.AreEqual(ExpectedOutput, CommandOutputMessages[0]);
    }

    [PipelineTestMethod]
    [DataRow("TestPackageSha256.appx", "100")]
    [DataRow("TestPackageSha384.appx", "100")]
    [DataRow("TestPackageSha384.msix", "100")]
    [DataRow("TestPackageSha384.msix", "100")]
    public void AuthenticodeSignCommand_AppxMsixConfigEsrpTest(string fileName, string esrpPercentage)
        => AuthenticodeSignCommand_AppxMsixConfigTest(fileName, esrpPercentage);

    [TestMethod]
    [DataRow("TestPackageSha256.appx", "0")]
    [DataRow("TestPackageSha384.appx", "0")]
    [DataRow("TestPackageSha256.msix", "0")]
    [DataRow("TestPackageSha384.msix", "0")]
    public void AuthenticodeSignCommand_AppxMsixConfigLocalTest(string fileName, string esrpPercentage)
        => AuthenticodeSignCommand_AppxMsixConfigTest(fileName, esrpPercentage);

    public void AuthenticodeSignCommand_AppxMsixConfigTest(string fileName, string esrpPercentage)
    {
        Environment.SetEnvironmentVariable("OSBuildToolsRoot", TestContext!.TestRunDirectory);

        string fileToSign = Path.Combine(TestContext!.TestRunDirectory, fileName);
        string assemblyPath = Path.GetDirectoryName(path: Assembly.GetExecutingAssembly().Location) ?? throw new FileNotFoundException("Assembly path not resolved");
        string testFilePath = Path.Combine(@$"{assemblyPath}\TestData\{fileName}");
        File.Copy(testFilePath, fileToSign, true);

        string listFile = Path.Combine(TestContext!.TestRunDirectory, "FilesToSign.lst");
        File.WriteAllText(listFile, fileToSign);

        CommandLineArgs["ScenarioName"] = "AppStoreSha2";
        CommandLineArgs["SigningPolicyName"] = "Test";
        CommandLineArgs["InputFile"] = "true";
        CommandLineArgs["Files"] = listFile;
        CommandLineArgs["SigningEsrpClientTestSignEnabled"] = "true";
        CommandLineArgs["SigningPrssEsrpClientLoadPercentage"] = esrpPercentage;

        // Write the response file
        string responseFilePath = WriteCommandLineArgsToVarsFile();

        Assert.AreEqual((int)ErrorCodes.None, CommandLine.Execute(["authenticode", $"@{responseFilePath}"]));
    }

    /// <summary>
    /// Tests authenticode 'Test' and 'Flight' signing with different scenarios and SignInfoHashEnabled option.
    /// Creates a copy of ES.Build.Signing.Library.dll file to use as a test dll for signing.
    /// </summary>
    /// <param name="signingPolicyName">Signing mode/policy name similar to what gets passed from build config.</param>
    /// <param name="scenarioName">Sign scenario name.</param>
    /// <param name="signInfoHashEnabled">true if SignInfoHashEnabled option is true;false otherwise.</param>
    [TestMethod]
    [DataRow("Test", "MicrosoftCorporation", "true", "")]
    [DataRow("Test", "MicrosoftCorporation", "false", "")]
    [DataRow("Test", "WhdvBioIum", "true", "")]
    [DataRow("Test", "WhdvBioIum", "false", "")]
    [DataRow("Test", "TrustedApp", "false", "")]
    [DataRow("Test", "TrustedAppUnsecured", "false", "")]
    [DataRow("Test", "TrustedAppSKExtension", "false", "")]
    [DataRow("Test", "TrustedAppPrivileged", "false", "")]
    [DataRow("Test", "MicrosoftCorporation", "true", "SequentialSigning")]
    [DataRow("Test", "MicrosoftCorporation", "false", "SequentialSigning")]
    [DataRow("Test", "WhdvBioIum", "true", "SequentialSigning")]
    [DataRow("Test", "WhdvBioIum", "false", "SequentialSigning")]
    public void AuthenticodeSignCommand_WithDifferentTestScenarios(
        string signingPolicyName, string scenarioName, string signInfoHashEnabled, string flags)
    => AuthenticodeSignCommand_WithDifferentScenarios(signingPolicyName, scenarioName, signInfoHashEnabled, flags);

    [PipelineTestMethod]
    [DataRow("Flight", "MicrosoftCorporation", "true", "")]
    [DataRow("Flight", "MicrosoftCorporation", "false", "")]
    [DataRow("Flight", "WhdvBioIum", "true", "")]
    [DataRow("Flight", "WhdvBioIum", "false", "")]
    [DataRow("Flight", "TrustedApp", "false", "")]
    [DataRow("Flight", "TrustedAppUnsecured", "false", "")]
    [DataRow("Flight", "TrustedAppSKExtension", "false", "")]
    [DataRow("Flight", "TrustedAppPrivileged", "false", "")]
    [DataRow("Flight", "Sbom", "false", "")]
    public void AuthenticodeSignCommand_WithDifferentFlightScenarios(
        string signingPolicyName, string scenarioName, string signInfoHashEnabled, string flags)
    => AuthenticodeSignCommand_WithDifferentScenarios(signingPolicyName, scenarioName, signInfoHashEnabled, flags);

    public void AuthenticodeSignCommand_WithDifferentScenarios(
        string signingPolicyName, string scenarioName, string signInfoHashEnabled, string flags)
    {
        Environment.SetEnvironmentVariable("OSBuildToolsRoot", TestContext!.TestRunDirectory);
        string fileToSign = Path.Combine(TestContext!.TestRunDirectory, TestAssembly);
        File.Copy($"{TestAssembly}", fileToSign, true);

        // Prepare .lst file containing paths to dll files to be signed.
        string listFile = Path.Combine(TestContext!.TestRunDirectory, "FilesToSign.lst");
        File.WriteAllText(listFile, fileToSign);

        CommandLineArgs["ScenarioName"] = scenarioName;
        CommandLineArgs["SigningPolicyName"] = signingPolicyName;
        CommandLineArgs["InputFile"] = "true";
        CommandLineArgs["Files"] = listFile;
        CommandLineArgs["SignInfoHashEnabled"] = signInfoHashEnabled;
        CommandLineArgs["SigningFeature"] = flags is not null ? flags : "";
        CommandLineArgs["SigningEsrpClientTestSignEnabled"] = "false";
        CommandLineArgs["SigningPrssEsrpClientLoadPercentage"] = "100";

        // Below options are required for 'Flight' sign by EsrpClient.exe and not used for 'Test' signing.
        CommandLineArgs["EsrpPerformanceLogPath"] = CommandLineArgs["TempDirectory"];
        CommandLineArgs["EsrpFailedLogPath"] = CommandLineArgs["TempDirectory"];

        // Write the response file
        string responseFilePath = WriteCommandLineArgsToVarsFile();

        int result = CommandLine.Execute(["authenticode", $"@{responseFilePath}"]);

        AssertMissingCerts(result);

        Environment.SetEnvironmentVariable("OSBuildToolsRoot", null);
        string errorMessage =
            $"Authenticode command failed for '{CommandLineArgs["SigningPolicyName"]}' signing with '{CommandLineArgs["ScenarioName"]}' scenario. " +
            "You may need to setup your machine with certificate installs to fix this at " +
            "..\\ES.Build.Signing.Signer\\Scripts\\ImportAuthCertificate.ps1 to import the SignCertInstaller-IntegrationTests-SSL " +
            "certificate from es-dev-staging-auth.";
        Assert.IsTrue(result == 0, errorMessage);
        Assert.IsNotNull(LogInfoMessages.FirstOrDefault(m => m.Contains($"Signer.exe {nameof(AuthenticodeSignCommand)} will return exit code '0' for files '{fileToSign}'")));
    }

    /// <summary>
    /// Test flight signing with invalid or obsolete signing types.
    /// "FlightSignBuildConfigured" would be mapped to "FlightSignAlways".
    /// "TestSignedAlways" doesn't exist in <see cref="SigningType"/> and hence SigningPolicyName value is considered.
    /// </summary>
    [PipelineTestMethod]
    [DataRow("FlightSignBuildConfigured")]
    [DataRow("TestSignedAlways")]
    public void TestAuthenticodeSigningTypeSanitization(string signingType)
    {
        string fileToSign = Path.Combine(TestContext!.TestRunDirectory, TestAssembly);
        File.Copy($"{TestAssembly}", fileToSign, true);

        CommandLineArgs["ScenarioName"] = "MicrosoftCorporation";
        CommandLineArgs["SigningPolicyName"] = "Flight";
        CommandLineArgs["Files"] = fileToSign;
        CommandLineArgs["SigningPrssEsrpClientLoadPercentage"] = "100";
        CommandLineArgs["EsrpPerformanceLogPath"] = CommandLineArgs["TempDirectory"];
        CommandLineArgs["EsrpFailedLogPath"] = CommandLineArgs["TempDirectory"];
        CommandLineArgs["SigningType"] = signingType;

        string responseFilePath = WriteCommandLineArgsToVarsFile();
        int result = CommandLine.Execute(["authenticode", $"@{responseFilePath}"]);

        AssertMissingCerts(result);
        Assert.IsTrue(result == 0);
    }

    [PipelineTestMethod]
    public void AuthenticodeFlightSign_WithAuthList()
    {
        string fileToSign = Path.Combine(TestContext!.TestRunDirectory, TestAssembly);
        File.Copy($"{TestAssembly}", fileToSign, true);

        CommandLineArgs["ScenarioName"] = "MicrosoftCorporation";
        CommandLineArgs["SigningPolicyName"] = "Flight";
        CommandLineArgs["Files"] = fileToSign;
        CommandLineArgs["SigningPrssEsrpClientAuthJson"] = "ESRPConfig.authcerts.windows_dev_flight.list";
        CommandLineArgs["SigningEsrpClientTestSignEnabled"] = "false";
        CommandLineArgs["SigningPrssEsrpClientLoadPercentage"] = "100";
        CommandLineArgs["EsrpPerformanceLogPath"] = CommandLineArgs["TempDirectory"];
        CommandLineArgs["EsrpFailedLogPath"] = CommandLineArgs["TempDirectory"];

        // Write test response file
        string responseFilePath = WriteCommandLineArgsToVarsFile();

        int result = CommandLine.Execute(["authenticode", $"@{responseFilePath}"]);

        AssertMissingCerts(result);
        Assert.IsTrue(result == 0);
    }

    /// <summary>
    /// Tests authenticode 'Test' signing with duplicate files.
    /// Creates a copy of ES.Build.Signing.Library.dll file to use as a test dll for signing.
    /// </summary>
    /// <param name="signingPolicyName">Signing mode/policy name similar to what gets passed from build config.</param>
    /// <param name="scenarioName">Sign scenario name.</param>
    [DataRow("Test", "MicrosoftCorporation")]
    [TestMethod]
    public void AuthenticodeSignCommand_WithDuplicateFiles(string signingPolicyName, string scenarioName)
    {
        string fileToSign = Path.Combine(TestContext!.TestRunDirectory, TestAssembly);
        File.Copy($"{TestAssembly}", fileToSign, true);

        // Prepare .lst file containing paths to dll files to be signed.
        string listFile = Path.Combine(TestContext!.TestRunDirectory, "FilesToSign.lst");
        string content = $"{fileToSign}\n{fileToSign.ToUpper()}";
        File.WriteAllText(listFile, content);

        CommandLineArgs["ScenarioName"] = scenarioName;
        CommandLineArgs["SigningPolicyName"] = signingPolicyName;
        CommandLineArgs["InputFile"] = "true";
        CommandLineArgs["Files"] = listFile;

        // Write the response file
        string responseFilePath = WriteCommandLineArgsToVarsFile();

        int result = CommandLine.Execute(["authenticode", $"@{responseFilePath}"]);

        AssertMissingCerts(result);

        string errorMessage = "AuthenticodeSigner::Sign files list contains duplicates";
        Assert.IsTrue(result == 0, errorMessage);
    }

    /// <summary>
    /// Tests for reading build info from %OBJECT_ROOT%\%_BUILDALT% folder when running any command.
    /// </summary>
    /// <param name="buildId"></param>
    /// <param name="bldBranchName"></param>
    /// <param name="buildOfficialBranchEnvValue"></param>
    /// <param name="expectedBranchName"></param>
    [TestMethod]
    [DataRow("12345",
        "BUILDBRANCH=rs_es_signing_test\r\n_BUILDBRANCH=rs_es_signing_test\r\n_BUILDOFFICIALBRANCH=rs_es_signing_test\r\n", "WindowsBranch", "rs_es_signing_test",
        DisplayName = $"{nameof(TestReadingBuildInfoWhenRunningAnyCommand)}_1")]
    [DataRow("12345",
        "BUILDBRANCH=rs_es_signing_test\r\n_BUILDBRANCH=rs_es_signing_test\r\n_BUILDOFFICIALBRANCH=rs_es_signing_test\r\n", "", "rs_es_signing_test",
        DisplayName = $"{nameof(TestReadingBuildInfoWhenRunningAnyCommand)}_2")]
    [DataRow("12345",
        "BUILDBRANCH=rs_es_signing_test\r\n_BUILDBRANCH=rs_es_signing_test\r\n_BUILDOFFICIALBRANCH=rs_es_signing_test\r\n", "rs_es_signing", "rs_es_signing",
        DisplayName = $"{nameof(TestReadingBuildInfoWhenRunningAnyCommand)}_3")]
    [DataRow("12345",
        "BUILDBRANCH=\r\n_BUILDBRANCH=\r\n_BUILDOFFICIALBRANCH=\r\n", "WindowsBranch", "WindowsBranch",
        DisplayName = $"{nameof(TestReadingBuildInfoWhenRunningAnyCommand)}_4")]
    [DataRow("12345",
        "BUILDBRANCH\r\n_BUILDBRANCH\r\n_BUILDOFFICIALBRANCH\r\n", "WindowsBranch", "WindowsBranch",
        DisplayName = $"{nameof(TestReadingBuildInfoWhenRunningAnyCommand)}_5")]
    [DataRow("12345", "", "WindowsBranch", "WindowsBranch", DisplayName = $"{nameof(TestReadingBuildInfoWhenRunningAnyCommand)}_6")]
    [DataRow("12345", "", "", "Unknown", DisplayName = $"{nameof(TestReadingBuildInfoWhenRunningAnyCommand)}_7")]
    [DataRow("", "", "", "Unknown", DisplayName = $"{nameof(TestReadingBuildInfoWhenRunningAnyCommand)}_8")]
    [DataRow(" ", null, "", "Unknown", DisplayName = $"{nameof(TestReadingBuildInfoWhenRunningAnyCommand)}_9")]
    public void TestReadingBuildInfoWhenRunningAnyCommand(string? buildId, string? bldBranchFileContent, string buildOfficialBranchEnvValue, string expectedBranchName)
    {
        string objRootBuildAltPath = Path.Combine(TestContext!.TestRunDirectory, CommandLineArgs["ObjectRoot"], CommandLineArgs["BuildAlt"]);
        string adoBuildIdFile = Path.Combine(objRootBuildAltPath, GenericConstants.ADOBuildIdFileName);
        string bldBranchFile = Path.Combine(objRootBuildAltPath, GenericConstants.BranchFileName);
        Directory.CreateDirectory(objRootBuildAltPath);
        File.WriteAllText(adoBuildIdFile, buildId);
        File.WriteAllText(bldBranchFile, bldBranchFileContent);

        CommandLineArgs["BuildBranch"] = string.Empty;
        CommandLineArgs.Add("BuildOfficialBranch", buildOfficialBranchEnvValue);
        string responseFilePath = WriteCommandLineArgsToVarsFile();

        CommandLine.Execute(["authenticode", "-f", "test.dll", $"@{responseFilePath}"]);
        Assert.AreEqual(buildId?.Trim(), Variables.PrimeBuildId);
        Assert.AreEqual(expectedBranchName, Variables.Branch);
    }

    /// <summary>
    /// Tests authenticode local 'Test' signing with NUGET scenario.
    /// </summary>
    [TestMethod]
    [DataRow("Test")]
    public void AuthenticodeSignCommand_WithNugetScenarioLocal(string signingPolicyName)
    => AuthenticodeSignCommand_WithNugetScenario(signingPolicyName);

    /// <summary>
    /// Tests authenticode 'Flight' signing with NUGET scenario.
    /// </summary>
    [PipelineTestMethod]
    [DataRow("Flight")]
    public void AuthenticodeSignCommand_WithNugetScenarioEsrp(string signingPolicyName)
        => AuthenticodeSignCommand_WithNugetScenario(signingPolicyName);

    public void AuthenticodeSignCommand_WithNugetScenario(string signingPolicyName)
    {
        string fileToSign = Path.Combine(TestContext!.TestRunDirectory, TestNugetPackage);
        File.Copy(@$"TestData\{TestNugetPackage}", fileToSign, true);

        // Prepare .lst file containing paths to nuget packages to be signed.
        string listFile = Path.Combine(TestContext!.TestRunDirectory, "FilesToSign.lst");
        File.WriteAllText(listFile, fileToSign);

        CommandLineArgs["ScenarioName"] = "NUGET";
        CommandLineArgs["SigningPolicyName"] = signingPolicyName;
        CommandLineArgs["InputFile"] = "true";
        CommandLineArgs["Files"] = listFile;

        // Below options are required for 'Flight' sign by EsrpClient.exe and not used for 'Test' signing.
        CommandLineArgs["EsrpPerformanceLogPath"] = CommandLineArgs["TempDirectory"];
        CommandLineArgs["EsrpFailedLogPath"] = CommandLineArgs["TempDirectory"];

        // Write the response file
        string responseFilePath = WriteCommandLineArgsToVarsFile();

        int result = CommandLine.Execute(["authenticode", $"@{responseFilePath}",]);

        AssertMissingCerts(result);

        Assert.IsTrue(result == 0, $"Authenticode command failed for '{CommandLineArgs["SigningPolicyName"]}' signing with '{CommandLineArgs["ScenarioName"]}' scenario");
    }

    /// <summary>
    /// Tests authenticode 'Flight' signing with Sbom scenario.
    /// </summary>
    [PipelineTestMethod]
    public void AuthenticodeFlightSignCommand_WithSbomScenario()
    {
        // TestContext.TestRunDirectory has spaces in path, which CoseSignTool cannot handle
        string assemblyPath = Path.GetDirectoryName(path: Assembly.GetExecutingAssembly().Location) ?? throw new FileNotFoundException("Assembly path not resolved");
        string fileToSign = Path.Combine(@$"{assemblyPath}\TestData\{TestSbomFile}");

        // Prepare .lst file containing paths to sbom files to be signed.
        string listFile = Path.Combine(TestContext!.TestRunDirectory, "FilesToSign.lst");
        File.WriteAllText(listFile, fileToSign);

        CommandLineArgs["ScenarioName"] = "Sbom";
        CommandLineArgs["SigningPolicyName"] = "Flight";
        CommandLineArgs["InputFile"] = "true";
        CommandLineArgs["Files"] = listFile;
        CommandLineArgs["DisabledScenarios"] = "Sbom"; // Making sure that even if SBOM is set as disabled scenario, we still sign the file.

        // Write the response file
        string responseFilePath = WriteCommandLineArgsToVarsFile();

        int result = CommandLine.Execute(["authenticode", $"@{responseFilePath}",]);

        AssertMissingCerts(result);

        string coseFile = Path.ChangeExtension(fileToSign, "cose");
        Assert.IsTrue(File.Exists(coseFile));
        byte[] signedBytes = File.ReadAllBytes(coseFile);
        byte[] payloadBytes = File.ReadAllBytes(fileToSign);
        CoseSign1Message msg = CoseMessage.DecodeSign1(signedBytes);

        Assert.IsTrue(CoseSign1MessageIndirectSignatureExtensions.IsIndirectSignature(msg));

        List<X509Certificate2> roots =
        [
            X509CertificateLoader.LoadCertificateFromFile(Path.Combine(assemblyPath, "TestData", TestRootCertPath))
        ];
        X509ChainTrustValidator validator = new(roots);
        CoseX509.ValidationResult coseRes = CoseHandler.Validate(signedBytes, validator, payloadBytes);
        Assert.IsTrue(coseRes.Success, coseRes.ToString(verbose: true, showCertDetails: true));
        File.Delete(coseFile);

        Assert.IsTrue(result == 0, $"Authenticode command failed for '{CommandLineArgs["SigningPolicyName"]}' signing with '{CommandLineArgs["ScenarioName"]}' scenario");
    }

    /// <summary>
    /// Tests authenticode 'Flight' signing with Sbom indirect signing scenario.
    /// </summary>
    [PipelineTestMethod]
    public void AuthenticodeFlightSignCommand_WithSbomIndirectScenario()
    {
        // TestContext.TestRunDirectory has spaces in path, which CoseSignTool cannot handle
        string assemblyPath = Path.GetDirectoryName(path: Assembly.GetExecutingAssembly().Location) ?? throw new FileNotFoundException("Assembly path not resolved");
        string fileToSign = Path.Combine(@$"{assemblyPath}\TestData\{TestSbomFile}");

        // Prepare .lst file containing paths to sbom files to be signed.
        string listFile = Path.Combine(TestContext!.TestRunDirectory, "FilesToSign.lst");
        File.WriteAllText(listFile, fileToSign);

        CommandLineArgs["ScenarioName"] = "Sbom";
        CommandLineArgs["SigningPolicyName"] = "Flight";
        CommandLineArgs["InputFile"] = "true";
        CommandLineArgs["Files"] = listFile;
        CommandLineArgs["DisabledScenarios"] = "Sbom";
        CommandLineArgs["IndirectCoseSigning"] = "true";// Making sure that even if SBOM is set as disabled scenario, we still sign the file.

        // Write the response file
        string responseFilePath = WriteCommandLineArgsToVarsFile();

        int result = CommandLine.Execute(["authenticode", $"@{responseFilePath}",]);

        AssertMissingCerts(result);

        string coseFile = Path.ChangeExtension(fileToSign, "cose");
        Assert.IsTrue(File.Exists(coseFile));
        byte[] signedBytes = File.ReadAllBytes(coseFile);
        byte[] payloadBytes = File.ReadAllBytes(fileToSign);
        CoseSign1Message msg = CoseMessage.DecodeSign1(signedBytes);

        Assert.IsTrue(CoseSign1MessageIndirectSignatureExtensions.IsIndirectSignature(msg));

        List<X509Certificate2> roots =
        [
            X509CertificateLoader.LoadCertificateFromFile(Path.Combine(assemblyPath, "TestData", TestRootCertPath))
        ];
        X509ChainTrustValidator validator = new(roots);
        CoseX509.ValidationResult coseRes = CoseHandler.Validate(signedBytes, validator, payloadBytes);
        Assert.IsTrue(coseRes.Success, coseRes.ToString(verbose: true, showCertDetails: true));
        File.Delete(coseFile);

        Assert.IsTrue(result == 0, $"Authenticode command failed for '{CommandLineArgs["SigningPolicyName"]}' signing with '{CommandLineArgs["ScenarioName"]}' scenario");
    }

    /// <summary>
    /// Tests authenticode 'Test' signing with Sbom scenario.
    /// </summary>
    [TestMethod]
    public void AuthenticodeTestSignCommand_WithSbomScenario()
    {
        // TestContext.TestRunDirectory has spaces in path, which CoseSignTool cannot handle
        string assemblyPath = Path.GetDirectoryName(path: Assembly.GetExecutingAssembly().Location) ?? throw new FileNotFoundException("Assembly path not resolved");
        string fileToSign = Path.Combine(@$"{assemblyPath}\TestData\{TestSbomFile}");

        // Prepare .lst file containing paths to sbom files to be signed.
        string listFile = Path.Combine(TestContext!.TestRunDirectory, "FilesToSign.lst");
        File.WriteAllText(listFile, fileToSign);

        CommandLineArgs["ScenarioName"] = "Sbom";
        CommandLineArgs["SigningPolicyName"] = "Test";
        CommandLineArgs["InputFile"] = "true";
        CommandLineArgs["Files"] = listFile;
        CommandLineArgs["DisabledScenarios"] = "Sbom"; // Making sure that even if SBOM is set as disabled scenario, we still sign the file.

        // Write the response file
        string responseFilePath = WriteCommandLineArgsToVarsFile();

        int result = CommandLine.Execute(["authenticode", $"@{responseFilePath}",]);

        AssertMissingCerts(result);

        string coseFile = Path.ChangeExtension(fileToSign, "cose");
        Assert.IsTrue(File.Exists(coseFile));
        byte[] signedBytes = File.ReadAllBytes(coseFile);
        byte[] payloadBytes = File.ReadAllBytes(fileToSign);
        CoseSign1Message msg = CoseMessage.DecodeSign1(signedBytes);

        List<X509Certificate2> roots =
        [
            X509CertificateLoader.LoadCertificateFromFile(Path.Combine(assemblyPath, "TestData", TestRootCertPath))
        ];
        X509ChainTrustValidator validator = new(roots, X509RevocationMode.NoCheck);
        CoseX509.ValidationResult coseRes = CoseHandler.Validate(signedBytes, validator, payloadBytes);
        Assert.IsTrue(coseRes.Success, coseRes.ToString(true, true));
        File.Delete(coseFile);

        Assert.IsTrue(result == 0, $"Authenticode command failed for '{CommandLineArgs["SigningPolicyName"]}' signing with '{CommandLineArgs["ScenarioName"]}' scenario");
    }

    /// <summary>
    /// Tests authenticode 'Test' signing with different P7 scenarios.
    /// </summary>
    [TestMethod]
    [DataRow("RevokeStlP7")]
    [DataRow("SbcpSupplementalP7")]
    [DataRow("SecureBootVarsP7")]
    public void AuthenticodeTestSignCommand_WithP7Scenario(string scenarioName)
     => AuthenticodeSignCommand_WithP7Scenario(scenarioName, "Test");

    /// <summary>
    /// Tests authenticode 'Flight' signing with different P7 scenarios.
    /// </summary>
    [PipelineTestMethod]
    [DataRow("RevokeStlP7")]
    [DataRow("SbcpSupplementalP7")]
    [DataRow("SecureBootVarsP7")]
    public void AuthenticodeFlightSignCommand_WithP7Scenario(string scenarioName)
     => AuthenticodeSignCommand_WithP7Scenario(scenarioName, "Flight");

    public void AuthenticodeSignCommand_WithP7Scenario(string scenarioName, string signingPolicyName)
    {
        // TestContext.TestRunDirectory has spaces in path
        string assemblyPath = Path.GetDirectoryName(path: Assembly.GetExecutingAssembly().Location) ?? throw new FileNotFoundException("Assembly path not resolved");
        string fileToSign = Path.Combine(@$"{assemblyPath}\TestData\{TestP7InputFile}");

        // Prepare .lst file containing paths to files to be signed.
        string listFile = Path.Combine(TestContext!.TestRunDirectory, "FilesToSign.lst");
        File.WriteAllText(listFile, fileToSign);

        CommandLineArgs["ScenarioName"] = scenarioName;
        CommandLineArgs["SigningPolicyName"] = signingPolicyName;
        CommandLineArgs["InputFile"] = "true";
        CommandLineArgs["Files"] = listFile;

        // Write the response file
        string responseFilePath = WriteCommandLineArgsToVarsFile();

        int result = CommandLine.Execute(["authenticode", $"@{responseFilePath}",]);

        AssertMissingCerts(result);

        Assert.IsTrue(result == 0, $"Authenticode command failed for '{CommandLineArgs["SigningPolicyName"]}' signing with '{CommandLineArgs["ScenarioName"]}' scenario");
    }

    /// <summary>
    /// Tests authenticode 'Test' signing with Vsix scenario.
    /// 'Test' mode is local test only:
    ///     It invokes VsixSignTool.exe which doesn't run on ADO Build Agents.
    /// </summary>
    /// <param name="signingPolicyName">Signing mode/policy name similar to what gets passed from build config.</param>
    [TestMethod]
    [DataRow("Test")]
    public void AuthenticodeSignCommand_WithVsixScenarioLocal(string signingPolicyName)
        => AuthenticodeSignCommand_WithVsixScenario(signingPolicyName);

    /// <summary>
    /// Tests authenticode 'Flight' signing with Vsix scenario.
    /// </summary>
    /// <param name="signingPolicyName">Signing mode/policy name similar to what gets passed from build config.</param>
    [PipelineTestMethod]
    [DataRow("Flight")]
    public void AuthenticodeSignCommand_WithVsixScenarioEsrp(string signingPolicyName)
        => AuthenticodeSignCommand_WithVsixScenario(signingPolicyName);

    /// <summary>
    /// Tests authenticode 'Test' and 'Flight' signing with Vsix scenario.
    /// 'Test' mode is local test only:
    ///     It invokes VsixSignTool.exe which doesn't run on ADO Build Agents.
    /// </summary>
    /// <param name="signingPolicyName">Signing mode/policy name similar to what gets passed from build config.</param>
    [TestMethod]
    [DataRow("Test")]
    public void AuthenticodeSignCommand_WithVsixScenario(string signingPolicyName)
    {
        if (signingPolicyName.Equals("Test", StringComparison.OrdinalIgnoreCase) &&
            string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("AGENT_NAME")) is false)
        {
            Assert.Inconclusive("Local Test Only: 'Test' sign invokes VsixSignTool.exe which doesn't run on ADO Build Agents.");
            return;
        }

        string fileToSign = Path.Combine(TestContext!.TestRunDirectory, TestVsixFile);
        File.Copy(@$"TestData\{TestVsixFile}", fileToSign, true);

        // Prepare .lst file containing paths to vsix files to be signed.
        string listFile = Path.Combine(TestContext!.TestRunDirectory, "FilesToSign.lst");
        File.WriteAllText(listFile, fileToSign);

        CommandLineArgs["ScenarioName"] = "OpcVsix";
        CommandLineArgs["SigningPolicyName"] = signingPolicyName;
        CommandLineArgs["InputFile"] = "true";
        CommandLineArgs["Files"] = listFile;

        // Below options are required for 'Flight' sign by EsrpClient.exe and not used for 'Test' signing.
        CommandLineArgs["EsrpPerformanceLogPath"] = CommandLineArgs["TempDirectory"];
        CommandLineArgs["EsrpFailedLogPath"] = CommandLineArgs["TempDirectory"];

        // Write the response file
        string responseFilePath = WriteCommandLineArgsToVarsFile();

        int result = CommandLine.Execute(["authenticode", $"@{responseFilePath}",]);

        AssertMissingCerts(result);

        Assert.IsTrue(result == 0, $"Authenticode command failed for '{CommandLineArgs["SigningPolicyName"]}' signing with '{CommandLineArgs["ScenarioName"]}' scenario");
    }

    [TestMethod]
    [DataRow("Test")]
    // [DataRow("Flight")]
    [DeploymentItem("TestData\\TestScript.ps1")]
    public void AuthenticodeScriptSignCommandTest(string signingPolicyName)
    {
        string fileToSign = Path.Combine(TestContext!.TestRunDirectory, "TestScript.ps1");
        File.Copy($"TestData\\TestScript.ps1", fileToSign, true);

        string authenticatedAttributesFile = Path.Combine(TestContext!.TestRunDirectory, "authenticatedAttributes.txt");
        File.WriteAllText(authenticatedAttributesFile, "\"1.2.84.0.11.35.49.1.9.1\"=\"scoobydoo@yahoo.com\"");

        // Prepare .lst file containing paths to script files to be signed.
        string listFile = Path.Combine(TestContext!.TestRunDirectory, "FilesToSign.lst");
        File.WriteAllText(listFile, fileToSign);

        DateTime currentTime = DateTime.Now;

        CommandLineArgs["ScenarioName"] = "MicrosoftCorporation";
        CommandLineArgs["InputFile"] = "true";
        CommandLineArgs["Files"] = listFile;
        CommandLineArgs["SigningPolicyName"] = signingPolicyName;

        // Write the response file
        string responseFilePath = WriteCommandLineArgsToVarsFile();

        int result = CommandLine.Execute(
        [
            "authenticodescriptsign",
            "/InternalName=Internal name of script_1",
            "/FileVersion=v1.0",
            "/FileDescription=Sample script 1",
            "/Product=Microsoft",
            "/ProductVersion=1.0",
            "/OriginalFilename=Internal name of script_1",
            $"/PublishTime={currentTime}",
            $"/AuthenticatedAttributesFile={authenticatedAttributesFile}",
            $"@{responseFilePath}"
        ]);

        AssertMissingCerts(result);

        Dictionary<string, string> expectedAuthenticatedAttributes = new()
        {
            { "InternalName", "Internal name of script_1" },
            { "FileVersion", "v1.0" },
            { "FileDescription", "Sample script 1" },
            { "Product", "Microsoft" },
            { "ProductVersion", "1.0" },
            { "OriginalFilename", "Internal name of script_1" },
            { "PublishTime", currentTime.ToString() }
        };

        bool verifySignatureOnly = true;

        Assert.IsTrue(VerifyScriptSignature(fileToSign, expectedAuthenticatedAttributes, verifySignatureOnly) == true, $"Authenticated attributes of the signed file(s) {listFile} do not match with the passed Authenticated attributes.");

        Assert.IsTrue(result == 0, $"AuthenticodeScriptSign command failed for '{CommandLineArgs["SigningPolicyName"]}' signing with '{CommandLineArgs["ScenarioName"]}' scenario");
    }

    private bool VerifyScriptSignature(string fileToSign, Dictionary<string, string> expectedAuthenticatedAttributes, bool verifySignatureOnly)
    {
        // Read the signature of the signed script file.
        SignedCms signedCms = DigitalSignatureVerifier.ReadScriptSignature(fileToSign, verifySignatureOnly);

        // Read the authenticated attributes from the signature of the signed script file.
        Dictionary<string, string> extractedAuthenticatedAttributes = DigitalSignatureVerifier.ExtractAuthenticatedAttributes(signedCms);

        // Compare extracted and expected authenticated attributes.
        foreach (var expectedAttribute in expectedAuthenticatedAttributes)
        {
            if (extractedAuthenticatedAttributes.TryGetValue(OIDMap[expectedAttribute.Key], out string actualValue))
            {
                if (actualValue != expectedAttribute.Value)
                {
                    return false;
                }
            }
            else
            {
                return false;
            }
        }
        return true;
    }

    /// <summary>
    /// Test authenticode sign command with protected scenario containing FileAllowList.
    /// If a file is not found in the FileAllowList for TestSignOnly signing, the command should not fail
    /// and fails for other signing types.
    /// There are dirs in OS src which invoke signer with protected scenarios with FileAllowList and TestSignOnly, where the files being signed are not
    /// in the FileAllowList since they are used for tests.
    /// This test protects against the behavioral change of converting allow verification failure from info to error for TestSignOnly,
    /// which would lead to build failures, and that we would need OS src adaptation first before making this behavior change.
    /// </summary>
    /// <param name="signingPolicyName">Signing policy name</param>
    /// <param name="scenarioName">Sign scenario</param>
    /// <param name="expectedResult">Expected command execution result</param>
    [TestMethod]
    [DataRow("Test", "WindowsProtectedProcessLight", OptionsParser.ExitCode_Success)]
    [DataRow("Flight", "WindowsProtectedProcessLight", ErrorCodes.AuthenticodeSignError)]
    public void AuthenticodeSignCommand_WithAllowListScenario(string signingPolicyName, string scenarioName, int expectedResult)
    {
        string fileToSign = Path.Combine(TestContext!.TestRunDirectory, TestAssembly);
        File.Copy($"{TestAssembly}", fileToSign, true);

        string fileAllowListDir = Path.Combine(Environment.CurrentDirectory, "TestData", "FileAllowList");
        CommandLineArgs.Add("FileAllowListPaths", Path.Combine(fileAllowListDir, "WpplSha2.xml"));
        CommandLineArgs.Add("SigningFileAllowListDir", fileAllowListDir);
        CommandLineArgs["ScenarioName"] = scenarioName;
        CommandLineArgs["SigningPolicyName"] = signingPolicyName;
        CommandLineArgs["Files"] = fileToSign;

        string responseFilePath = WriteCommandLineArgsToVarsFile();
        int result = CommandLine.Execute(["authenticode", $"@{responseFilePath}"]);

        AssertMissingCerts(result);
        Assert.AreEqual(expectedResult, result, $"Failed for {signingPolicyName} signing with {scenarioName} scenario with FileAllowList");
    }

    /// <summary>
    /// Tests the CabResign signer verb, it signs a specified cab file
    /// </summary>
    [DataRow("")]
    [DataRow("SequentialSigning")]
    [TestMethod]
    public void CabResign_Tests(string flags)
    {
        CommandLineArgs["Destination"] = $"{TestContext!.TestRunDirectory}";
        CommandLineArgs["PkgSignToolPath"] = Path.Combine("TestData", "OemCommands", "PkgSignTool", "PkgSignTool.exe");
        CommandLineArgs["OemCabs"] = $"{Path.Combine("TestData", "OemCommands", "CabFile", "test1.cab")},{Path.Combine("TestData", "OemCommands", "CabFile", "test2.cab")}";
        CommandLineArgs["SigningFeature"] = flags is not null ? flags : "";
        // Write the response file
        string responseFilePath = WriteCommandLineArgsToVarsFile();

        int result = CommandLine.Execute(
        [
            "CabResign",
            $"@{responseFilePath}",
        ]);

        AssertMissingCerts(result);

        Assert.IsTrue(result == 0, "An error occurred during CabResign command test execution");

        bool signedFileExist = File.Exists(Path.Combine(TestContext!.TestRunDirectory, "test1.cab"));
        Assert.IsTrue(signedFileExist);

        signedFileExist = File.Exists(Path.Combine(TestContext!.TestRunDirectory, "test2.cab"));
        Assert.IsTrue(signedFileExist);
    }

    /// <summary>
    /// Test OemCabResign command by reading thumbprint from certificate store instead of from thumbprint file cache.
    /// </summary>
    [TestMethod]
    public void OemCabResignCommand_ReadThumbprintFromCertStore()
    {
        CommandLineArgs["Destination"] = $"{TestContext!.TestRunDirectory}";
        CommandLineArgs["PkgSignToolPath"] = Path.Combine("TestData", "OemCommands", "PkgSignTool", "PkgSignTool.exe");
        CommandLineArgs["OemCabs"] = $"{Path.Combine("TestData", "OemCommands", "CabFile", "test1.cab")},{Path.Combine("TestData", "OemCommands", "CabFile", "test2.cab")}";
        string responseFilePath = WriteCommandLineArgsToVarsFile();

        // Pass ThumbprintsFolderPath as empty so that the logic falls to read thumbprint from certificate store.
        string[] command = ["CabResign", "/ThumbprintsFolderPath=", $"@{responseFilePath}"];
        int result = CommandLine.Execute(command);

        Assert.IsTrue(result == OptionsParser.ExitCode_Success, TestUtilities.GetAssertFailedTestConsoleMessage(command, result, OptionsParser.ExitCode_Success));
    }

    /// <summary>
    /// Tests the InfResign signer verb, it signs a specified inf file
    /// </summary>
    [DataRow("")]
    [DataRow("SequentialSigning")]
    [TestMethod]
    public void InfResign_Tests(string flags)
    {
        CommandLineArgs["OemInfsPath"] = Path.Combine("TestData", "OemCommands", "InfFile");
        CommandLineArgs["Destination"] = $"{TestContext!.TestRunDirectory}";
        CommandLineArgs["FileExceptions"] = null;
        CommandLineArgs["SigningFeature"] = flags is not null ? flags : "";

        // Write the response file
        string responseFilePath = WriteCommandLineArgsToVarsFile();

        int result = CommandLine.Execute(
        [
            "InfResign",
            $"@{responseFilePath}",
        ]);

        AssertMissingCerts(result);

        Assert.AreEqual(0, result, "An error occurred during InfResign command test execution");

        bool signedFileExist = File.Exists(Path.Combine(Directory.GetCurrentDirectory(), "Test1", "qcusbfn850.inf"));
        Assert.IsTrue(signedFileExist);

        signedFileExist = File.Exists(Path.Combine(Directory.GetCurrentDirectory(), "Test2", "qcabd850.inf"));
        Assert.IsTrue(signedFileExist);
    }

    /// <summary>
    /// Generates .signinfo file for the input files to be signed through authenticode for ex.
    /// </summary>
    //[TestMethod]
    public void SignInfoGenSign_Test()
    {
        File.WriteAllText(@$"{TestContext!.TestRunDirectory}\\FilesToSign.lst", $"{TestContext!.TestRunDirectory}\\ES.Build.Signing.Library.dll");
        string fileToSignDestination = Path.Combine(TestContext!.TestRunDirectory, "ES.Build.Signing.Library.dll");
        File.Copy("ES.Build.Signing.Library.dll", fileToSignDestination, true);

        CommandLineArgs["Files"] = $"{TestContext!.TestRunDirectory}\\FilesToSign.lst";
        CommandLineArgs["InputFile"] = "true";
        CommandLineArgs["BinaryId"] = "3w4534";

        string responseFilePath = WriteCommandLineArgsToVarsFile();

        int result = CommandLine.Execute(
        [
            "signinfogen",
            $"@{responseFilePath}",
        ]);

        Assert.IsTrue(result == 0, "An error occurred during SignInfoGenSign_Test command test execution");
    }

    /// <summary>
    /// Test to validate successful command parsing even when the an associated C# property is not defined in the command class for the option.
    /// </summary>
    [TestMethod]
    public void TestParseCommandWithUnknownArguments_DoesNotThrowFatalError()
    {
        const string UnknownOption1 = "/UnknownOption_1";
        const string UnknownOption2 = "/UnknownOption_2";
        Action<TestCommandForUnknownOptionsWithTelemetry, string[]> assertValues =
        (testCommand, unknownOptions) =>
        {
            Assert.IsNotNull(unknownOptions);
            Assert.AreEqual(2, unknownOptions.Length);
            Assert.AreEqual(UnknownOption1, unknownOptions[0]);
            Assert.AreEqual(UnknownOption2, unknownOptions[1]);

            Assert.IsTrue(TelemetrySummary.KVPCollection.ContainsKey(LogConstants.UnknownOptionsTelemetryKey));
            Assert.AreEqual(
                $"{UnknownOption1}, {UnknownOption2}",
                TelemetrySummary.KVPCollection[LogConstants.UnknownOptionsTelemetryKey]);

            Assert.AreEqual("buildtools", testCommand.OSBuildToolsRoot);
            Assert.AreEqual("razzletools", testCommand.RazzleToolPath);
            Assert.AreEqual("obj", testCommand.ObjectRoot);
            Assert.AreEqual("src", testCommand.SourceRoot);
        };

        int returnCode = TestCommandForUnknownOptionsWithTelemetry.Test(
            [
                $"{UnknownOption1}=5",
                "/OSBuildToolsRoot", "buildtools",
                "/BuildArch", "amd64",
                "/BuildType", "fre",
                "/RazzleToolPath", "razzletools",
                "/ObjectRoot", "obj",
                $"{UnknownOption2}=",
                "/SourceRoot", "src",
                "/OSBuildBranchConfig", "config",
                "/RazzleDataPath", "data",
                "/NTTree", "bin"
            ], assertValues);
        Assert.AreEqual(OptionsParser.ExitCode_Success, returnCode);
    }

    [TestMethod]
    public void TestParseCommandWithoutUnknownArguments()
    {
        Action<TestCommandForUnknownOptionsWithTelemetry, string[]> assertValues =
        (testCommand, unknownOptions) =>
        {
            Assert.IsNotNull(unknownOptions);
            Assert.AreEqual(0, unknownOptions.Length);
            Assert.AreEqual("buildtools", testCommand.OSBuildToolsRoot);
            Assert.AreEqual("razzletools", testCommand.RazzleToolPath);
            Assert.AreEqual("obj", testCommand.ObjectRoot);
            Assert.AreEqual("src", testCommand.SourceRoot);
            Assert.AreEqual(1, testCommand.SigningFeature.Count());
            Assert.AreEqual("SequentialSigning", testCommand.SigningFeature[0]);
        };

        int returnCode = TestCommandForUnknownOptionsWithTelemetry.Test(
            [
                "/OSBuildToolsRoot", "buildtools",
                "/RazzleToolPath", "razzletools",
                "/ObjectRoot", "obj",
                "/BuildArch", "amd64",
                "/BuildType", "fre",
                "/SigningFeature", "SequentialSigning",
                "/SourceRoot", "src",
                "/OSBuildBranchConfig", "config",
                "/RazzleDataPath", "data",
                "/NTTree", "bin"
            ], assertValues);
        Assert.AreEqual(OptionsParser.ExitCode_Success, returnCode);
    }

    [TestMethod]
    public void VerifyExternalTools()
    {
        VerifyFileExists(Variables.SignToolPath);
        VerifyFileExists(Variables.VsixSignToolPath);
        VerifyFileExists(Variables.EsrpClientPath);
        VerifyFileExists(Variables.CoseSignExePath);
    }

    [TestMethod]
    public void ScanCommandDoesNotScanWhenScanningEnabledIsFalse()
    {
        File.WriteAllText(@$"{TestContext!.TestRunDirectory}\\FilesToSign.lst", $"{TestContext!.TestRunDirectory}\\ES.Build.Signing.Library.dll");
        string fileToScanDestination = Path.Combine(TestContext!.TestRunDirectory, "ES.Build.Signing.Library.dll");
        File.Copy("ES.Build.Signing.Library.dll", fileToScanDestination, true);

        CommandLineArgs["Files"] = $"{TestContext!.TestRunDirectory}\\FilesToSign.lst";
        CommandLineArgs["InputFile"] = "true";
        CommandLineArgs["EsrpScanningEnabled"] = "false";

        string responseFilePath = WriteCommandLineArgsToVarsFile();

        int returnCode = CommandLine.Execute(
        [
            "scan",
            $"@{responseFilePath}",
        ]);

        Assert.AreEqual(OptionsParser.ExitCode_Success, returnCode);
    }

    [PipelineTestMethod]
    [DeploymentItem("TestData\\EICAR.txt")]
    [DeploymentItem("TestData\\PolicyScanOnly.json")]
    public void ScanCommandReturnsCorrectErrorWhenEsrpScanReturnsFalse()
    {
        File.WriteAllText(@$"{TestContext!.TestRunDirectory}\\FilesToSign.lst", $"{TestContext!.TestRunDirectory}\\EICAR.txt");
        string fileToScanDestination = Path.Combine(TestContext!.TestRunDirectory, "EICAR.txt");
        // Read all lines from file
        string lines = File.ReadAllText("EICAR.txt");

        // Join all lines into a single string
        string cleanedContent = lines.Replace(" ", "");
        File.WriteAllText(fileToScanDestination, cleanedContent);

        CommandLineArgs["Files"] = $"{TestContext!.TestRunDirectory}\\FilesToSign.lst";
        CommandLineArgs["InputFile"] = "true";
        CommandLineArgs["EsrpScanningEnabled"] = "true";
        CommandLineArgs["EsrpScanningBlockEnabled"] = "true";
        CommandLineArgs["EsrpClientScanPolicyFile"] = "PolicyScanOnly.json";
        CommandLineArgs["SigningPolicyName"] = "production";

        string responseFilePath = WriteCommandLineArgsToVarsFile();

        int returnCode = CommandLine.Execute(
        [
            "scan",
            $"@{responseFilePath}"
        ]);

        Assert.AreEqual((int)ErrorCodes.ESRPScanFailedDoNotRetry, returnCode);
    }

    [TestMethod]
    [DataRow("TestSignOnly")]
    [DataRow("FlightSignAlways")]
    [DataRow("FlightSignBuildConfigured")]
    public void ScanCommandReturnsDefaultWhenSigningTypeNotReleaseSignAlways(string signingType)
    {
        File.WriteAllText(@$"{TestContext!.TestRunDirectory}\\FilesToSign.lst", $"{TestContext!.TestRunDirectory}\\ES.Build.Signing.Library.dll");
        string fileToScanDestination = Path.Combine(TestContext!.TestRunDirectory, "ES.Build.Signing.Library.dll");
        File.Copy("ES.Build.Signing.Library.dll", fileToScanDestination, true);

        CommandLineArgs["Files"] = $"{TestContext!.TestRunDirectory}\\FilesToSign.lst";
        CommandLineArgs["InputFile"] = "true";
        CommandLineArgs["EsrpScanningEnabled"] = "true";
        CommandLineArgs["SigningType"] = signingType;

        string responseFilePath = WriteCommandLineArgsToVarsFile();

        int returnCode = CommandLine.Execute(
        [
            "scan",
            $"@{responseFilePath}"
        ]);

        Assert.AreEqual(OptionsParser.ExitCode_Success, returnCode);
    }

    [TestMethod]
    [DataRow("test")]
    [DataRow("flight")]
    public void ScanCommandReturnsDefaultWhenSigningPolicyNotReleaseSignAlways(string signingPolicyName)
    {
        File.WriteAllText(@$"{TestContext!.TestRunDirectory}\\FilesToSign.lst", $"{TestContext!.TestRunDirectory}\\ES.Build.Signing.Library.dll");
        string fileToScanDestination = Path.Combine(TestContext!.TestRunDirectory, "ES.Build.Signing.Library.dll");
        File.Copy("ES.Build.Signing.Library.dll", fileToScanDestination, true);

        CommandLineArgs["Files"] = $"{TestContext!.TestRunDirectory}\\FilesToSign.lst";
        CommandLineArgs["InputFile"] = "true";
        CommandLineArgs["EsrpScanningEnabled"] = "true";
        CommandLineArgs["SigningPolicyName"] = signingPolicyName;

        string responseFilePath = WriteCommandLineArgsToVarsFile();

        int returnCode = CommandLine.Execute(
        [
            "scan",
            $"@{responseFilePath}"
        ]);

        Assert.AreEqual(OptionsParser.ExitCode_Success, returnCode);
    }

    [PipelineTestMethod]
    [DeploymentItem("TestData\\PolicyScanOnly.json")]
    public void ScanCommandReturnsSuccessWhenEsrpScanReturnsTrue()
    {
        File.WriteAllText(@$"{TestContext!.TestRunDirectory}\\FilesToSign.lst", $"{TestContext!.TestRunDirectory}\\ES.Build.Signing.Library.dll");
        string fileToScanDestination = Path.Combine(TestContext!.TestRunDirectory, "ES.Build.Signing.Library.dll");
        File.Copy("ES.Build.Signing.Library.dll", fileToScanDestination, true);

        CommandLineArgs["Files"] = $"{TestContext!.TestRunDirectory}\\FilesToSign.lst";
        CommandLineArgs["InputFile"] = "true";
        CommandLineArgs["EsrpScanningEnabled"] = "true";
        CommandLineArgs["EsrpScanningBlockEnabled"] = "true";
        CommandLineArgs["EsrpClientScanPolicyFile"] = "PolicyScanOnly.json";
        CommandLineArgs["SigningPolicyName"] = "production";

        string responseFilePath = WriteCommandLineArgsToVarsFile();

        int returnCode = CommandLine.Execute(
        [
            "scan",
            $"@{responseFilePath}"
        ]);

        Assert.AreEqual(OptionsParser.ExitCode_Success, returnCode);
    }

    private void AssertMissingCerts(int result)
    {
        if (result != OptionsParser.ExitCode_Success)
        {
            foreach (string errorMessage in LogErrorMessages)
            {
                if (errorMessage.ContainsIgnoreCase("Unable to find certificate"))
                {
                    Assert.Fail("Required certificate missing, go to ES.Build.Signing.Signer/Docs/ES.Build.Signing/Onboarding/Start Here.md for cert installation steps");
                }
            }
        }
    }

    /// <summary>
    /// Test methods to check ESRP Test signing for different scenarios
    /// SigningPrssEsrpClientLoadPercentage = 100 is required for full redirection to ESRP
    /// esrpclient_digest_policy is used for test signing with new key codes
    /// For local testing keep VPN connected. It is required for calls esrpclient.exe makes internally
    /// </summary>
    /// <param name="scenarioName"></param>
    [PipelineTestMethod]
    [DataRow("HalExtension")]
    [DataRow("MicrosoftCorporation")]
    [DataRow("WHDVWindowsKitsSha2")]
    [DataRow("WindowsKitsPublisherSha2")]
    [DataRow("AppStoreSha2")]
    [DataRow("WindowsThirdPartyApplicationComponent")]
    [DataRow("WindowsSystemComponentSoCPartnerPagehash")]
    [DataRow("TCBProtectedProcess")]
    [DataRow("AntiMalwareProtectedProcessLight")]
    [DataRow("Sbom")]
    public void AuthenticodeSignCommand_TestSigning_ESRP_Scenario(string scenarioName)
    {
        Environment.SetEnvironmentVariable("OSBuildToolsRoot", TestContext!.TestRunDirectory);

        string fileToSign = Path.Combine(TestContext!.TestRunDirectory, TestAssembly);
        File.Copy($"{TestAssembly}", fileToSign, true);

        string listFile = Path.Combine(TestContext!.TestRunDirectory, "FilesToSign.lst");
        File.WriteAllText(listFile, fileToSign);

        CommandLineArgs["ScenarioName"] = scenarioName;
        CommandLineArgs["SigningPolicyName"] = "Test";
        CommandLineArgs["InputFile"] = "true";
        CommandLineArgs["Files"] = listFile;
        CommandLineArgs["EsrpDefaultConfig"] = "ESRPConfig";
        CommandLineArgs["SigningPolicyFile"] = "Policy.esrpclient_dev_policy.xml";
        CommandLineArgs["EsrpPerformanceLogPath"] = CommandLineArgs["TempDirectory"];
        CommandLineArgs["EsrpFailedLogPath"] = CommandLineArgs["TempDirectory"];
        CommandLineArgs["SigningEsrpClientTestSignEnabled"] = "true";
        CommandLineArgs["SigningPrssEsrpClientLoadPercentage"] = "100";

        string responseFilePath = WriteCommandLineArgsToVarsFile();

        int result = CommandLine.Execute(["authenticode", $"@{responseFilePath}"]);

        AssertMissingCerts(result);

        Assert.IsTrue(result == 0, "Exception occurred in AuthenticodeSignCommand_TestSigning_ESRP");
        Environment.SetEnvironmentVariable("%OSBuildToolsRoot%", null);
    }

    /// <summary>
    /// Test methods to ensure errors and logs from EsrpGatewayWrapper are reported to signer
    /// in a way that is helpful for investigations. This particular error would occur if an ESRP APP ID is
    /// attempting to sign with a CP code that is not onboarded.
    /// </summary>
/* WE CANNOT VERIFY THIS AS ESRP GETS ALERTS WHEN WE FAIL LIVE DATA
    [PipelineTestMethod]
    public void EsrpCoseSign_UnauthorizedCopsTest()
    {
        Environment.SetEnvironmentVariable("OSBuildToolsRoot", TestContext!.TestRunDirectory);
        string fileToSign = Path.Combine(TestContext!.TestRunDirectory, TestAssembly);
        File.Copy($"{TestAssembly}", fileToSign, true);

        // Prepare .lst file containing paths to dll files to be signed.
        string listFile = Path.Combine(TestContext!.TestRunDirectory, "FilesToSign.lst");
        File.WriteAllText(listFile, fileToSign);

        // This will attempt to sign with an unauthorized cops 
        string badPolicyPath = "TestData\\sbom_only_policy.xml";
        string failedLogs = Path.Combine(TestContext!.TestRunDirectory, "failedLogs");
        if (Directory.Exists(failedLogs))
        {
            Directory.Delete(failedLogs, true);
        }

        CommandLineArgs["ScenarioName"] = "sbom";
        CommandLineArgs["InputFile"] = "true";
        CommandLineArgs["Files"] = listFile;
        CommandLineArgs["SigningPolicyName"] = "Test";
        CommandLineArgs["SigningEsrpConfigDir"] = TestContext!.TestRunDirectory;
        CommandLineArgs["SigningPolicyFile"] = badPolicyPath;
        CommandLineArgs["SigningEsrpClientTestSignEnabled"] = "true";
        CommandLineArgs["SigningPrssEsrpClientLoadPercentage"] = "100";

        // Below options are required for 'Flight' sign by EsrpClient.exe and not used for 'Test' signing.
        CommandLineArgs["EsrpPerformanceLogPath"] = CommandLineArgs["TempDirectory"];
        CommandLineArgs["EsrpFailedLogPath"] = failedLogs;

        // Write the response file
        string responseFilePath = WriteCommandLineArgsToVarsFile();

        int result = CommandLine.Execute(["authenticode", $"@{responseFilePath}"]);

        Environment.SetEnvironmentVariable("OSBuildToolsRoot", null);

        string failLog = Directory.GetFiles(failedLogs).FirstOrDefault(f => !f.Contains("cert", StringComparison.CurrentCultureIgnoreCase));
        string failText = File.ReadAllText(failLog);
        Assert.IsTrue(failText.Contains("Failed to discover certificates from ESRP for key code: CP-469451"));

        // should fail with an authenticode sign error code
        Assert.IsTrue(result == 1022);
    }
*/

    /// <summary>
    /// Test methods to ensure errors and logs from EsrpGatewayWrapper are reported to signer
    /// in a way that is helpful for investigations. This particular error would occur if the certificates
    /// specified in the ESRP auth json are not found in the specified cert store
    /// </summary>
    [TestMethod]
    public void EsrpCoseSign_CertsNotFoundTest()
    {
        Environment.SetEnvironmentVariable("OSBuildToolsRoot", TestContext!.TestRunDirectory);
        string fileToSign = Path.Combine(TestContext!.TestRunDirectory, TestAssembly);
        File.Copy($"{TestAssembly}", fileToSign, true);

        // Prepare .lst file containing paths to dll files to be signed.
        string listFile = Path.Combine(TestContext!.TestRunDirectory, "FilesToSign.lst");
        File.WriteAllText(listFile, fileToSign);

        // This will attempt to sign with an unauthorized cops 
        string unauthorizedAuthJson = "TestData\\authwinxbld.json";
        string failedLogs = Path.Combine(TestContext!.TestRunDirectory, "failedLogs");
        if (Directory.Exists(failedLogs))
        {
            Directory.Delete(failedLogs, true);
        }

        CommandLineArgs["ScenarioName"] = "sbom";
        CommandLineArgs["InputFile"] = "true";
        CommandLineArgs["Files"] = listFile;
        CommandLineArgs["SigningPolicyName"] = "Test";
        CommandLineArgs["SigningEsrpConfigDir"] = TestContext!.TestRunDirectory;
        CommandLineArgs["SigningPolicyFile"] = "Policy.esrpclient_dev_policy.xml";
        CommandLineArgs["SigningPrssEsrpClientAuthJson"] = unauthorizedAuthJson;
        CommandLineArgs["SigningEsrpClientTestSignEnabled"] = "true";
        CommandLineArgs["SigningPrssEsrpClientLoadPercentage"] = "100";

        // Below options are required for 'Flight' sign by EsrpClient.exe and not used for 'Test' signing.
        CommandLineArgs["EsrpPerformanceLogPath"] = CommandLineArgs["TempDirectory"];
        CommandLineArgs["EsrpFailedLogPath"] = failedLogs;

        // Write the response file
        string responseFilePath = WriteCommandLineArgsToVarsFile();

        int result = CommandLine.Execute(["authenticode", $"@{responseFilePath}"]);

        Environment.SetEnvironmentVariable("OSBuildToolsRoot", null);

        string failLog = Directory.GetFiles(failedLogs).FirstOrDefault(f => !f.Contains("cert", StringComparison.CurrentCultureIgnoreCase));
        string failText = File.ReadAllText(failLog);
        Assert.IsTrue(failText.Contains("Valid certificate with subject name 'CN=7b10eb24-e098-4b3b-8d6d-d055118c14d6.microsoft.com' not found in cert store 'My' in 'CurrentUser'."));

        // should fail with an authenticode sign error code
        Assert.IsTrue(result == 1022);
    }

    /// <summary>
    /// Test ESRP COSE signing against a media-creation style auth config
    /// </summary>
    [PipelineTestMethod]
    public void EsrpCoseSign_MediaAuthConfig()
    {
        Environment.SetEnvironmentVariable("OSBuildToolsRoot", TestContext!.TestRunDirectory);
        string fileToSign = Path.Combine(TestContext!.TestRunDirectory, TestAssembly);
        File.Copy($"{TestAssembly}", fileToSign, true);

        // Prepare .lst file containing paths to dll files to be signed.
        string listFile = Path.Combine(TestContext!.TestRunDirectory, "FilesToSign.lst");
        File.WriteAllText(listFile, fileToSign);

        // This will attempt to sign with an unauthorized cops 
        string unauthorizedAuthJson = "TestData\\auth-mc.json";
        string failedLogs = Path.Combine(TestContext!.TestRunDirectory, "failedLogs");
        if (Directory.Exists(failedLogs))
        {
            Directory.Delete(failedLogs, true);
        }

        CommandLineArgs["ScenarioName"] = "sbom";
        CommandLineArgs["InputFile"] = "true";
        CommandLineArgs["Files"] = listFile;
        CommandLineArgs["SigningPolicyName"] = "Test";
        CommandLineArgs["SigningEsrpConfigDir"] = TestContext!.TestRunDirectory;
        CommandLineArgs["SigningPolicyFile"] = "Policy.esrpclient_dev_policy.xml";
        CommandLineArgs["SigningPrssEsrpClientAuthJson"] = unauthorizedAuthJson;
        CommandLineArgs["SigningEsrpClientTestSignEnabled"] = "true";
        CommandLineArgs["SigningPrssEsrpClientLoadPercentage"] = "100";

        // Below options are required for 'Flight' sign by EsrpClient.exe and not used for 'Test' signing.
        CommandLineArgs["EsrpPerformanceLogPath"] = CommandLineArgs["TempDirectory"];
        CommandLineArgs["EsrpFailedLogPath"] = failedLogs;

        // Write the response file
        string responseFilePath = WriteCommandLineArgsToVarsFile();

        int result = CommandLine.Execute(["authenticode", $"@{responseFilePath}",]);

        AssertMissingCerts(result);

        string coseFile = Path.ChangeExtension(fileToSign, "cose");
        Assert.IsTrue(File.Exists(coseFile));
        byte[] signedBytes = File.ReadAllBytes(coseFile);
        byte[] payloadBytes = File.ReadAllBytes(fileToSign);
        CoseSign1Message msg = CoseMessage.DecodeSign1(signedBytes);

        Assert.IsTrue(CoseSign1MessageIndirectSignatureExtensions.IsIndirectSignature(msg));
        File.Delete(coseFile);

        Assert.IsTrue(result == 0, $"Authenticode command failed for '{CommandLineArgs["SigningPolicyName"]}' signing with '{CommandLineArgs["ScenarioName"]}' scenario");
    }

    /// <summary>
    /// Test method to test ESRP Test signing with EKU/Algorithm/Hash type combination passed
    /// and do not pass scenario names
    /// SigningPrssEsrpClientLoadPercentage = 100 is required for full redirection to ESRP
    /// esrpclient_digest_policy is used for test signing with new key codes
    /// For local testing keep VPN connected. It is required for calls esrpclient.exe makes internally
    /// </summary>
    /// <param name="EkuType"></param>
    /// <param name="AlgorithmType"></param>
    /// <param name="HashType"></param>
    [PipelineTestMethod]
    [DataRow("Whdv", "Sha2", "File")]
    [DataRow("Whdv", "Sha2", "Page")]
    public void AuthenticodeSignCommand_TestSigning_ESRP_EKUCombination(string EkuType, string AlgorithmType, string HashType)
    {
        Environment.SetEnvironmentVariable("OSBuildToolsRoot", TestContext!.TestRunDirectory);

        string fileToSign = Path.Combine(TestContext!.TestRunDirectory, TestAssembly);
        File.Copy($"{TestAssembly}", fileToSign, true);

        string listFile = Path.Combine(TestContext!.TestRunDirectory, "FilesToSign.lst");
        File.WriteAllText(listFile, fileToSign);

        CommandLineArgs["EkuType"] = EkuType;
        CommandLineArgs["AlgorithmType"] = AlgorithmType;
        CommandLineArgs["HashType"] = HashType;
        CommandLineArgs["SigningEsrpClientTestSignEnabled"] = "true";
        CommandLineArgs["SigningPrssEsrpClientLoadPercentage"] = "100";
        CommandLineArgs["SigningPolicyName"] = "Test";
        CommandLineArgs["InputFile"] = "true";
        CommandLineArgs["Files"] = listFile;

        CommandLineArgs["EsrpDefaultConfig"] = "ESRPConfig";
        CommandLineArgs["SigningPolicyFile"] = "Policy.esrpclient_digest_policy.xml";
        CommandLineArgs["EsrpPerformanceLogPath"] = CommandLineArgs["TempDirectory"];
        CommandLineArgs["EsrpFailedLogPath"] = CommandLineArgs["TempDirectory"];

        string responseFilePath = WriteCommandLineArgsToVarsFile();

        int result = CommandLine.Execute(["authenticode", $"@{responseFilePath}"]);

        AssertMissingCerts(result);

        Assert.IsTrue(result == 0, "Exception occurred in AuthenticodeSignCommand_TestSigning_ESRP");
        Environment.SetEnvironmentVariable("%OSBuildToolsRoot%", null);
    }

    /// <summary>
    /// Test method to cover the traffic redirection for testing
    /// via signtool vs ESRP
    /// This can randomly take which tool to pick depending on the random no generated against SigningPrssEsrpClientLoadPercentage
    /// Keeping SigningPrssEsrpClientLoadPercentage = 0 means signtool.exe always, SigningPrssEsrpClientLoadPercentage = 100 means esrpclient.exe always
    /// esrpclient_digest_policy is used for test signing with new key codes
    /// For local testing keep VPN connected. It is required for calls esrpclient.exe makes internally
    /// </summary>
    /// <param name="scenarioName"></param>
    [PipelineTestMethod]
    [DataRow("MicrosoftCorporation")]
    [DataRow("AntiMalwareProtectedProcessLight")]
    public void TestSigning_Traffic_Redirection(string scenarioName)
    {
        Environment.SetEnvironmentVariable("OSBuildToolsRoot", TestContext!.TestRunDirectory);
        string fileToSign = Path.Combine(TestContext!.TestRunDirectory, TestAssembly);
        File.Copy($"{TestAssembly}", fileToSign, true);

        string listFile = Path.Combine(TestContext!.TestRunDirectory, "FilesToSign.lst");
        File.WriteAllText(listFile, fileToSign);

        CommandLineArgs["ScenarioName"] = scenarioName;
        CommandLineArgs["SigningPolicyName"] = "Test";
        CommandLineArgs["SigningEsrpClientTestSignEnabled"] = "true";
        CommandLineArgs["SigningPrssEsrpClientLoadPercentage"] = "50";
        CommandLineArgs["InputFile"] = "true";
        CommandLineArgs["Files"] = listFile;

        CommandLineArgs["EsrpDefaultConfig"] = "ESRPConfig";
        CommandLineArgs["SigningPolicyFile"] = "Policy.esrpclient_digest_policy.xml";
        CommandLineArgs["EsrpPerformanceLogPath"] = CommandLineArgs["TempDirectory"];
        CommandLineArgs["EsrpFailedLogPath"] = CommandLineArgs["TempDirectory"];

        string responseFilePath = WriteCommandLineArgsToVarsFile();

        int result = CommandLine.Execute(["authenticode", $"@{responseFilePath}"]);

        AssertMissingCerts(result);
        Environment.SetEnvironmentVariable("OSBuildToolsRoot", null);
        Assert.IsTrue(result == 0, "Exception occurred in AuthenticodeSignCommand_TestSigning_ESRP");
    }

    /// <summary>
    /// Tests default values of properties/options set in <see cref="OptionsBase"/> during command initialization.
    /// </summary>
    [TestMethod]
    public void TestPropertyDefaultsInOptionsBase()
    {
        // Clear variables set during test initialize so that we can test default values of the properties.
        Variables.Clear();
        ClearAndPopulateEnvVarRelatedCommandLineArgsForTest();
        string testResponseFilePath = WriteCommandLineArgsToVarsFile();
        int result = TestCommandForDefaultValues.Test([$"@{testResponseFilePath}"]);
        Assert.AreEqual(OptionsParser.ExitCode_Success, result);
    }
}