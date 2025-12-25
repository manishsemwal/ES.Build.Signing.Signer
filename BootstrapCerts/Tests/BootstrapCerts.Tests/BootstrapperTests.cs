// ---------------------------------------------------------------------------
// <copyright file="BootstrapperTests.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ---------------------------------------------------------------------------

namespace Microsoft.Internal.Windows.Build.Signing.CertInstallation.Tests;

using System.Diagnostics;

[TestClass()]
public class BootstrapCertsTests
{
    private readonly string? TEMP_DIR = Environment.GetEnvironmentVariable("temp");
    private readonly string BUILD_ARCH = "amd64";
    private readonly string BUILD_TYPE = "fre";

    private readonly string TEST_FOLDER_PREFIX = "bsc-tests-";

    /// <summary>
    /// Per test initialization.
    /// </summary>
    [TestInitialize]
    public void TestInitialize()
    {
        Environment.SetEnvironmentVariable("OsBuildToolsRoot", TEMP_DIR);
        Environment.SetEnvironmentVariable("_BuildArch", BUILD_ARCH);
        Environment.SetEnvironmentVariable("_BuildType", BUILD_TYPE);
        Environment.SetEnvironmentVariable("_NTTREE", null);
    }

    /// <summary>
    /// Cleanup after all the tests in this class are done.
    /// </summary>
    [ClassCleanup(ClassCleanupBehavior.EndOfClass)]
    public static void ClassCleanup()
    {
        Environment.SetEnvironmentVariable("OsBuildToolsRoot", null);
        Environment.SetEnvironmentVariable("_BuildArch", null);
        Environment.SetEnvironmentVariable("_BuildType", null);
        Environment.SetEnvironmentVariable("_NTTREE", null);
    }

    [TestMethod]
    public void TestFilesAreWhereTheyBelong()
    {
        Assert.IsTrue(File.Exists(@"Testdata\TestBuildConfig.cfg"));
    }

    [TestMethod()]
    public void BootstrapCertsLoadsConfigFromPathWithEnvironmentVariable()
    {
        string guid = TEST_FOLDER_PREFIX + Guid.NewGuid().ToString();
        var baseDir = new DirectoryInfo(TEMP_DIR);
        var dir = baseDir.CreateSubdirectory(guid);
        Environment.SetEnvironmentVariable("_nttree", dir.FullName);
        string rawPath = @$"%temp%\{guid}\TestBuildConfig.cfg";
        string defPath = @$"%temp%\{guid}\DefaultBuildConfig.cfg";
        File.Copy(@"Testdata\TestBuildConfig.cfg", $@"{dir.FullName}\TestBuildConfig.cfg");
        File.Copy(@"Testdata\DefaultBuildConfig.cfg", $@"{dir.FullName}\DefaultBuildConfig.cfg");

        string[] args = [$"/installer:TestData\\sci.txt", "/MaxWaitTime:10", "/WhatIf", $"/cfg:{rawPath}", $"/def:{defPath}"];
        Assert.AreEqual(0, BootstrapCerts.Run<BootstrapCerts>(args));
    }

    [TestMethod()]
    public void BootstrapCertsHandlesQuotedPaths()
    {
        string guid = TEST_FOLDER_PREFIX + Guid.NewGuid().ToString();
        var baseDir = new DirectoryInfo(TEMP_DIR);
        var dir = baseDir.CreateSubdirectory(guid);
        Environment.SetEnvironmentVariable("_nttree", dir.FullName);
        Environment.SetEnvironmentVariable("_BuildArch", null);
        Environment.SetEnvironmentVariable("_BuildType", null);
        string rawPath = @$"%temp%\{guid}\TestBuildConfig.cfg";
        string defPath = @$"%temp%\{guid}\DefaultBuildConfig.cfg";
        File.Copy(@"Testdata\TestBuildConfig.cfg", $@"{dir.FullName}\TestBuildConfig.cfg");
        File.Copy(@"Testdata\DefaultBuildConfig.cfg", $@"{dir.FullName}\DefaultBuildConfig.cfg");

        string[] args = [$"/installer:\"TestData\\sci.txt\"", "/MaxWaitTime:10", "/WhatIf", $"/cfg:{rawPath}", $"/def:{defPath}"];
        Assert.AreEqual(0, BootstrapCerts.Run<BootstrapCerts>(args));
    }

