// <copyright file="GenerateStaticResponseFileCommandTests.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Signer.Tests.Command;

/// <summary>
/// Tests for GenerateStaticResponseFileCommand.
/// </summary>
[TestClass]
public sealed class GenerateStaticResponseFileCommandTests : CommandTestBase
{
    private string SigningFileAllowListDir = string.Empty;
    private string ToolDefinitionsPath = string.Empty;
    private const string EsrpConfigDir = "TestData";
    private string EsrpCopsOverrideListFilePath = string.Empty;
    private string MachineDataSigningDir = string.Empty;

    /// <summary>
    /// Per test initialize.
    /// </summary>
    [TestInitialize]
    public override void TestInitialize()
    {
        base.TestInitialize();

        SigningFileAllowListDir = $@"{CommandLineArgs["SourceRoot"]}\tools\builddata\certificates";
        ToolDefinitionsPath = $@"{CommandLineArgs["OSBuildToolsRoot"]}\ToolDefinitions";
        Directory.CreateDirectory(ToolDefinitionsPath);
        EsrpCopsOverrideListFilePath = $@"{CommandLineArgs["SourceRoot"]}\esrp\{GenericConstants.SignerEsrpCopsFilesOverrideListFileName}";
        Directory.CreateDirectory(Path.GetDirectoryName(EsrpCopsOverrideListFilePath));
        MachineDataSigningDir = $@"{CommandLineArgs["OSBuildToolsRoot"]}\.machinedata\amd64fre\signing";
    }

    /// <summary>
    /// Per test cleanup.
    /// </summary>
    [TestCleanup]
    public override void TestCleanup()
    {
        base.TestCleanup();
        
        if (Directory.Exists(SigningFileAllowListDir))
        {
            Directory.Delete(SigningFileAllowListDir, true);
        }

        if (Directory.Exists(ToolDefinitionsPath))
        {
            Directory.Delete(ToolDefinitionsPath, true);
        }

        if (Directory.Exists(MachineDataSigningDir))
        {
            Directory.Delete(MachineDataSigningDir, true);
        }

        if (File.Exists(EsrpCopsOverrideListFilePath))
        {
            File.Delete(EsrpCopsOverrideListFilePath);
        }
    }

    /// <summary>
    /// Test response file generation when tool definitions are not available.
    /// Expectation: Variables are initialized with default values in OptionsBase.
    /// </summary>
    [TestMethod]
    public void TestGenerateResponseFile_WithoutToolDefinitions()
    {
        ClearAndPopulateEnvVarRelatedCommandLineArgsForTest();
        string osBuildToolsRoot = CommandLineArgs["OSBuildToolsRoot"].ToLowerInvariant();
        string sourceRoot = CommandLineArgs["SourceRoot"].ToLowerInvariant();
        string razzleToolPath = CommandLineArgs["RazzleToolPath"].ToLowerInvariant();
        string buildConfig = Path.Combine(TestContext!.TestRunDirectory, "build-test.config");
        string buildConfigContent =
            """
            #####################################
            #      Signing Policy Controls
            #####################################
            signing.config.optionalcertificates=%sdxroot%\build\Config\signing\esrp\certs\7d86f455.json
            signing.prss.esrpclientauthjson=%sdxroot%\build\config\signing\esrp\auth_csd_flight.json
            signing.prss.esrpclientloadpercentage=100
            signing.prss.esrpclientflightloadpercentage=100
            #BuildMediaTool uses the presence of this arg to enable esrpclient digest signing.  Not present uses esrpclient embed signing.
            signing.policy.type=digest
            signing.policy.file=%RazzleToolPath%\builddata\policy\windows_signing_policy.xml
            signing.policy.name=Test
            signing.policy.embedbinaryid=true
            signing.policy.packagesprssigned=false
            signing.prssimulation.minmilliseconds=0
            signing.prssimulation.maxmilliseconds=0
            signing.policy.akvconfiguration=%signcertinstallerdir%\WindowsEsIC.json
            signing.policy.scenariofilter=%RazzleToolPath%\builddata\certificates\ScenarioFilters.xml
            signing.policy.akvcertinstall.updatecertinfosinplace=false
            signing.smartsign.enabled=0
            tarvalon.enabled=1
            """;

        string expectedResponseFileContent =
            $"""
            /isresponsefileprovided=true
            /signing.policy.file=policy.windows_signing_policy.xml
            /signing.policy.name=test
            /signing.policy.scenariofilter={razzleToolPath}\builddata\certificates\scenariofilters.xml
            /signing.prss.esrpclientauthjson={sourceRoot}\build\config\signing\esrp\auth_csd_flight.json
            /signing.prss.esrpclientflightloadpercentage=100
            /signing.prss.esrpclientloadpercentage=100
            /signing.smartsign.enabled=0
            /signing.tarvalon.cache.enabled=false
            /signing.tarvalon.cachefolderpath={osBuildToolsRoot}\.machinedata\amd64fre\signing\cache
            /signing.tarvalon.cmdexepath=c:\windows\system32\cmd.exe
            /signing.tarvalon.cosesignexepath={osBuildToolsRoot}\theways\external\cosesigntool\cosesigntool.exe
            /signing.tarvalon.cosesigntooldir={osBuildToolsRoot}\theways\external\cosesigntool
            /signing.tarvalon.esrpclientpath={osBuildToolsRoot}\theways\external\microsoft.esrpclient.x86\esrpclient.exe
            /signing.tarvalon.esrpdefaultconfig={osBuildToolsRoot}\theways\tarvalon\esrpconfig
            /signing.tarvalon.handleexepath={osBuildToolsRoot}\sysinternals\handle.exe
            /signing.tarvalon.machinedatasigning={osBuildToolsRoot}\.machinedata\amd64fre\signing
            /signing.tarvalon.nugetexepath={osBuildToolsRoot}\nuget\nuget.exe
            /signing.tarvalon.signingesrpconfigdir={sourceRoot}\build\config\signing\esrp
            /signing.tarvalon.signingesrpcopsoverridefiles={sourceRoot}\build\config\signing\esrp\755021502.json,{sourceRoot}\build\config\signing\esrp\855021502.json,{sourceRoot}\build\config\signing\esrp\955021502.json
            /signing.tarvalon.signingesrpcopsoverridelistfilepath={sourceRoot}\build\config\signing\esrp\signeresrpcopsfilesoverride.lst
            /signing.tarvalon.signingfileallowlistdir={razzleToolPath}\builddata\certificates
            /signing.tarvalon.signtoolpath={osBuildToolsRoot}\theways\external\desktopsigningtools\signtool.exe
            /signing.tarvalon.sn64toolpath={osBuildToolsRoot}\theways\external\sn\x64\sn.exe
            /signing.tarvalon.sntoolpath={osBuildToolsRoot}\theways\external\sn\x86\sn.exe
            /signing.tarvalon.thewaysdir={osBuildToolsRoot}\theways
            /signing.tarvalon.urtrunpath={razzleToolPath}\urtrun.cmd
            /signing.tarvalon.urtrunpath64={razzleToolPath}\urtrun64.cmd
            /signing.tarvalon.vsixsigntoolpath={osBuildToolsRoot}\theways\external\vsixsigntool\vsixsigntool.exe
            
            """;

        File.WriteAllText(buildConfig, buildConfigContent);
        string expectedResponseFilePath = @$"{MachineDataSigningDir}\{Path.GetRandomFileName()}";

        string varsFile = WriteCommandLineArgsToVarsFile();
        string[] command =
        [
            "GenerateStaticResponseFile", $"/cfg={buildConfig}", $"/rsp={expectedResponseFilePath}", $"@{varsFile}",
        ];
        int result = CommandLine.Execute(command);
        AssertResponseFileGenerationSuccess(command, result, expectedResponseFilePath, true);
        Assert.AreEqual(expectedResponseFileContent, File.ReadAllText(expectedResponseFilePath));
    }

