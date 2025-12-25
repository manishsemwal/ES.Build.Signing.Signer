// ---------------------------------------------------------------------------
// <copyright file="ConfigLoaderTests.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ---------------------------------------------------------------------------

namespace Microsoft.Internal.Windows.Build.Signing.CertInstallation.Tests;

[TestClass()]
public class ConfigLoaderTests
{
    private const string GoodConfig = @"Testdata\TestBuildConfig.cfg";
    private const string GoodConfig2 = @"Testdata\TestBuildConfig2.cfg";
    private const string BadConfig = @"Testdata\BadBuildConfig.cfg";
    private const string GoodCertAuthConfig = @"Testdata\CertAuthConfig.cfg";
    private const string BadCertAuthConfig = @"Testdata\BadCertAuthConfig.cfg";
    private const string BadCertAuthOverrideConfig = @"Testdata\BadCertAuthOverrideConfig.cfg";
    private const string DefaultConfig = @"Testdata\DefaultBuildConfig.cfg";
    private const string GoodConfigValue = @"c:\file1.config";
    private const string DefaultConfigValue = @"c:\default.config";
    private const string AkvConfigurationField = @"signing.policy.akvconfiguration";

    private static readonly TelemetryConfiguration Configuration = new() { ConnectionString = "InstrumentationKey=00000000-0000-0000-0000-000000000000;" };
    private readonly ITelemetryContext Context = 
        TelemetryFactory.CreateTelemetryContext(new BootstrapCertsWorkflow(), new BootstrapCertsService(), [
            ApplicationInsightsLogger.BuildConstructor(Configuration)
    ]);

    [TestMethod()]
    public void GetBuildConfigLoadsFirstValid()
    {
        string[] paths = [BadConfig, GoodConfig, GoodConfig2];
        var cfg = ConfigLoader.GetBuildConfig(paths, DefaultConfig, 0, Context, out _);
        string expected = GoodConfigValue;
        Equals(expected, cfg.GetConfig(AkvConfigurationField));
    }

    [TestMethod()]
    public void GetBuildConfigLoadsDefaultOnTimeout()
    {
        string[] paths = [@"NoFilesHere.cfg", @"NoReally.cfg", @"NotHome.cfg"];
        var cfg = ConfigLoader.GetBuildConfig(paths, DefaultConfig, 2, Context, out _);
        string expected = DefaultConfigValue;
        Equals(expected, cfg.GetConfig(AkvConfigurationField));
    }

    [TestMethod()]
    public void GetBuildConfigLoadsValidWithinWaitTime()
    {
        // Do a bit of reflection to load the assembly so it doesn't cause a race condition
        _ = typeof(ConfigLoader).GetProperties();

        // Asynchronously copy a build config to a temporary path after a delay
        string file = GetRandomPath();
        string[] paths = [file];
        Task t = StartDelayCopy(file, 2000);

        // Before the file arrives, start monitoring for it and load the result
        var cfg = ConfigLoader.GetBuildConfig(paths, DefaultConfig, 6, Context, out _);

        // Make sure copy is complete and remove the temporary file
        Cleanup(file, t);

        // We should have the value from the copied file and not the default
        string expected = GoodConfigValue;
        Equals(expected, cfg.GetConfig(AkvConfigurationField));
    }

    [TestMethod()]
    public void GetBuildConfigProvidesNonRedundantWarnings()
    {
        // Asynchronously copy a build config to a temporary path after a delay
        string goodFile = GetRandomPath();
        string badFile = GetRandomPath();
        string[] paths = [goodFile, badFile];

        // Load the bad config ahead of time
        File.Copy(BadConfig, badFile);

        // Wait to load the good config file
        Task t = StartDelayCopy(goodFile, 3000);

        // Before the file arrives, start monitoring for it and load the result
        BuildConfig cfg = ConfigLoader.GetBuildConfig(paths, DefaultConfig, 2, Context, out List<KVP> warning);

        // Make sure copy is complete and remove the temporary files
        Cleanup(goodFile, t);
        Cleanup(badFile, t);

        // We should one KVP for each of FileNotFound, InvalidFile, FileLocked, and MissingValues, each with a single entry
        Assert.AreEqual(3, warning.Count);
        foreach (var kvp in warning)
        {
            Assert.IsNotNull(kvp.Value);
            Assert.IsTrue(kvp.Value.Length > 0, $"'{kvp.Key}' has no values set.");
            Assert.AreEqual(0, kvp.Value.Count(c => c == ','), $"'{kvp.Key}' has multiple values set: {kvp.Value}");
        }
    }

    [TestMethod()]
    public void LoadIfValidLoadsOnAuthCertParams()
    {
        try
        {
            ConfigLoader.LoadIfValid(GoodCertAuthConfig);
        }
        catch (Exception ex)
        {
            Assert.Fail(ex.Message);
        }
    }

    [TestMethod()]
    public void LoadIfValidThowsOnPartialCertParams()
    {
        var ex = Assert.ThrowsException<BuildConfigurationException>(() => _ = ConfigLoader.LoadIfValid(BadCertAuthConfig));
        StringAssert.Contains(ex.Message, "AuthCertStoreLocation");
    }

    [TestMethod()]
    public void LoadIfValidThowsOnPartialCertParamsWithAuthOverride()
    {
        var ex = Assert.ThrowsException<BuildConfigurationException>(() => _ = ConfigLoader.LoadIfValid(BadCertAuthOverrideConfig));
        StringAssert.Contains(ex.Message, "AuthCertStoreLocation");
    }

    static Task StartDelayCopy(string file, int milliseconds)
    {
        var t = Task.Run(() =>
        {
            Thread.Sleep(milliseconds);
            File.Copy(GoodConfig, file);
        });
        Assert.IsFalse(File.Exists(file), "The file to wait for is already there.");
        return t;
    }

    static void Cleanup(string file, Task t)
    {
        t.Wait(3000);
        if (File.Exists(file))
        {
            File.Delete(file);
        }
    }

    static string GetRandomPath() => Path.Combine(Environment.GetEnvironmentVariable("temp"), Guid.NewGuid().ToString() + ".config");
}