    [TestMethod()]
    public void BootstrapCertsHandlesEmptyEnvVars()
    {
        string guid = TEST_FOLDER_PREFIX + Guid.NewGuid().ToString();
        var baseDir = new DirectoryInfo(TEMP_DIR);
        var dir = baseDir.CreateSubdirectory(guid);
        Environment.SetEnvironmentVariable("_nttree", dir.FullName);
        string rawPath = @$"%temp%\{guid}\TestBuildConfig.cfg";
        string defPath = @$"%temp%\{guid}\DefaultBuildConfig.cfg";
        File.Copy(@"Testdata\TestBuildConfig.cfg", $@"{dir.FullName}\TestBuildConfig.cfg");
        File.Copy(@"Testdata\DefaultBuildConfig.cfg", $@"{dir.FullName}\DefaultBuildConfig.cfg");

        string[] args = [$"/installer:\"TestData\\sci.txt\"", "/MaxWaitTime:10", "/WhatIf", $"/cfg:{rawPath}", $"/def:{defPath}"];
        Assert.AreEqual(0, BootstrapCerts.Run<BootstrapCerts>(args));
    }

    [TestMethod()]
    public void BootstrapCertsWhenScaasNotSet()
    {
        string guid = TEST_FOLDER_PREFIX + Guid.NewGuid().ToString();
        var baseDir = new DirectoryInfo(TEMP_DIR);
        var dir = baseDir.CreateSubdirectory(guid);
        Environment.SetEnvironmentVariable("_nttree", dir.FullName);
        string rawPath = @$"%temp%\{guid}\TestBuildSecretsConfig.cfg";
        string defPath = @$"%temp%\{guid}\DefaultBuildConfig.cfg";
        File.Copy(@"Testdata\TestBuildSecretsConfig.cfg", $@"{dir.FullName}\TestBuildSecretsConfig.cfg");
        File.Copy(@"Testdata\DefaultBuildConfig.cfg", $@"{dir.FullName}\DefaultBuildConfig.cfg");

        string[] args = [$"/installer:TestData\\sci.txt", "/MaxWaitTime:10", "/WhatIf", $"/cfg:{rawPath}", $"/def:{defPath}", "/AkvConfigurationName=secretservice.policy.akvconfiguration"];
        Assert.AreEqual(212, BootstrapCerts.Run<BootstrapCerts>(args));
    }

    [TestMethod()]
    public void WriteEvidenceTest()
    {
        DateTime startTime = DateTime.Now;
        string guid = TEST_FOLDER_PREFIX + Guid.NewGuid().ToString();
        var baseDir = new DirectoryInfo(TEMP_DIR);
        string dir = Path.Combine(baseDir.FullName, guid);
        var lastUpdateTokenFolder = new DirectoryInfo(Path.Combine(dir, ".machinedata", BUILD_ARCH + BUILD_TYPE, "signing", "tokens"));
        lastUpdateTokenFolder.Create(directorySecurity: new System.Security.AccessControl.DirectorySecurity());
        string token = Path.Combine(lastUpdateTokenFolder.FullName, "fake.token");
        File.Copy(@"Testdata\fake.token", token);
        File.SetLastWriteTime(token, DateTime.Now);
        Environment.SetEnvironmentVariable("OsBuildToolsRoot", dir);
        string lastUpdateTokenEvidencePath = Path.Combine(dir, "evidence", "signing");
        Environment.SetEnvironmentVariable("_NTTREE", dir);

        // Set up logging and telemetry
        TelemetryConfiguration configuration = new() { ConnectionString = "InstrumentationKey=00000000-0000-0000-0000-000000000000;" };
        EventTypes eventTypes = EventTypes.Verbose;
        using ITelemetryContext telemetry = TelemetryFactory.CreateTelemetryContext(new BootstrapCertsWorkflow(), new BootstrapCertsService(), [
            ApplicationInsightsLogger.BuildConstructor(configuration, eventTypes),
        ]);

        // Setup instance of BSC
        var bsc = new BootstrapCerts()
        {
            Telemetry = telemetry
        };

        bsc.WriteEvidence(startTime);
        Assert.AreEqual(lastUpdateTokenFolder.FullName, bsc.LastUpdateTokenFolderPath);
        Assert.AreEqual(lastUpdateTokenEvidencePath, bsc.LastUpdateTokenEvidenceFolderPath);
        Assert.IsTrue(File.Exists(Path.Combine(lastUpdateTokenEvidencePath, "fake.token")));
    }