    [TestMethod]
    public void TestGenerateResponseFile_WithToolDefinitions()
    {
        SetupToolDefinitions();

        ClearAndPopulateEnvVarRelatedCommandLineArgsForTest();
        string buildConfig = Path.Combine(TestContext!.TestRunDirectory, "build-test.config");
        string buildConfigContent =
            $"""
            #####################################
            #      Signing Policy Controls
            #####################################
            signing.config.optionalcertificates=%sdxroot%\build\Config\signing\esrp\certs\7d86f455.json
            signing.prss.esrpclientauthjson=z:\os\src\build\config\signing\esrp\auth_csd_flight.json
            signing.prss.esrpclientloadpercentage=100
            signing.prss.esrpclientflightloadpercentage=100
            #BuildMediaTool uses the presence of this arg to enable esrpclient digest signing.  Not present uses esrpclient embed signing.
            signing.policy.type=digest
            signing.policy.file=%RazzleToolPath%\builddata\policy\windows_signing_policy.xml
            signing.policy.name=Test
            signing.policy.embedbinaryid=true
            signing.policy.packagesprssigned=false
            signing.prssimulation.minmilliseconds=0
            signing.prssimulation.maxmilliseconds=0
            signing.policy.akvconfiguration=%signcertinstallerdir%\WindowsEsIC.json
            signing.policy.scenariofilter=z:\os\src\tools\builddata\certificates\ScenarioFilters.xml
            signing.policy.akvcertinstall.updatecertinfosinplace=false
            signing.smartsign.enabled=0
            tarvalon.enabled=1
            """;

        string expectedResponseFileContent =
            $"""
            /isresponsefileprovided=true
            /signing.policy.file=policy.windows_signing_policy.xml
            /signing.policy.name=test
            /signing.policy.scenariofilter=z:\os\src\tools\builddata\certificates\scenariofilters.xml
            /signing.prss.esrpclientauthjson=z:\os\src\build\config\signing\esrp\auth_csd_flight.json
            /signing.prss.esrpclientflightloadpercentage=100
            /signing.prss.esrpclientloadpercentage=100
            /signing.smartsign.enabled=0
            /signing.tarvalon.cache.enabled=false
            /signing.tarvalon.cachefolderpath=z:\os\tools\.machinedata\amd64fre\signing\cache
            /signing.tarvalon.cmdexepath=c:\windows\system32\cmd.exe
            /signing.tarvalon.cosesignexepath=z:\os\tools\ringed\theways\external\cosesigntool\cosesigntool.exe
            /signing.tarvalon.cosesigntooldir=z:\os\tools\ringed\theways\external\cosesigntool
            /signing.tarvalon.esrpclientpath=z:\os\tools\ringed\theways\external\microsoft.esrpclient.x86\esrpclient.exe
            /signing.tarvalon.esrpdefaultconfig=z:\os\tools\ringed\theways\tarvalon\esrpconfig
            /signing.tarvalon.handleexepath=z:\os\tools\sysinternals\handle.exe
            /signing.tarvalon.machinedatasigning=z:\os\tools\.machinedata\amd64fre\signing
            /signing.tarvalon.nugetexepath=c:\windows\system32\cmd.exe /c z:\os\src\tools\urtrun64.cmd 4.latest z:\os\tools\nuget\nuget.exe
            /signing.tarvalon.signingesrpconfigdir=z:\os\src\build\config\signing\esrp
            /signing.tarvalon.signingesrpcopsoverridefiles=z:\os\src\build\config\signing\esrp\755021502.json,z:\os\src\build\config\signing\esrp\855021502.json,z:\os\src\build\config\signing\esrp\955021502.json
            /signing.tarvalon.signingesrpcopsoverridelistfilepath=z:\os\src\build\config\signing\esrp\signeresrpcopsfilesoverride.lst
            /signing.tarvalon.signingfileallowlistdir=z:\os\src\tools\builddata\certificates
            /signing.tarvalon.signtoolpath=z:\os\tools\ringed\theways\external\desktopsigningtools\signtool.exe
            /signing.tarvalon.sn64toolpath=z:\os\tools\ringed\theways\external\sn\x64\sn.exe
            /signing.tarvalon.sntoolpath=z:\os\tools\ringed\theways\external\sn\x86\sn.exe
            /signing.tarvalon.thewaysdir=z:\os\tools\ringed\theways
            /signing.tarvalon.urtrunpath=z:\os\src\tools\urtrun.cmd
            /signing.tarvalon.urtrunpath64=z:\os\src\tools\urtrun64.cmd
            /signing.tarvalon.vsixsigntoolpath=z:\os\tools\ringed\theways\external\vsixsigntool\vsixsigntool.exe
            
            """;

        File.WriteAllText(buildConfig, buildConfigContent);
        string expectedResponseFilePath = @$"{MachineDataSigningDir}\{Path.GetRandomFileName()}";

        string varsFile = WriteCommandLineArgsToVarsFile();
        string[] command =
        [
            "GenerateStaticResponseFile", $"/cfg={buildConfig}", $"/rsp={expectedResponseFilePath}",
            @$"/TarValonEnabledFeatureFlagPath={MachineDataSigningDir}\tarvalon.enabled.marker", $"@{varsFile}",
        ];
        int result = CommandLine.Execute(command);
        AssertResponseFileGenerationSuccess(command, result, expectedResponseFilePath, true);
        Assert.AreEqual(expectedResponseFileContent, File.ReadAllText(expectedResponseFilePath));
    }

