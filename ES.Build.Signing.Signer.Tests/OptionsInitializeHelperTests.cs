// <copyright file="OptionsInitializeHelperTests.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Signer.Tests;

using System.Reflection;

/// <summary>
/// Tests for OptionsInitializeHelper.
/// </summary>
[TestClass]
public class OptionsInitializeHelperTests : TestBase
{
    // TODO: Enable test once we handle flight and release signing scenarios in WriteExpirationDateCommand.
    [TestMethod]
    public void TestInitializeCacheEnabledOption()
    {
        string buildConfig = Path.Combine(TestContext!.TestRunDirectory, "build-test.config");
        File.WriteAllText(buildConfig, "signing.policy.name=flight");

        string cacheConfig = Path.Combine(TestContext!.TestRunDirectory, "cache-test.config");
        File.WriteAllText(cacheConfig, "signing.tarvalon.cache.enabled=true");

        TestCommandForOptionsInitialization testCmd = new()
        {
            CacheConfigPath = cacheConfig,
            InputBuildConfigs = [buildConfig],
        };

        Assert.IsFalse(testCmd.CacheEnabled);

        OptionsInitializeHelper optionsInitializer = new (testCmd);
        optionsInitializer.InitializeOptionsFromDifferentSources();

        Assert.IsTrue(testCmd.CacheEnabled);
    }

    /// <summary>
    /// Test initializing cache enabled option when overridden in build config.
    /// Value from build config takes precedence over cache config.
    /// </summary>
    [TestMethod]
    public void TestInitializeCacheEnabledOption_WhenOverriddenInBuildConfig()
    {
        string buildConfig = Path.Combine(TestContext!.TestRunDirectory, "build-test.config");
        File.WriteAllText(buildConfig, "signing.policy.name=flight\nsigning.tarvalon.cache.enabled=true");

        string cacheConfig = Path.Combine(TestContext!.TestRunDirectory, "cache-test.config");
        File.WriteAllText(cacheConfig, "signing.tarvalon.cache.enabled=false");

        TestCommandForOptionsInitialization testCmd = new()
        {
            CacheConfigPath = cacheConfig,
            InputBuildConfigs = [buildConfig],
        };

        Assert.IsFalse(testCmd.CacheEnabled);

        OptionsInitializeHelper optionsInitializer = new(testCmd);
        optionsInitializer.InitializeOptionsFromDifferentSources();

        Assert.IsTrue(testCmd.CacheEnabled);
    }

    [TestMethod]
    public void TestInitializationOfStringArray_WhenOverriddenInBuildConfig()
    {
        string buildConfig = Path.Combine(TestContext!.TestRunDirectory, "build-test.config");
        File.WriteAllText(buildConfig, "signing.tarvalon.fileallowlistpaths=ampplarmsha2.xml,iumpparmsha2.xml");

        TestCommandForOptionsInitialization testCmd = new()
        {
            InputBuildConfigs = [buildConfig],
        };

        Assert.IsNull(testCmd.FileAllowListPaths);
        OptionsInitializeHelper optionsInitializer = new(testCmd);
        optionsInitializer.InitializeOptionsFromDifferentSources();

        Assert.IsNotNull(testCmd.FileAllowListPaths);
        Assert.IsTrue(testCmd.FileAllowListPaths.SequenceEqual(["ampplarmsha2.xml", "iumpparmsha2.xml"]));
    }

    [TestMethod]
    public void TestInitializationOfBooleanOption_WhenOverriddenInBuildConfig()
    {
        string buildConfig = Path.Combine(TestContext!.TestRunDirectory, "build-test.config");
        File.WriteAllText(buildConfig, $"signing.tarvalon.IndirectCoseSigning=true{Environment.NewLine}signing.tarvalon.IndirectCoseSigningHashEnvelope=true");
        TestCommandForOptionsInitialization testCmd = new()
        {
            InputBuildConfigs = [buildConfig],
        };

        Assert.IsFalse(testCmd.IndirectCoseSigning);
        Assert.IsFalse(testCmd.IndirectCoseSigningHashEnvelopeFormat);
        OptionsInitializeHelper optionsInitializer = new(testCmd);
        optionsInitializer.InitializeOptionsFromDifferentSources();

        Assert.IsTrue(testCmd.IndirectCoseSigning);
        Assert.IsTrue(testCmd.IndirectCoseSigningHashEnvelopeFormat);
    }

    [TestMethod]
    public void TestInitializationOfIntOption_WhenOverriddenInBuildConfig()
    {
        string buildConfig = Path.Combine(TestContext!.TestRunDirectory, "build-test.config");
        File.WriteAllText(buildConfig, "signing.tarvalon.RetryCount=10");
        TestCommandForOptionsInitialization testCmd = new()
        {
            InputBuildConfigs = [buildConfig],
        };

        Assert.AreEqual(0, testCmd.RetryCount);
        OptionsInitializeHelper optionsInitializer = new(testCmd);
        optionsInitializer.InitializeOptionsFromDifferentSources();

        Assert.AreEqual(10, testCmd.RetryCount);
    }

    /// <summary>
    /// Validates the combination of attributes on OptionsBase properties/options.
    /// </summary>
    [TestMethod]
    public void ValidateOptionsAttributes()
    {
        TestCommandForOptionsInitialization testCmd = new();
        foreach (PropertyInfo propertyInfo in testCmd.GetType().GetProperties())
        {
            NotAnOptionAttribute? notAnOptionAttribute = propertyInfo.GetCustomAttribute<NotAnOptionAttribute>();
            WriteOptionToResponseFileAttribute? writeOptionToResponseFileAttribute = propertyInfo.GetCustomAttribute<WriteOptionToResponseFileAttribute>();
            AliasesAttribute? aliasesAttribute = propertyInfo.GetCustomAttribute<AliasesAttribute>();
            ToolPathOptionAttribute? toolPathOptionAttribute = propertyInfo.GetCustomAttribute<ToolPathOptionAttribute>();

            if (notAnOptionAttribute is not null &&
                (aliasesAttribute is not null || writeOptionToResponseFileAttribute is not null || toolPathOptionAttribute is not null))
            {
                Assert.Fail($"Property '{propertyInfo.Name}' cannot have '{nameof(AliasesAttribute)}', '{nameof(WriteOptionToResponseFileAttribute)}' or '{nameof(ToolPathOptionAttribute)}' with '{nameof(NotAnOptionAttribute)}'.");
            }
        }
    }
}