    [TestMethod()]
    public void BootstrapCertsCreatesEvidence()
    {
        string guid = TEST_FOLDER_PREFIX + Guid.NewGuid().ToString();
        var baseDir = new DirectoryInfo(TEMP_DIR);
        var dir = baseDir.CreateSubdirectory(guid);
        Environment.SetEnvironmentVariable("_nttree", dir.FullName);
        string rawPath = @$"%temp%\{guid}\TestBuildConfigWithSbom.cfg";
        string defPath = @$"%temp%\{guid}\DefaultBuildConfig.cfg";
        File.Copy(@"Testdata\TestBuildConfigWithSbom.cfg", $@"{dir.FullName}\TestBuildConfigWithSbom.cfg");
        File.Copy(@"Testdata\DefaultBuildConfig.cfg", $@"{dir.FullName}\DefaultBuildConfig.cfg");

        string[] args = [$"/installer:TestData\\sci.txt", "/MaxWaitTime:10", "/WhatIf", $"/cfg:{rawPath}", $"/def:{defPath}"];
        Assert.AreEqual(0, BootstrapCerts.Run<BootstrapCerts>(args));

        // Does not write evidence as it does not run SignCertInstaller during test and tokens are older.
        Assert.IsFalse(Directory.Exists(Path.Combine(dir.FullName, "evidence", "signing")));
        Environment.SetEnvironmentVariable("_nttree", null);
    }

    [TestMethod()]
    public void BootstrapCertsReturnsSCINotFound()
    {
        string guid = TEST_FOLDER_PREFIX + Guid.NewGuid().ToString();
        var baseDir = new DirectoryInfo(TEMP_DIR);
        var dir = baseDir.CreateSubdirectory(guid);
        Environment.SetEnvironmentVariable("_nttree", dir.FullName);
        string rawPath = @$"%temp%\{guid}\TestBuildConfigWithSbom.cfg";
        string defPath = @$"%temp%\{guid}\DefaultBuildConfig.cfg";
        File.Copy(@"Testdata\TestBuildConfigWithSbom.cfg", $@"{dir.FullName}\TestBuildConfigWithSbom.cfg");
        File.Copy(@"Testdata\DefaultBuildConfig.cfg", $@"{dir.FullName}\DefaultBuildConfig.cfg");

        string[] args = ["/MaxWaitTime:10", "/WhatIf", $"/cfg:{rawPath}", $"/def:{defPath}"];
        Assert.AreEqual(205, BootstrapCerts.Run<BootstrapCerts>(args));

        // Does not write evidence as it does not run SignCertInstaller during test and tokens are older.
        Assert.IsFalse(Directory.Exists(Path.Combine(dir.FullName, "evidence", "signing")));
        Environment.SetEnvironmentVariable("_nttree", null);
    }

    [TestMethod()]
    public void BootstrapCertsLoadsDefaultConfigWhenMergedConfigIsLocked()
    {
        string guid = TEST_FOLDER_PREFIX + Guid.NewGuid().ToString();
        var baseDir = new DirectoryInfo(TEMP_DIR);
        var dir = baseDir.CreateSubdirectory(guid);
        Environment.SetEnvironmentVariable("_nttree", dir.FullName);
        string rawPath = @$"%temp%\{guid}\TestBuildConfig.cfg";
        string defPath = @$"%temp%\{guid}\DefaultBuildConfig.cfg";
        File.Copy(@"Testdata\TestBuildConfig.cfg", $@"{dir.FullName}\TestBuildConfig.cfg");
        File.Copy(@"Testdata\DefaultBuildConfig.cfg", $@"{dir.FullName}\DefaultBuildConfig.cfg");

        using var fs = new FileStream(Environment.ExpandEnvironmentVariables(rawPath), FileMode.Open,
            FileAccess.ReadWrite, FileShare.None);
        var timer = new Stopwatch();
        timer.Start();
        string[] args = [$"/installer:TestData\\sci.txt", "/MaxWaitTime:2", "/WhatIf", $"/cfg:{rawPath}", $"/def:{defPath}"];
        Assert.AreEqual(0, BootstrapCerts.Run<BootstrapCerts>(args));
        var elapsedSeconds = timer.Elapsed.Seconds;
        Assert.IsTrue(elapsedSeconds >= 2, $"Elapsed Seconds {elapsedSeconds}");
        timer.Stop();
        Environment.SetEnvironmentVariable("_nttree", null);
    }