    [TestMethod]
    public void TestGenerateResponseFile_WithMultipleConfigs()
    {
        string osBuildToolsRoot = CommandLineArgs["OSBuildToolsRoot"];
        string buildConfig = Path.Combine(TestContext!.TestRunDirectory, "build-test.config");
        File.WriteAllText(buildConfig, @"signing.prss.esrpclientauthjson=%EsrpDefaultConfig%\authcerts\authdev.json");
        string cacheConfig = Path.Combine(TestContext!.TestRunDirectory, "cache-test.config");
        File.WriteAllText(cacheConfig, @"signing.tarvalon.cache.enabled=true");
        string expectedResponseFilePath = @$"{MachineDataSigningDir}\{Path.GetRandomFileName()}";

        // CommandLineArgs are set in CommandTestBase to cater to other command tests.
        // Remove entries from CommandLineArgs where options need to take default values instead of coming from CommandTestBase.
        CommandLineArgs.Remove("TheWaysDir");
        CommandLineArgs.Remove("EsrpClientPath");
        CommandLineArgs.Remove("SigningPrssEsrpClientAuthJson");
        CommandLineArgs.Remove("EsrpDefaultConfig");
        string varsFile = WriteCommandLineArgsToVarsFile();
        string[] command =
        [
            "GenerateStaticResponseFile", $"/cfg={buildConfig},{cacheConfig}", $"/rsp={expectedResponseFilePath}", $"@{varsFile}",
        ];
        int result = CommandLine.Execute(command);
        AssertResponseFileGenerationSuccess(command, result, expectedResponseFilePath, true);
        string[] lines = File.ReadAllLines(expectedResponseFilePath);

        string expectedTheWaysDirPath = @$"{osBuildToolsRoot.ToLowerInvariant()}\theways";
        string expectedTheWaysDirOption = $@"/signing.tarvalon.thewaysdir={expectedTheWaysDirPath}";
        AssertResponseFileEntry(lines, expectedTheWaysDirOption, true);

        string expectedEsrpClientAuthJsonOption = $@"/signing.prss.esrpclientauthjson={expectedTheWaysDirPath}\tarvalon\esrpconfig\authcerts\authdev.json";
        AssertResponseFileEntry(lines, expectedEsrpClientAuthJsonOption, true);

        string expectedCacheEnabledOption = $@"/signing.tarvalon.cache.enabled=true";
        AssertResponseFileEntry(lines, expectedCacheEnabledOption, true);
    }

    /// <summary>
    /// Test that the default path to TheWays package is considered from ringed folder only if it exists.
    /// </summary>
    [TestMethod]
    public void TestGenerateResponseFile_WithoutToolDefinitions_WithRinged()
    {
        string osBuildToolsRoot = CommandLineArgs["OSBuildToolsRoot"];

        string ringedPath = Path.Combine(osBuildToolsRoot, "Ringed", "TheWays");
        Directory.CreateDirectory(ringedPath);
        string expectedResponseFilePath = @$"{MachineDataSigningDir}\{Path.GetRandomFileName()}";

        // CommandLineArgs are set in CommandTestBase to cater to other command tests.
        // Remove entries from CommandLineArgs where options need to take default values instead of coming from CommandTestBase.
        CommandLineArgs.Remove("TheWaysDir");
        string varsFile = WriteCommandLineArgsToVarsFile();
        string[] command =
        [
            "GenerateStaticResponseFile", $"/rsp={expectedResponseFilePath}", $"@{varsFile}",
        ];

        try
        {
            int result = CommandLine.Execute(command);
            AssertResponseFileGenerationSuccess(command, result, expectedResponseFilePath, true);
            string[] lines = File.ReadAllLines(expectedResponseFilePath);

            string expectedTheWaysDirPath = @$"{osBuildToolsRoot.ToLowerInvariant()}\ringed\theways";
            string expectedTheWaysDirOption = $@"/signing.tarvalon.thewaysdir={expectedTheWaysDirPath}";
            AssertResponseFileEntry(lines, expectedTheWaysDirOption, true);
        }
        finally
        {
            if (Directory.Exists(ringedPath))
            {
                Directory.Delete(ringedPath);
            }
        }
    }

