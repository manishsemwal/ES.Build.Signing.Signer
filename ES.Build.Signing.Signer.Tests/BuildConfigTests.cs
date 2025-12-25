// <copyright file="BuildConfigTests.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Signer.Tests;

/// <summary>
/// Build configurations parse tests.
/// </summary>
[TestClass]
public class BuildConfigTests : TestBase
{
    [TestMethod]
    public void TestGetConfig()
    {
        string buildConfig = Path.Combine(TestContext!.TestRunDirectory, "build-test.config");
        File.WriteAllText(buildConfig, "signing.policy.name=flight");

        string cacheConfig = Path.Combine(TestContext!.TestRunDirectory, "cache-test.config");
        File.WriteAllText(cacheConfig, "signing.tarvalon.cache.enabled=true");

        BuildConfig config = new([buildConfig, cacheConfig]);
        Assert.AreEqual("flight", config.TryGetConfig("signing.policy.name"));
        Assert.AreEqual("flight", config.TryGetConfig("signing.policy.name", "default-value-not-used"));
        Assert.AreEqual("true", config.TryGetConfig("signing.tarvalon.cache.enabled"));
        Assert.AreEqual(null, config.TryGetConfig("random"));
        Assert.AreEqual("default-value-returned", config.TryGetConfig("random", "default-value-returned"));
    }

    [TestMethod]
    public void TestGetSigningConfigs()
    {
        string buildConfig = Path.Combine(TestContext!.TestRunDirectory, "build-test.config");
        KVP[] expectedConfigEntries =
        [
            new ("signing.policy.name", "flight"),
            new ("signing.tarvalon.cache.enabled", "true"),
            new ("signing.prss.esrpclientauthjson", "auth.json"),
            new ("prssimulation.minmilliseconds", "0"),
        ];
        File.WriteAllText(buildConfig, string.Join(Environment.NewLine, expectedConfigEntries.Select(c => $"{c.Key}={c.Value}")));

        BuildConfig config = new([buildConfig]);
        KVP[] result = config.GetSigningConfigs().ToArray();

        KVP[] configEntryIgnored = [new("prssimulation.minmilliseconds", "0")];
        CollectionAssert.AreEqual(expectedConfigEntries.Except(configEntryIgnored).ToArray(), result);
    }

    [TestMethod]
    public void TestConfigParsedWithIncorrectEntry()
    {
        string buildConfig = Path.Combine(TestContext!.TestRunDirectory, "build-test.config");
        File.WriteAllText(buildConfig, "signing.policy.name");

        BuildConfig config = new([buildConfig]);
        Assert.IsNull(config.TryGetConfig("signing.policy.name"));
        Assert.IsNull(config.TryGetConfig(null));
        Assert.IsNull(config.TryGetConfig("  "));
    }

    [DataRow(new string[] { @"path\to\config" })]
    [DataRow(new string[] { @"path\to\config", null }, DisplayName = $"{nameof(TestLoadConfig_WhenConfigFileNotAvailable)}")]
    [DataRow(null)]
    [TestMethod]
    public void TestLoadConfig_WhenConfigFileNotAvailable(string[]? configs)
    {
        BuildConfig config = new(configs);
        Assert.IsTrue(config.IsEmpty);
    }
}