    [TestMethod()]
    public void BootstrapCertsLoadsTestBuildConfigWithMaxTimeOut()
    {
        string guid = TEST_FOLDER_PREFIX + Guid.NewGuid().ToString();
        var baseDir = new DirectoryInfo(TEMP_DIR);
        var dir = baseDir.CreateSubdirectory(guid);
        Environment.SetEnvironmentVariable("_nttree", dir.FullName);
        string rawPath = @$"%temp%\{guid}\TestBuildConfig.cfg";
        string defPath = @$"%temp%\{guid}\DefaultBuildConfig.cfg";
        File.Copy(@"Testdata\DefaultBuildConfig.cfg", $@"{dir.FullName}\DefaultBuildConfig.cfg");
        Thread t = new(() =>
        {
            Thread.Sleep(1000);
            File.Copy(@"Testdata\TestBuildConfig.cfg", $@"{dir.FullName}\TestBuildConfig.cfg");
        });
        t.Start();
        string[] args = [$"/installer:TestData\\sci.txt", "/MaxWaitTime:2", "/WhatIf", $"/cfg:{rawPath}", $"/def:{defPath}"];
        Assert.AreEqual(0, BootstrapCerts.Run<BootstrapCerts>(args));
        Environment.SetEnvironmentVariable("_nttree", null);
    }

    [TestMethod()]
    public void BootstrapCertsLoadsDefaultBuildConfigWithoutMaxTimeOut()
    {
        string guid = TEST_FOLDER_PREFIX + Guid.NewGuid().ToString();
        var baseDir = new DirectoryInfo(TEMP_DIR);
        var dir = baseDir.CreateSubdirectory(guid);
        Environment.SetEnvironmentVariable("_nttree", dir.FullName);
        string rawPath = @$"%temp%\{guid}\TestBuildConfig.cfg";
        string defPath = @$"%temp%\{guid}\DefaultBuildConfig.cfg";
        File.Copy(@"Testdata\DefaultBuildConfig.cfg", $@"{dir.FullName}\DefaultBuildConfig.cfg");
        Thread t = new(() =>
        {
            Thread.Sleep(1000);
            File.Copy(@"Testdata\TestBuildConfig.cfg", $@"{dir.FullName}\TestBuildConfig.cfg");
        });
        t.Start();
        string[] args = [$"/installer:TestData\\sci.txt", "/MaxWaitTime:0", "/WhatIf", $"/cfg:{rawPath}", $"/def:{defPath}"];
        Assert.AreEqual(0, BootstrapCerts.Run<BootstrapCerts>(args));
        Environment.SetEnvironmentVariable("_nttree", null);
    }

    [TestMethod]
    public void NoSigningPolicyCausesEarlyExit()
    {
        using TelemetryConfiguration configuration = new();
        ITelemetryContext context = TelemetryFactory.CreateTelemetryContext(new BootstrapCertsWorkflow(), new BootstrapCertsService(), [
            ApplicationInsightsLogger.BuildConstructor(configuration)
        ]);

        var host = new BootstrapCerts()
        {
            MergedConfigFiles = ["Testdata\\NoSignConfig.cfg"],
            DefaultConfigFile = "Testdata\\DefaultBuildConfig.cfg",
            Telemetry = context
        };
        _ = host.ProcessBuildConfig();
        Assert.AreEqual(ExitReason.PolicyNoSigning, host.Summary.Reason);
    }

