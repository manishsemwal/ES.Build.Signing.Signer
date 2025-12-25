// <copyright file="InitializerTests.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.SignCertInstaller.Tests;

using ES.Build.Signing.SignCertInstaller.Types;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Class used to test command line parser and AppSettings initialization
/// </summary>
[TestClass]
public sealed class InitializerTests
{
    /// <summary>
    /// Test to verify setting basic app settings
    /// </summary>
    [TestMethod]
    public void SetAppSettingsSetsInstance()
    {
        string testValue = nameof(testValue);
        string[] args =
        [
            $"/{nameof(AppSettings.OsgWiki)}", testValue
        ];

        Initializer.SetAppSettings(args);

        Assert.AreEqual(testValue, AppSettings.Instance.OsgWiki);
    }

    /// <summary>
    /// Test to verify we can pass in arrays in expected ConfigurationBuilder format
    /// </summary>
    [TestMethod]
    public void SetArraysUsingIndex()
    {
        string[] args =
        [
            $"/{nameof(AppSettings.TelemetryConnectionString)}=disabled", // disable telemetry
            $"/{nameof(AppSettings.Request)}:0=TestPath1",
            $"/{nameof(AppSettings.Request)}:1=TestPath2",
            $"/{nameof(AppSettings.UpdateTestCertificatesInPlace)}",
        ];

        Initializer.SetAppSettings(args);

        Assert.AreEqual("disabled", AppSettings.Instance.TelemetryConnectionString);
        Assert.AreEqual("TestPath1", AppSettings.Instance.Request[0]);
        Assert.AreEqual("TestPath2", AppSettings.Instance.Request[1]);
        Assert.AreEqual(true, AppSettings.Instance.UpdateTestCertificatesInPlace);
    }

    /// <summary>
    /// Test to verify we can pass in single value for array
    /// and tests boolean setting when value is not specified
    /// </summary>
    [TestMethod]
    public void SetArraysSingle()
    {
        string[] args =
        [
            $"/{nameof(AppSettings.TelemetryConnectionString)}=disabled", // disable telemetry
            $"/{nameof(AppSettings.Request)}=TestPath1",
            $"/{nameof(AppSettings.UpdateTestCertificatesInPlace)}",
        ];

        Initializer.SetAppSettings(args);

        Assert.AreEqual("disabled", AppSettings.Instance.TelemetryConnectionString);
        Assert.AreEqual("TestPath1", AppSettings.Instance.Request[0]);
        Assert.AreEqual(1, AppSettings.Instance.Request.Length);
        Assert.AreEqual(true, AppSettings.Instance.UpdateTestCertificatesInPlace);
    }

    /// <summary>
    /// Test to verify we can pass in array comma delimited Separated
    /// </summary>
    [TestMethod]
    public void SetArraysCommaSeparated()
    {
        string[] args =
        [
            $"/{nameof(AppSettings.TelemetryConnectionString)}=disabled", // disable telemetry
            $"/{nameof(AppSettings.Request)}=TestPath1,TestPath2",
        ];

        Initializer.SetAppSettings(args);

        Assert.AreEqual("disabled", AppSettings.Instance.TelemetryConnectionString);
        Assert.AreEqual("TestPath1", AppSettings.Instance.Request[0]);
        Assert.AreEqual("TestPath2", AppSettings.Instance.Request[1]);

#pragma warning disable CS0618 // Type or member is obsolete
        Assert.IsNull(AppSettings.Instance.KeyVaultSetsConfiguration);
#pragma warning restore CS0618 // Type or member is obsolete
    }

    /// <summary>
    /// Test to verify we can pass in array semicolon delimited Separated
    /// </summary>
    [TestMethod]
    public void SetArraysSemiColonSeparated()
    {
        string[] args =
        [
            $"/{nameof(AppSettings.TelemetryConnectionString)}=disabled", // disable telemetry
            $"/{nameof(AppSettings.Request)}=TestPath1;TestPath2",
            $"/{nameof(AppSettings.UpdateTestCertificatesInPlace)}=true",
        ];

        Initializer.SetAppSettings(args);

        Assert.AreEqual("disabled", AppSettings.Instance.TelemetryConnectionString);
        Assert.AreEqual("TestPath1", AppSettings.Instance.Request[0]);
        Assert.AreEqual("TestPath2", AppSettings.Instance.Request[1]);
        Assert.AreEqual(true, AppSettings.Instance.UpdateTestCertificatesInPlace);
    }

    /// <summary>
    /// Test to verify we can pass in legacy AppSettings.KeyVaultSetsConfiguration array
    /// and have it converted to AppSettings.Request
    /// </summary>
    [TestMethod]
    public void SetArraysLegacyRequestFile()
    {
#pragma warning disable CS0618 // Type or member is obsolete
        // KeyVaultSetsConfiguration is legacy way to set Request files
        // Expect KeyVaultSetsConfiguration to alias to Request and set that collection
        string[] args =
        [
            $"/{nameof(AppSettings.TelemetryConnectionString)}=disabled", // disable telemetry
            $"/{nameof(AppSettings.KeyVaultSetsConfiguration)}=TestPath1;TestPath2",
            $"/{nameof(AppSettings.UpdateTestCertificatesInPlace)}=true",
        ];

        Initializer.SetAppSettings(args);

        Assert.AreEqual("disabled", AppSettings.Instance.TelemetryConnectionString);
        Assert.AreEqual("TestPath1", AppSettings.Instance.Request[0]);
        Assert.AreEqual("TestPath2", AppSettings.Instance.Request[1]);
        Assert.IsNull(AppSettings.Instance.KeyVaultSetsConfiguration);
        Assert.AreEqual(true, AppSettings.Instance.UpdateTestCertificatesInPlace);
#pragma warning restore CS0618 // Type or member is obsolete
    }

    /// <summary>
    /// Test to verify we can pass in legacy AppSettings.KeyVaultSetsConfiguration single value
    /// and have it converted to AppSettings.Request
    /// </summary>
    [TestMethod]
    public void SetArraysLegacyRequestFileSingle()
    {
        // KeyVaultSetsConfiguration is legacy way to set Request files
        // Expect KeyVaultSetsConfiguration to alias to Request and set that collection
#pragma warning disable CS0618 // Type or member is obsolete
        string[] args =
        [
            $"/{nameof(AppSettings.KeyVaultSetsConfiguration)}=TestPath1",
        ];
#pragma warning restore CS0618 // Type or member is obsolete

        Initializer.SetAppSettings(args);

        Assert.AreEqual("TestPath1", AppSettings.Instance.Request[0]);
        Assert.AreEqual(1, AppSettings.Instance.Request.Length);
    }
}