    /// <summary>
    /// Test response file generation when tool definition is available and build config has variables to be expanded.
    /// Expectation: Variables are expanded properly.
    /// </summary>
    [TestMethod]
    public void TestVariableExpansion_WhenOverriddenInBuildConfig()
    {
        string razzleToolPath = CommandLineArgs["RazzleToolPath"];
        string buildConfig = Path.Combine(TestContext!.TestRunDirectory, "build-test.config");
        File.WriteAllText(buildConfig, "signing.tarvalon.EsrpClientCmd=%UrtRunPath64% 4.latest %EsrpClientPath%");

        string externalToolsDir = Path.Combine(Environment.CurrentDirectory, "external");

        // The tool definitions txt files can contain env var. Create a test env var to check proper resolution of tool path.
        Environment.SetEnvironmentVariable("TestExternalDir", externalToolsDir);
        string esrpclientToolPath = @$"%TestExternalDir%\microsoft.esrpclient\EsrpClient.exe";
        File.WriteAllText(@$"{ToolDefinitionsPath}\ESRPCLIENT.txt", esrpclientToolPath);

        // CommandLineArgs are set in CommandTestBase to cater to other command tests.
        // Remove entries from CommandLineArgs where options need to take default values instead of coming from CommandTestBase.
        CommandLineArgs.Remove("SignToolPath");
        CommandLineArgs.Remove("UrtRunPath64");
        string varsFile = WriteCommandLineArgsToVarsFile();
        string[] command =
        [
            "GenerateStaticResponseFile",
            $"/cfg={buildConfig}",
            $"@{varsFile}",
        ];
        int result = CommandLine.Execute(command);

        string expectedResponseFilePath = $@"{MachineDataSigningDir}\{GenericConstants.SignerResponseFileName}";
        AssertResponseFileGenerationSuccess(command, result, expectedResponseFilePath, true);
        string[] lines = File.ReadAllLines(expectedResponseFilePath);

        // Assert that we get signtool from default path.
        string expectedSignToolPath = $@"/signing.tarvalon.signtoolpath={externalToolsDir}\{GenericConstants.DesktopSigningToolsDir}\signtool.exe".ToLowerInvariant();
        AssertResponseFileEntry(lines, expectedSignToolPath, true);

        // Assert that we get EsrpClient64 exe path from tool definition.
        string expandedEsrpClientToolPath = Environment.ExpandEnvironmentVariables(esrpclientToolPath);
        string expectedEsrpClientExePath = $@"/signing.tarvalon.esrpclientpath={expandedEsrpClientToolPath.ToLowerInvariant()}";
        AssertResponseFileEntry(lines, expectedEsrpClientExePath, true);

        string razzleToolPathLower = razzleToolPath.ToLowerInvariant();
        string expectedUrtRun64Path = $@"/signing.tarvalon.urtrunpath64={razzleToolPathLower}\urtrun64.cmd";
        AssertResponseFileEntry(lines, expectedUrtRun64Path, true);

        // Assert that EsrpClientCmd is expanded properly.
        string expectedEsrpClientCmdOption = $@"/signing.tarvalon.esrpclientcmd={razzleToolPathLower}\urtrun64.cmd 4.latest {expandedEsrpClientToolPath.ToLowerInvariant()}";
        AssertResponseFileEntry(lines, expectedEsrpClientCmdOption, true);
    }

    /// <summary>
    /// Test construction of file allowlist paths option and write to response file.
    /// </summary>
    [TestMethod]
    public void TestGenerateResponseFile_WithFileAllowListPaths()
    {
        Directory.CreateDirectory(SigningFileAllowListDir);
        string certXmlPath1 = $@"{SigningFileAllowListDir}\TestCertificateInfo.xml";
        string certXmlPath2 = $@"{SigningFileAllowListDir}\TestCertificateInfoAllowList.xml";
        File.Copy(@"TestData\TestCertificateInfo.xml", certXmlPath1);
        File.Copy(@"TestData\TestCertificateInfoAllowList.xml", certXmlPath2);
        string expectedResponseFilePath = $@"{MachineDataSigningDir}\{Path.GetRandomFileName()}";

        string varsFile = WriteCommandLineArgsToVarsFile();
        string[] command =
        [
            "GenerateStaticResponseFile", $"/rsp={expectedResponseFilePath}", $"@{varsFile}",
        ];
        int result = CommandLine.Execute(command);
        AssertResponseFileGenerationSuccess(command, result, expectedResponseFilePath, true);
        string[] lines = File.ReadAllLines(expectedResponseFilePath);

        string expectedFileAllowListPaths = $@"/signing.tarvalon.fileallowlistpaths={certXmlPath1.ToLowerInvariant()},{certXmlPath2.ToLowerInvariant()}";
        AssertResponseFileEntry(lines, expectedFileAllowListPaths, true);
    }