    [TestMethod()]
    public void LoadPropsFromConfigFileLoadsSingle()
    {
        var host = LoadHost("DefaultConfigFile", "TestData\\GoodPropConfig.cfg");
        string expected = Environment.ExpandEnvironmentVariables(@"c:\some\file.config");
        Assert.AreEqual(expected, host.DefaultConfigFile);
    }

    [TestMethod()]
    public void LoadPropsFromConfigFileLoadsArray()
    {
        var host = LoadHost("MergedConfigFiles", "TestData\\GoodPropConfig.cfg");
        int expected = 3;
        Assert.AreEqual(expected, host.MergedConfigFiles.Length);
    }

    [TestMethod()]
    public void LoadPropsFromConfigFileLoadsMultiple()
    {
        var host = LoadHost("File", "TestData\\GoodPropConfig.cfg", true);
        Assert.AreEqual(3, host.MergedConfigFiles.Length);

        string expected = Environment.ExpandEnvironmentVariables(@"c:\some\file.config");
        Assert.AreEqual(expected, host.DefaultConfigFile);

        Assert.IsNull(host.Installer, "The property 'Installer' was not passed to the PropertyLoader, so its value should be null.");
    }

    /// <summary>
    /// Creates an InstallTarget object with a specified property or properties loaded either from the default settings or from a config file.
    /// </summary>
    /// <param name="propName">The name of the property to load, or partial name match if multiProp is set to true.</param>
    /// <param name="configFile">The path to a config file to load properties from.
    /// <param name="multiProp">True to return entries on a partial name match. Otherwise only returns a single property.</param>
    /// <returns></returns>
    public static BootstrapCerts LoadHost(string propName, string configFile, bool multiProp = false)
    {
        var host = new BootstrapCerts();
        var allProps = host.GetType().GetProperties();
        var props = multiProp ? allProps.Where(p => p.Name.Contains(propName)).ToList() : allProps.Where(p => p.Name.EqualsIgnoreCase(propName)).ToList();
        host.LoadPropsFromConfigFile(new BuildConfig(configFile), props);
        return host;
    }

    [TestMethod()]
    public void IsCurrentWith_ReturnsFalseWhenComparingNonNumeric()
        => Assert.IsFalse(BootstrapCerts.IsCurrentWith("1.2.3", "1.2.3x"));

    [TestMethod()]
    public void IsCurrentWith_ReturnsCorrectWhenNumbersResolveBeforeNonNumeric()
        => Assert.IsTrue(BootstrapCerts.IsCurrentWith("1.2.33.4", "1.2.34.splat"),
           "Should return true when higher than min version, even if followed by invalid characters.");

    [TestMethod]
    public void IsCurrentWith_CorrectOnExpectedFormat()
    {
        Assert.IsTrue(BootstrapCerts.IsCurrentWith("1.2.33", "1.2.34"), "Should return true when higher than min version.");
        Assert.IsTrue(BootstrapCerts.IsCurrentWith("1.2.33", "1.2.33"), "Should return true when equal to min version.");
        Assert.IsFalse(BootstrapCerts.IsCurrentWith("1.2.33", "1.2.30"), "Should return false when lower than min version.");
    }

    [TestMethod]
    public void IsCurrentWith_CorrectOnMismatchedLength()
    {
        Assert.IsTrue(BootstrapCerts.IsCurrentWith("1.2.33", "1.2.33.45"), "Should return true when equal and longer than min version.");
        Assert.IsFalse(BootstrapCerts.IsCurrentWith("1.2.33", "1.2"), "Should return false when equal and shorter than min version.");
        Assert.IsFalse(BootstrapCerts.IsCurrentWith("1.2.33", "1.2.30.45"), "Should return false when lower but longer than min version.");
    }

    /// <summary>
    /// Added this so I could easily get the help contents for the README.md file.
    /// </summary>
    [TestMethod]
    [TestCategory("Main")]
    public void MainTest_TestHelp()
    {
        string[] args =
        [
            $"/help",
        ];
        Assert.AreEqual(OptionsParser.ExitCode_HelpRequested, BootstrapCerts.Run<BootstrapCerts>(args));
    }
}
