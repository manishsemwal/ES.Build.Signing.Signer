// ---------------------------------------------------------------------------
// <copyright file="CommandLineBuilderTests.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ---------------------------------------------------------------------------

namespace Microsoft.Internal.Windows.Build.Signing.CertInstallation.Tests;
using Microsoft.VisualStudio.TestTools.UnitTesting;

[TestClass()]
public class CommandLineBuilderTests
{
    private const string GoodConfig = @"Testdata\TestBuildConfig.cfg";
    private const string GoodConfigWithContainmentFlagsConfig = @"Testdata\TestBuildConfigWithContainmentFlags.cfg";
    private const string DefaultConfig = @"Testdata\DefaultBuildConfig.cfg";
    private const string GoodCertAuthConfig = @"Testdata\CertAuthConfig.cfg";
    private const string GoodCertAuthOverrideConfig = @"Testdata\CertAuthOverrideFlagConfig.cfg";
    private const string BlobStorageConfig = @"Testdata\BlobStorageConfig.cfg";
    private const string CleanModeConfig = @"Testdata\CleanModeConfig.cfg";

    private static readonly TelemetryConfiguration Configuration = new() { ConnectionString = "InstrumentationKey=00000000-0000-0000-0000-000000000000;" };
    private static readonly ITelemetryContext Context =
        TelemetryFactory.CreateTelemetryContext(new BootstrapCertsWorkflow(), new BootstrapCertsService(), [
            ApplicationInsightsLogger.BuildConstructor(Configuration, EventTypes.None)
        ]);

    [TestMethod()]
    public void CommandLineBuilderBuildsSimple()
    {
        string[] paths = [GoodConfig];
        var cfg = ConfigLoader.GetBuildConfig(paths, DefaultConfig, 0, Context, out _);
        var builder = new CommandLineBuilder(cfg);
        string result = builder.GetOptions();
        string[] expected = [
                @"/KeyVaultSetsConfiguration=testdata\file1.config",
                @"/TenantName=pme",
            ];
        foreach (var item in expected)
        {
            StringAssert.Contains(result, item);
        }
    }

    [TestMethod()]
    public void CommandLineBuilderBuildSecretsServiceList()
    {
        string config = @"Testdata\TestBuildConfigWithSecretsAkvList.cfg";
        string[] paths = [config];
        var cfg = ConfigLoader.GetBuildConfig(paths, DefaultConfig, 0, Context, out _);
        var builder = new CommandLineBuilder(cfg, "secretsservice.policy.akvconfiguration");
        string result = builder.GetOptions();
        string[] expected = [
                @"/KeyVaultSetsConfiguration=d:\secretsfile1.config,d:\secretsfile2.config",
                @"/TenantName=pme",
            ];
        foreach (var item in expected)
        {
            StringAssert.Contains(result, item);
        }
    }

    [TestMethod()]
    public void CommandLineBuilderBuildAkvConfigurationNames()
    {
        string config = @"Testdata\TestBuildConfigWithSecretsAkvList.cfg";
        string[] paths = [config];
        var cfg = ConfigLoader.GetBuildConfig(paths, DefaultConfig, 0, Context, out _);
        var builder = new CommandLineBuilder(cfg, buildAkvConfigurationNames: ["signing.policy.akvconfiguration", "secretsservice.policy.akvconfiguration"]);
        string result = builder.GetOptions();
        string[] expected = [
                @"/KeyVaultSetsConfiguration=testdata\file1.config,d:\secretsfile1.config,d:\secretsfile2.config",
                @"/TenantName=pme",
            ];
        foreach (var item in expected)
        {
            StringAssert.Contains(result, item);
        }
    }

    [TestMethod()]
    public void CommandLineBuilderBuildSecretsServiceEmptyList()
    { 
        string config = @"Testdata\TestBuildConfigWithSecretsAkvEmptyList.cfg";
        string[] paths = [config];
        var cfg = ConfigLoader.GetBuildConfig(paths, DefaultConfig, 0, Context, out _);
        var builder = new CommandLineBuilder(cfg);
        string result = builder.GetOptions();
        string[] expected = [
                @"/KeyVaultSetsConfiguration=testdata\file1.config",
                @"/TenantName=pme",
            ];
        foreach (var item in expected)
        {
            StringAssert.Contains(result, item);
        }
    }

    [TestMethod()]
    public void CommandLineBuilderBuildSecretsServiceConfig()
    {
        string config = @"Testdata\TestBuildConfigWithSecretsAkv.cfg";
        string[] paths = [config];
        var cfg = ConfigLoader.GetBuildConfig(paths, DefaultConfig, 0, Context, out _);
        var builder = new CommandLineBuilder(cfg);
        string result = builder.GetOptions();
        string[] expected = [
                @"/KeyVaultSetsConfiguration=testdata\file1.config",
                @"/TenantName=pme",
            ];
        foreach (var item in expected)
        {
            StringAssert.Contains(result, item);
        }
    }

    [TestMethod()]
    [ExpectedException(typeof(BuildConfigurationException))]
    public void CommandLineBuilderBuildSecretsServiceListDoesNotExist()
    {
        string config = @"Testdata\TestBuildConfigWithSecretsAkvDoesnotExist.cfg";
        string[] paths = [config];
        var cfg = ConfigLoader.GetBuildConfig(paths, DefaultConfig, 0, Context, out _);
        var builder = new CommandLineBuilder(cfg, "secretsservice.policy.akvconfiguration");
        string result = builder.GetOptions();
    }