    /// <summary>
    /// Test response file generation with ESRP COPS override files when the expected .lst file is not found in the OS repo.
    /// Default list of cops files will be written to response file.
    /// </summary>
    [TestMethod]
    public void TestEsrpCopsOverrideFiles_WithMissingOverrideListFile()
    {
        string expectedResponseFilePath = $@"{MachineDataSigningDir}\{Path.GetRandomFileName()}";

        string varsFile = WriteCommandLineArgsToVarsFile();
        string[] command =
        [
            "GenerateStaticResponseFile", $"/rsp={expectedResponseFilePath}", $"@{varsFile}",
        ];
        int result = CommandLine.Execute(command);
        AssertResponseFileGenerationSuccess(command, result, expectedResponseFilePath, true);
        string[] lines = File.ReadAllLines(expectedResponseFilePath);

        string expectedSigningEsrpConfigDir = @$"{CommandLineArgs["SourceRoot"]}\build\config\signing\esrp".ToLowerInvariant();
        string expectedSigningEsrpConfigDirEntry = $"/signing.tarvalon.signingesrpconfigdir={expectedSigningEsrpConfigDir}";
        AssertResponseFileEntry(lines, expectedSigningEsrpConfigDirEntry, true);

        string expectedCopsOverrideListFilePathEntry = @$"/signing.tarvalon.signingesrpcopsoverridelistfilepath={expectedSigningEsrpConfigDir}\{GenericConstants.SignerEsrpCopsFilesOverrideListFileName.ToLowerInvariant()}";
        AssertResponseFileEntry(lines, expectedCopsOverrideListFilePathEntry, true);

        string expectedOverrideFileOne = @$"{expectedSigningEsrpConfigDir}\755021502.json";
        string expectedOverrideFileTwo = @$"{expectedSigningEsrpConfigDir}\855021502.json";
        string expectedOverrideFileThree = @$"{expectedSigningEsrpConfigDir}\955021502.json";
        string expectedEsrpCopsOverrideFilesEntry = $@"/signing.tarvalon.signingesrpcopsoverridefiles={expectedOverrideFileOne},{expectedOverrideFileTwo},{expectedOverrideFileThree}";
        AssertResponseFileEntry(lines, expectedEsrpCopsOverrideFilesEntry, true);
    }

    /// <summary>
    /// Test response file generation with expected tool definitions for ESRP COPS override files.
    /// </summary>
    [TestMethod]
    public void TestEsrpCopsOverrideFiles_WithToolDefinitions()
    {
        string expectedResponseFilePath = $@"{MachineDataSigningDir}\{Path.GetRandomFileName()}";
        File.WriteAllText(@$"{ToolDefinitionsPath}\SIGNING_ESRPCONFIGDIR.txt", EsrpConfigDir);
        File.WriteAllText(@$"{ToolDefinitionsPath}\SIGNING_ESRPCOPSOVERRIDELISTFILEPATH.txt", EsrpCopsOverrideListFilePath);

        string esrpCopsOverrideListFileContent = "# Comment \n 9996.json \n 901000000002.json";
        File.WriteAllText(EsrpCopsOverrideListFilePath, esrpCopsOverrideListFileContent);

        string varsFile = WriteCommandLineArgsToVarsFile();
        string[] command =
        [
            "GenerateStaticResponseFile",
            $"/rsp={expectedResponseFilePath}",
            $"@{varsFile}",
        ];
        int result = CommandLine.Execute(command);
        AssertResponseFileGenerationSuccess(command, result, expectedResponseFilePath, true);
        string[] lines = File.ReadAllLines(expectedResponseFilePath);

        string esrpConfigDirLower = EsrpConfigDir.ToLowerInvariant();
        AssertResponseFileEntry(lines, $"/signing.tarvalon.signingesrpconfigdir={esrpConfigDirLower}", true);

        string expectedCopsOverrideListFilePathEntry = @$"/signing.tarvalon.signingesrpcopsoverridelistfilepath={EsrpCopsOverrideListFilePath.ToLowerInvariant()}";
        AssertResponseFileEntry(lines, expectedCopsOverrideListFilePathEntry, true);

        string expectedOverrideFileOne = @$"{esrpConfigDirLower}\9996.json";
        string expectedOverrideFileTwo = @$"{esrpConfigDirLower}\901000000002.json";
        string expectedEsrpCopsOverrideFilesEntry = $@"/signing.tarvalon.signingesrpcopsoverridefiles={expectedOverrideFileOne},{expectedOverrideFileTwo}";
        AssertResponseFileEntry(lines, expectedEsrpCopsOverrideFilesEntry, true);
    }

    /// <summary>
    /// Test response file generation with ESRP COPS override files when a listed cops file is missing.
    /// </summary>
    [TestMethod]
    public void TestEsrpCopsOverrideFiles_WithMissingCopsFile()
    {
        string expectedResponseFilePath = $@"{MachineDataSigningDir}\{Path.GetRandomFileName()}";
        File.WriteAllText(@$"{ToolDefinitionsPath}\SIGNING_ESRPCONFIGDIR.txt", EsrpConfigDir);
        File.WriteAllText(@$"{ToolDefinitionsPath}\SIGNING_ESRPCOPSOVERRIDELISTFILEPATH.txt", EsrpCopsOverrideListFilePath);

        string esrpCopsOverrideListFileContent = "# Comment\n901000000002.json\nmissing.json";
        File.WriteAllText(EsrpCopsOverrideListFilePath, esrpCopsOverrideListFileContent);

        string varsFile = WriteCommandLineArgsToVarsFile();
        string[] command =
        [
            "GenerateStaticResponseFile",
            $"/rsp={expectedResponseFilePath}",
            $"@{varsFile}",
        ];
        int result = CommandLine.Execute(command);
        AssertResponseFileGenerationFailure(command, result, expectedResponseFilePath);
    }

