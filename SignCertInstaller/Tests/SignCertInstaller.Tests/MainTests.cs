// <copyright file="MainTests.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.SignCertInstaller.Tests;

using System;
using ES.Build.Signing.Data;
using ES.Build.Signing.SignCertInstaller.Library.Types;
using ES.Build.Signing.SignCertInstaller.Types;
using Microsoft.VisualStudio.TestTools.UnitTesting;

[TestClass]
[DeploymentItem(EmptyRequestPath)]
[DeploymentItem(ICRequestPath)]
[DeploymentItem(ICRequestNoCachePath)]
public sealed class MainTests
{
    public const string EmptyRequestPath = "TestData\\EmptyRequest.json";
    public const string ICRequestPath = "TestData\\ICRequest.json";
    public const string ICRequestDynamicChainPath = "TestData\\ICRequestDynamicChain.json";
    public const string ICRequestNoCachePath = "TestData\\ICRequestNoCache.json";
    public const string ICRequestSelfSignedPath = "TestData\\ICRequestSelfSigned.json";
    public const string ICRequestSelfSignedSha384Path = "TestData\\ICRequestSelfSignedSha384.json";
    private const string AdminRequiredMessage = "Admin rights required to install certificates";

    [TestMethod]
    public void Main_Help()
    {
        string[] args =
        [
            $"?",
            $"/{nameof(AppSettings.TelemetryConnectionString)}=disabled", // disable telemetry
        ];

        int returnCode = SignCertInstallerMain.Main(args);

        Assert.AreEqual(ReturnCode.Success, (ReturnCode)returnCode);
    }

    [TestMethod]
    [DataRow(ICRequestSelfSignedPath)]
    [DataRow(ICRequestSelfSignedSha384Path)]
    public void Main_EndToEnd_SelfSigned(string requestConfig)
    {
        string[] args =
        [
            $"/{nameof(AppSettings.TelemetryConnectionString)}=disabled", // disable telemetry
            $"/{nameof(AppSettings.Request)}={requestConfig}",
            $"/{nameof(AppSettings.UpdateTestCertificatesInPlace)}=False",
            $"/{nameof(AppSettings.Verbose)}=True"
        ];

        int returnCode = SignCertInstallerMain.Main(args);

        Assert.AreEqual(ReturnCode.Success, (ReturnCode)returnCode);
    }

    [TestMethod]
    public void Main_EndToEnd_NoKeyVaults()
    {
        string[] args =
        [
            $"/{nameof(AppSettings.TelemetryConnectionString)}=disabled", // disable telemetry
            $"/{nameof(AppSettings.Request)}={EmptyRequestPath}",
        ];

        int returnCode = SignCertInstallerMain.Main(args);

        Assert.AreEqual(ReturnCode.Success, (ReturnCode)returnCode);
    }

    [TestMethod]
    public void Main_EndToEnd_NoCache()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("AGENT_NAME")) is false)
        {
            Assert.Inconclusive("Local Test Only: This can't run on ADO Build Agents");
            return;
        }

        string[] args =
        [
            $"/{nameof(AppSettings.TelemetryConnectionString)}=disabled", // disable telemetry
            $"/{nameof(AppSettings.Request)}={ICRequestNoCachePath}",
            $"/{nameof(AppSettings.UpdateTestCertificatesInPlace)}=False",
        ];

        int returnCode = SignCertInstallerMain.Main(args);

        Assert.IsFalse((ReturnCode)returnCode == ReturnCode.RootCertificateNeedElevation, AdminRequiredMessage);

        Assert.AreEqual(ReturnCode.Success, (ReturnCode)returnCode);
    }

    [TestMethod]
    public void Main_EndToEnd_DynamicCertChain()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("AGENT_NAME")) is false)
        {
            Assert.Inconclusive("Local Test Only: This can't run on ADO Build Agents");
            return;
        }

        string[] args =
        [
            $"/{nameof(AppSettings.TelemetryConnectionString)}=disabled", // disable telemetry
            $"/{nameof(AppSettings.Request)}={ICRequestDynamicChainPath}",
            $"/{nameof(AppSettings.UpdateTestCertificatesInPlace)}=False",
        ];

        int returnCode = SignCertInstallerMain.Main(args);

        Assert.IsFalse((ReturnCode)returnCode == ReturnCode.RootCertificateNeedElevation, AdminRequiredMessage);

        Assert.AreEqual(ReturnCode.Success, (ReturnCode)returnCode);
    }

    [TestMethod]
    public void Main_EndToEnd_RazzleLike()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("AGENT_NAME")) is false)
        {
            Assert.Inconclusive("Local Test Only: This can't run on ADO Build Agents");
            return;
        }

        string[] args =
        [
            $"/{nameof(AppSettings.TelemetryConnectionString)}=disabled", // disable telemetry
            $"/{nameof(AppSettings.Request)}={ICRequestPath}",
            $"/{nameof(AppSettings.UpdateTestCertificatesInPlace)}=False",
        ];

        int returnCode = SignCertInstallerMain.Main(args);

        Assert.IsFalse((ReturnCode)returnCode == ReturnCode.RootCertificateNeedElevation, AdminRequiredMessage);

        Assert.AreEqual(ReturnCode.Success, (ReturnCode)returnCode);
    }
}