    [TestMethod()]
    public void CommandLineBuilderHandlesBooleans()
    {
        string[] paths = [GoodCertAuthConfig];
        var cfg = ConfigLoader.GetBuildConfig(paths, DefaultConfig, 0, Context, out _);
        var builder = new CommandLineBuilder(cfg);
        string result = builder.GetOptions();
        StringAssert.Contains(result, @"/OfficialBuild");
        Assert.IsFalse(result.Contains("OfficialBuild="));
    }

    [TestMethod()]
    public void CommandLineBuilderHandlesBooleanFalse()
    {
        string[] paths = [GoodCertAuthConfig];
        var cfg = ConfigLoader.GetBuildConfig(paths, DefaultConfig, 0, Context, out _);
        var builder = new CommandLineBuilder(cfg);
        string result = builder.GetOptions();
        StringAssert.Contains(result, @" /UpdateTestCertificatesInPlace");
        Assert.IsTrue(result.Contains("/UpdateTestCertificatesInPlace=false"));
    }

    [TestMethod()]
    public void CommandLineBuilderBuildsCertAuth()
    {
        string[] paths = [GoodCertAuthConfig];
        var cfg = ConfigLoader.GetBuildConfig(paths, DefaultConfig, 0, Context, out _);
        var builder = new CommandLineBuilder(cfg);
        string result = builder.GetOptions();
        string[] expected = [
                @"/KeyVaultSetsConfiguration=testdata\file1.config",
                @"/AuthCertSubjectName=certsubject",
                @"/AuthCertStoreName=My",
                @"/AuthCertStoreLocation=CurrentUser"
            ];
        foreach (var item in expected)
        {
            StringAssert.Contains(result, item);
        }
    }

    [TestMethod()]
    public void CommandLineBuilderBuildsCertAuthWithOverrideFlag()
    {
        string[] paths = [GoodCertAuthOverrideConfig];
        var cfg = ConfigLoader.GetBuildConfig(paths, DefaultConfig, 0, Context, out _);
        var builder = new CommandLineBuilder(cfg);
        string result = builder.GetOptions();
        string[] expected = [
                @"/KeyVaultSetsConfiguration=testdata\file1.config",
                @"/AuthCertSubjectName=certsubject",
                @"/AuthCertStoreName=My",
                @"/AuthCertStoreLocation=CurrentUser",
                @"/OverrideRequestConfigAuthSettings"
            ];
        foreach (var item in expected)
        {
            StringAssert.Contains(result, item);
        }
    }

    [TestMethod()]
    public void CommandLineBuilderBlobStorageFlag()
    {
        string[] paths = [BlobStorageConfig];
        var cfg = ConfigLoader.GetBuildConfig(paths, DefaultConfig, 0, Context, out _);
        var builder = new CommandLineBuilder(cfg);
        string result = builder.GetOptions();
        string[] expected = [
                @"/KeyVaultSetsConfiguration=testdata\file1.config",
                @"/AuthCertSubjectName=certsubject",
                @"/AuthCertStoreName=My",
                @"/AuthCertStoreLocation=CurrentUser",
                @"/BlobStorageToken=token123"
            ];
        foreach (var item in expected)
        {
            StringAssert.Contains(result, item);
        }
    }

    [TestMethod]
    public void CommandLineBuilderHandlesCleanMode()
    {
        string[] paths = [CleanModeConfig];
        var cfg = ConfigLoader.GetBuildConfig(paths, DefaultConfig, 0, Context, out _);
        var builder = new CommandLineBuilder(cfg);
        string result = builder.GetOptions();
        StringAssert.Contains(result, @"/Clean");
        Assert.IsFalse(result.Contains("Clean="));
    }

    [TestMethod]
    [ExpectedException(typeof(BuildConfigurationException))]
    public void CommandLineBuilderWithEmptyList()
    {
        string[] paths = [CleanModeConfig];
        var cfg = ConfigLoader.GetBuildConfig(paths, DefaultConfig, 0, Context, out _);
        cfg.SetConfigValue("test.path.akvconfiguration", "TestData\\secretsAkvEmpty.list");
        var builder = new CommandLineBuilder(cfg, "test.path.akvconfiguration");
    }

    [TestMethod]
    [ExpectedException(typeof(BuildConfigurationException))]
    public void CommandLineBuilderWithArbitraryOverride()
    {
        string[] paths = [CleanModeConfig];
        var cfg = ConfigLoader.GetBuildConfig(paths, DefaultConfig, 0, Context, out _);
        cfg.SetConfigValue("test.path.akvconfiguration", "notthenormalfile.json");
        var builder = new CommandLineBuilder(cfg, "test.path.akvconfiguration");
        string result = builder.GetOptions();
        StringAssert.Contains(result, @"/KeyVaultSetsConfiguration=notthenormalfile.json");
    }

    [TestMethod]
    public void TestContainmentFlags()
    {
        string[] paths = [GoodConfigWithContainmentFlagsConfig];
        var cfg = ConfigLoader.GetBuildConfig(paths, DefaultConfig, 0, Context, out _);
        var builder = new CommandLineBuilder(cfg);
        string result = builder.GetOptions();
        string[] expected = [
                @"/KeyVaultSetsConfiguration=testdata\file1.config",
                @"/TenantName=pme",
                @"--Flags:FLAGA=valueA",
                @"--Flags:FLAGB=valueB",
                @"--Flags:FLAGC=valueC",
            ];
        foreach (var item in expected)
        {
            StringAssert.Contains(result, item);
        }
    }
}