    /// <summary>
    /// Test response file generation with ESRP COPS override files when the .lst file has invalid content.
    /// </summary>
    [TestMethod]
    [DataRow(null, DisplayName = $"{nameof(TestEsrpCopsOverrideFiles_WithInvalidOverrideListFile)}_WithNull")]
    [DataRow("", DisplayName = $"{nameof(TestEsrpCopsOverrideFiles_WithInvalidOverrideListFile)}_WithEmptyString")]
    [DataRow(" # Comment 1 \n #Comment 2 \n")]
    public void TestEsrpCopsOverrideFiles_WithInvalidOverrideListFile(string? listFileContent)
    {
        string expectedResponseFilePath = $@"{MachineDataSigningDir}\{Path.GetRandomFileName()}";
        File.WriteAllText(@$"{ToolDefinitionsPath}\SIGNING_ESRPCONFIGDIR.txt", EsrpConfigDir);
        File.WriteAllText(@$"{ToolDefinitionsPath}\SIGNING_ESRPCOPSOVERRIDELISTFILEPATH.txt", EsrpCopsOverrideListFilePath);
        File.WriteAllText(EsrpCopsOverrideListFilePath, listFileContent);

        string varsFile = WriteCommandLineArgsToVarsFile();
        string[] command =
        [
            "GenerateStaticResponseFile",
            $"/rsp={expectedResponseFilePath}",
            $"@{varsFile}",
        ];
        int result = CommandLine.Execute(command);
        AssertResponseFileGenerationFailure(command, result, expectedResponseFilePath);
    }

    /// <summary>
    /// The command throws exception when there's exception during construction of FileAllowList.
    /// </summary>
    [TestMethod]
    public void TestGenerateResponseFile_WhenCertificateXmlIsInvalid()
    {
        Directory.CreateDirectory(SigningFileAllowListDir);
        string certXmlPath = $@"{SigningFileAllowListDir}\InvalidTestCertificateInfo.xml";
        File.Copy(@"TestData\InvalidTestCertificateInfo.xml", certXmlPath);
        string expectedResponseFilePath = $@"{MachineDataSigningDir}\{Path.GetRandomFileName()}";

        string varsFile = WriteCommandLineArgsToVarsFile();
        string[] command =
        [
            "GenerateStaticResponseFile", $"/rsp={expectedResponseFilePath}", $"@{varsFile}",
        ];
        int result = CommandLine.Execute(command);
        AssertResponseFileGenerationFailure(command, result, expectedResponseFilePath);
    }

    /// <summary>
    /// Test for TarValon feature flag - creation/removal of marker file.
    /// </summary>
    /// <param name="flag"></param>
    /// <param name="markerFileExists"></param>
    [TestMethod]
    public void TestGenerateResponseFile_ForTarValonFeatureFlag()
    {
        string expectedResponseFilePath = @$"{MachineDataSigningDir}\{Path.GetRandomFileName()}";

        string varsFile = WriteCommandLineArgsToVarsFile();
        string[] command =
        [
            "GenerateStaticResponseFile",
            $"/rsp={expectedResponseFilePath}",
            $"@{varsFile}",
        ];
        int result = CommandLine.Execute(command);
        AssertResponseFileGenerationSuccess(command, result, expectedResponseFilePath, true);

        string tarValonFeatureFlagPath = $@"{MachineDataSigningDir}\tarvalon.enabled.marker";
        Assert.IsTrue(File.Exists(tarValonFeatureFlagPath));
    }

    /// <summary>
    /// Test that response file is updated if build config changes.
    /// </summary>
    [TestMethod]
    public void TestRegenerationOfResponseFile()
    {
        string buildConfig = Path.Combine(TestContext!.TestRunDirectory, "build-test.config");
        File.WriteAllText(buildConfig, "signing.policy.name=test");
        string expectedResponseFilePath = @$"{MachineDataSigningDir}\{Path.GetRandomFileName()}";

        string varsFile = WriteCommandLineArgsToVarsFile();
        string[] command =
        [
            "GenerateStaticResponseFile",
            $"/cfg={buildConfig}",
            $"/rsp={expectedResponseFilePath}",
            $"@{varsFile}",
        ];
        int result = CommandLine.Execute(command);
        AssertResponseFileGenerationSuccess(command, result, expectedResponseFilePath, true);
        string[] lines = File.ReadAllLines(expectedResponseFilePath);
        AssertResponseFileEntry(lines, "/signing.policy.name=test", true);

        // Update build config.
        File.WriteAllText(buildConfig, "signing.policy.name=flight");
        result = CommandLine.Execute(command);
        AssertResponseFileGenerationSuccess(command, result, expectedResponseFilePath, true);
        lines = File.ReadAllLines(expectedResponseFilePath);
        AssertResponseFileEntry(lines, "/signing.policy.name=test", false);
        AssertResponseFileEntry(lines, "/signing.policy.name=flight", true);
    }

    /// <summary>
    /// Test signing policy file path conversion to signing data resource path.
    /// </summary>
    /// <param name="signingPolicyFileConfigValue">signing.policy.file value in build config.</param>
    /// <param name="expectedSigningPolicyFilePath">Expected resource path.</param>
    [TestMethod]
    [DataRow(@"d:\os\src\builddata\Policy\Windows_Signing_Policy.xml", "policy.windows_signing_policy.xml")]
    [DataRow(@"d:\os\src\builddata\Policy\Windows_Signing_Policy_New.xml", @"d:\os\src\builddata\policy\windows_signing_policy_new.xml")]
    [DataRow("Policy.Windows_Signing_Policy.xml", "policy.windows_signing_policy.xml")]
    [DataRow(null, null, DisplayName = $"{nameof(TestSigningPolicyFilePathConversionToResourcePath)}_WithNull")]
    [DataRow(" ", "", DisplayName = $"{nameof(TestSigningPolicyFilePathConversionToResourcePath)}_WithWhitespace")]
    public void TestSigningPolicyFilePathConversionToResourcePath(string? signingPolicyFileConfigValue, string? expectedSigningPolicyFilePath)
    {
        string buildConfig = Path.Combine(TestContext!.TestRunDirectory, "build-test.config");
        File.WriteAllText(buildConfig, @$"{OptionsConstants.SigningPolicyFileOption}={signingPolicyFileConfigValue}");
        string expectedResponseFilePath = @$"{MachineDataSigningDir}\{Path.GetRandomFileName()}";

        string varsFile = WriteCommandLineArgsToVarsFile();
        string[] command =
        [
            "GenerateStaticResponseFile",
            $"/cfg={buildConfig}",
            $"/rsp={expectedResponseFilePath}",
            $"@{varsFile}",
        ];
        int result = CommandLine.Execute(command);
        AssertResponseFileGenerationSuccess(command, result, expectedResponseFilePath, true);
        string[] lines = File.ReadAllLines(expectedResponseFilePath);
        AssertResponseFileEntry(lines, $"/signing.policy.file={expectedSigningPolicyFilePath}", true);
    }

    /// <summary>
    /// Test ESRP client auth json path conversion from OS repo path to TheWays\TarValon\ESRPConfig path.
    /// </summary>
    /// <param name="esrpClientAuthJsonPath">"signing.prss.esrpclientauthjson" value in build config</param>
    /// <param name="expectedEsrpClientAuthJsonPath">Expected path</param>
    [TestMethod]
    [DataRow("", "")]
    [DataRow(@"z:\os\src\build\config\signing\esrp\authwincbld.json", @"esrpconfig\authcerts\authwincbld.json")]
    [DataRow(@"z:\os\src\build\config\signing\esrp\testauth.json", @"z:\os\src\build\config\signing\esrp\testauth.json")]
    [DataRow(@"ESRPConfig\authcerts\authdev.json", @"esrpconfig\authcerts\authdev.json")]
    [DataRow(@"ESRPConfig.authcerts.windows_ic.list", @"esrpconfig.authcerts.windows_ic.list")]
    public void TestEsrpClientAuthJsonConversionToTheWaysPath(string esrpClientAuthJsonPath, string expectedEsrpClientAuthJsonPath)
    {
        string buildConfig = Path.Combine(TestContext!.TestRunDirectory, "build-test.config");
        File.WriteAllText(buildConfig, @$"{OptionsConstants.SigningPrssEsrpClientAuthJson}={esrpClientAuthJsonPath}");
        string expectedResponseFilePath = @$"{MachineDataSigningDir}\{Path.GetRandomFileName()}";

        string varsFile = WriteCommandLineArgsToVarsFile();
        string[] command =
        [
            "GenerateStaticResponseFile",
            $"/cfg={buildConfig}",
            $"/rsp={expectedResponseFilePath}",
            $"@{varsFile}",
        ];
        int result = CommandLine.Execute(command);
        AssertResponseFileGenerationSuccess(command, result, expectedResponseFilePath, true);
        string[] lines = File.ReadAllLines(expectedResponseFilePath);
        AssertResponseFileEntry(lines, @$"/{OptionsConstants.SigningPrssEsrpClientAuthJson}={expectedEsrpClientAuthJsonPath}".ToLowerInvariant(), true);
    }

    /// <summary>
    /// Test that an option to indicate response file is provided is written to the response file.
    /// </summary>
    [TestMethod]
    public void TestAddingResponseFileIndicatorOptionToResponseFile()
    {
        string expectedResponseFilePath = @$"{MachineDataSigningDir}\{Path.GetRandomFileName()}";

        string varsFile = WriteCommandLineArgsToVarsFile();
        string[] command =
        [
            "GenerateStaticResponseFile",
            $"/rsp={expectedResponseFilePath}",
            $"@{varsFile}",
        ];
        int result = CommandLine.Execute(command);
        AssertResponseFileGenerationSuccess(command, result, expectedResponseFilePath, true);
        string[] lines = File.ReadAllLines(expectedResponseFilePath);
        AssertResponseFileEntry(lines, $"/isresponsefileprovided=true", true);
    }

    /// <summary>
    /// Assert response file generation command failure.
    /// </summary>
    /// <param name="command">Command executed by the test.</param>
    /// <param name="result">Result of command executed by the test.</param>
    /// <param name="responseFilePath">Response file path used for the command.</param>
    private void AssertResponseFileGenerationFailure(string[] command, int result, string responseFilePath)
    {
        Assert.IsTrue(result == (int)ErrorCodes.GenerateStaticResponseFileError,
                      TestUtilities.GetAssertFailedTestConsoleMessage(command, result, (int)ErrorCodes.GenerateStaticResponseFileError));
        Assert.IsFalse(File.Exists(responseFilePath), $"Not expected: Response file created {responseFilePath}");
        Assert.IsTrue(LogErrorMessages.Count > 0, "Failed to log error messages.");
    }

    /// <summary>
    /// Assert response file generation command success.
    /// </summary>
    /// <param name="command">Command executed by the test.</param>
    /// <param name="result">Result of command executed by the test.</param>
    /// <param name="responseFilePath">Response file path used for the command.</param>
    /// <param name="responseFileShouldBeCreated">true if the response file is expected to be created; false otherwise.</param>
    private void AssertResponseFileGenerationSuccess(string[] command, int result, string responseFilePath, bool responseFileShouldBeCreated)
    {
        Assert.IsTrue(result == OptionsParser.ExitCode_Success,
                      TestUtilities.GetAssertFailedTestConsoleMessage(command, result, OptionsParser.ExitCode_Success));

        bool responseFileExists = File.Exists(responseFilePath);
        if (responseFileShouldBeCreated)
        {
            Assert.IsTrue(responseFileExists, $"Failed to create response file {responseFilePath}");
        }
        else
        {
            Assert.IsFalse(responseFileExists, $"Not expected: Response file created {responseFilePath}");
        }

        // Assert that the command doesn't write anything to STDOUT.
        Assert.IsTrue(LogInfoMessages.Count == 0, "Not expected: Log info messages written to STDOUT.");
    }

    /// <summary>
    /// Assert existence of the passed option in the response file content.
    /// </summary>
    /// <param name="lines">Lines in the response file.</param>
    /// <param name="option">Option to be checked in the response file.</param>
    /// <param name="shouldContain">true if the option should exist in the response file; false otherwise.</param>
    private static void AssertResponseFileEntry(string[] lines, string option, bool shouldContain)
    {
        bool contains = lines.Contains(option, StringComparer.Ordinal);
        if (shouldContain)
        {
            Assert.IsTrue(contains, $"Response file entry not found: {option}");
        }
        else
        {
            Assert.IsFalse(contains, $"Not expected: Response file entry found: {option}");
        }
    }

    private void SetupToolDefinitions()
    {
        File.WriteAllText(@$"{ToolDefinitionsPath}\SIGNING_CACHEDIR.txt", @"z:\os\tools\.machinedata\%_BUILDARCH%%_BUILDTYPE%\signing\cache");
        File.WriteAllText(@$"{ToolDefinitionsPath}\CMD_EXE.txt", @"C:\WINDOWS\system32\cmd.exe");
        File.WriteAllText(@$"{ToolDefinitionsPath}\COSESIGNTOOL.txt", @"z:\os\tools\Ringed\TheWays\external\CoseSignTool\CoseSignTool.exe");
        File.WriteAllText(@$"{ToolDefinitionsPath}\COSESIGNTOOLDIR.txt", @"z:\os\tools\Ringed\TheWays\external\CoseSignTool");
        File.WriteAllText(@$"{ToolDefinitionsPath}\ESRPCLIENT.txt", @"z:\os\tools\Ringed\TheWays\external\microsoft.esrpclient.x86\esrpclient.exe");
        File.WriteAllText(@$"{ToolDefinitionsPath}\ESRPCLIENT64.txt", @"z:\os\tools\Ringed\TheWays\external\microsoft.esrpclient\esrpclient.exe");
        File.WriteAllText(@$"{ToolDefinitionsPath}\TARVALON_ESRPCONFIGDIR.txt", @"z:\os\tools\Ringed\TheWays\TarValon\ESRPConfig");
        File.WriteAllText(@$"{ToolDefinitionsPath}\HANDLE.txt", @"z:\os\tools\sysinternals\handle.exe");
        File.WriteAllText(@$"{ToolDefinitionsPath}\MACHINE_DATA_SIGNING.txt", @"z:\os\tools\.machinedata\%_BUILDARCH%%_BUILDTYPE%\signing");
        File.WriteAllText(@$"{ToolDefinitionsPath}\NUGETEXE.txt", @"C:\WINDOWS\system32\cmd.exe /c z:\os\src\tools\urtrun64.cmd 4.Latest z:\os\tools\NuGet\NuGet.exe");
        File.WriteAllText(@$"{ToolDefinitionsPath}\SIGNING_ESRPCONFIGDIR.txt", @"z:\os\src\build\config\signing\esrp");
        File.WriteAllText(@$"{ToolDefinitionsPath}\SIGNING_ESRPCOPSOVERRIDELISTFILEPATH.txt", @"z:\os\src\build\config\signing\esrp\SignerEsrpCopsFilesOverride.lst");
        File.WriteAllText(@$"{ToolDefinitionsPath}\SIGNING_FILEALLOWLISTS.txt", @"z:\os\src\tools\builddata\certificates");
        File.WriteAllText(@$"{ToolDefinitionsPath}\SIGNTOOL.txt", @"z:\os\tools\Ringed\TheWays\external\DesktopSigningTools\SignTool.exe");
        File.WriteAllText(@$"{ToolDefinitionsPath}\SN_64_NET40.txt", @"C:\WINDOWS\system32\cmd.exe /c z:\os\src\tools\urtrun64.cmd 4.Latest z:\os\tools\NET_Framework_48_SDK_Package.4.8.3761.00\tools\NETFXTools\x64\sn.exe");
        File.WriteAllText(@$"{ToolDefinitionsPath}\SN_NET11.txt", @"z:\os\tools\LegacyTools\Managed\v1.1\sn.exe");
        File.WriteAllText(@$"{ToolDefinitionsPath}\SN_NET20.txt", @"z:\os\tools\LegacyTools\Managed\v2.0\sn.exe");
        File.WriteAllText(@$"{ToolDefinitionsPath}\SN_NET40.txt", @"z:\os\src\tools\managed\v4.0\sn.exe");
        File.WriteAllText(@$"{ToolDefinitionsPath}\THEWAYSDIR.txt", @"z:\os\tools\Ringed\TheWays");
        File.WriteAllText(@$"{ToolDefinitionsPath}\URT_RUN.txt", @"z:\os\src\tools\urtrun.cmd");
        File.WriteAllText(@$"{ToolDefinitionsPath}\URTRUN64.txt", @"z:\os\src\tools\urtrun64.cmd");
        File.WriteAllText(@$"{ToolDefinitionsPath}\VSIXSIGNTOOL.txt", @"z:\os\tools\Ringed\TheWays\external\vsixsigntool\VsixSignTool.exe");
    }
}