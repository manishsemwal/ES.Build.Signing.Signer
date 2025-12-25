// <copyright file="TestCertificateInfoProviderTests.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.SignCertInstaller.Tests;

using System;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Xml;
using Autofac.Extras.Moq;
using ES.Build.Signing.SignCertInstaller.Implementations;
using ES.Build.Signing.SignCertInstaller.Tests.Utilities;
using ES.Build.Signing.SignCertInstaller.Types;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TDK;
using TDK.Tests.Fake;

[TestClass]
[DeploymentItem("TestData\\CertificateInfo.xml")]
[DeploymentItem("TestData\\CertificateInfoCorrupted.xml")]
public sealed class TestCertificateInfoProviderTests
{
    private const string CertXmlThumbprint = "58F476044BE54A42D1CBF04D725EB92385DEFF0A";
    private const string CertInfoFileName = "CertificateInfo.xml";
    private const string CertInfoCorrputedFileName = "CertificateInfoCorrupted.xml";
    private const string TestDataDirectory = "TestData";

    private AppSettings GetAppSettings(string differentiator) => new()
    {
        CertificateInfosLocation = Path.Combine(TestDataDirectory, differentiator, "source"),
        UpdatedCertificateInfosLocation = Path.Combine(TestDataDirectory, differentiator, "updated"),
        FailedCertificateInfosLocation = Path.Combine(TestDataDirectory, differentiator, "failed")
    };

    private TestCertificateInfoProvider CreateTestCertificateInfoProvider(
        out (AppSettings settings, FakeTelemetryLogger logger) objects,
        bool updateInPlace = false,
        [CallerMemberName] string testName = "UnknownTest")
    {
        AutoMock mock = AutoMock.GetLoose();

        AppSettings appSettings = GetAppSettings(testName);
        appSettings.UpdateTestCertificatesInPlace = updateInPlace;
        mock.Provide(appSettings);

        FakeTelemetryLogger logger = FakeTelemetryContext.CreateLogger();
        using ITelemetryContext telemetryContext = FakeTelemetryContext.CreateContext(logger);
        mock.Provide(telemetryContext);

        // copy test files
        Directory.CreateDirectory(appSettings.CertificateInfosLocation);
        Directory.CreateDirectory(appSettings.UpdatedCertificateInfosLocation);
        Directory.CreateDirectory(appSettings.FailedCertificateInfosLocation);
        File.Copy(
            Path.Combine(TestDataDirectory, CertInfoFileName),
            Path.Combine(appSettings.CertificateInfosLocation, CertInfoFileName),
            overwrite: true
        );
        File.Copy(
            Path.Combine(TestDataDirectory, CertInfoCorrputedFileName),
            Path.Combine(appSettings.CertificateInfosLocation, CertInfoCorrputedFileName),
            overwrite: true
        );

        // delete files that might be left over from previous runs
        File.Delete(Path.Combine(appSettings.UpdatedCertificateInfosLocation, CertInfoFileName));
        File.Delete(Path.Combine(appSettings.UpdatedCertificateInfosLocation, CertInfoCorrputedFileName));

        foreach (string fileName in Directory.EnumerateFiles(appSettings.FailedCertificateInfosLocation))
        {
            File.Delete(fileName);
        }

        TestCertificateInfoProvider provider = mock.Create<TestCertificateInfoProvider>();

        objects = (appSettings, logger);

        return provider;
    }

    private void DeleteIfPresent(string file)
    {
        if (File.Exists(file))
        {
            File.Delete(file);
        }
    }

    [TestMethod]
    public void UpdateCertificateInfo_UpdatesThumbprintAndNothingElse()
    {
        AppSettings settings;
        FakeTelemetryLogger logger;
        (AppSettings, FakeTelemetryLogger) capture;
        TestCertificateInfoProvider provider = CreateTestCertificateInfoProvider(out capture);
        (settings, logger) = capture;

        string truthPath = Path.Combine(TestDataDirectory, CertInfoFileName);
        string originalPath = Path.Combine(settings.CertificateInfosLocation, CertInfoFileName);
        string updatedPath = Path.Combine(settings.UpdatedCertificateInfosLocation, CertInfoFileName);
        string thumbprint = "0123456789abcdef";

        provider.UpdateCertificateInfo("CertificateInfo", thumbprint);

        Assert.IsTrue(File.Exists(updatedPath));
        Assert.IsTrue(File.ReadAllText(updatedPath).Contains($"<Thumbprint>{thumbprint}</Thumbprint>", StringComparison.InvariantCulture));

        string originalText = File.ReadAllText(@"TestData\CertificateInfo.xml").Replace(CertXmlThumbprint, "thumbprint", StringComparison.OrdinalIgnoreCase);
        string updatedText = File.ReadAllText(updatedPath).Replace(thumbprint, "thumbprint", StringComparison.OrdinalIgnoreCase);
        Assert.AreEqual(originalText, updatedText);

        MethodArgs telemetryEvent = logger.Events
            .FirstOrDefault(e => e.Operation?.Message == "Updating certificate info XML");

        Assert.IsNotNull(telemetryEvent);
        Assert.AreEqual(thumbprint, telemetryEvent.Operation.UserDefinedContext.FirstOrDefault(kvp => kvp.Key == "CertThumbprint").Value);
        Assert.AreEqual(CertXmlThumbprint, telemetryEvent.Operation.UserDefinedContext.FirstOrDefault(kvp => kvp.Key == "OldThumbprint").Value);
        Assert.IsTrue(telemetryEvent.Operation.UserDefinedContext.FirstOrDefault(kvp => kvp.Key == "CertInfoFilepath").Value.EndsWith(originalPath, StringComparison.OrdinalIgnoreCase));
        Assert.IsTrue(telemetryEvent.Operation.UserDefinedContext.FirstOrDefault(kvp => kvp.Key == "UpdatedCertInfoFilePath").Value.EndsWith(updatedPath, StringComparison.OrdinalIgnoreCase));
    }

    [TestMethod]
    public void UpdateCertificateInfo_CopiesCorruptXMLToFailedDir()
    {
        AppSettings settings;
        (AppSettings, FakeTelemetryLogger) capture;
        TestCertificateInfoProvider provider = CreateTestCertificateInfoProvider(out capture);
        (settings, _) = capture;

        string updatedPath = Path.Combine(settings.UpdatedCertificateInfosLocation, CertInfoCorrputedFileName);
        string failedDir = settings.FailedCertificateInfosLocation;
        string thumbprint = "0123456789abcdef";

        Exception thrownException = null;
        try
        {
            provider.UpdateCertificateInfo("CertificateInfoCorrupted", thumbprint);
        }
#pragma warning disable CA1031 // Do not catch general exception types
        catch (Exception e)
        {
            thrownException = e;
        }
#pragma warning restore CA1031 // Do not catch general exception types

        Assert.IsNotNull(thrownException);

        Assert.IsFalse(File.Exists(updatedPath));
        Assert.AreEqual(1, Directory.EnumerateFiles(failedDir, $"*{CertInfoCorrputedFileName}").Count());
    }

    [TestMethod]
    public void UpdateCertificateInfo_ReturnsFalseWhenThumbprintsMatch()
    {
        TestCertificateInfoProvider provider = CreateTestCertificateInfoProvider(out _);

        Assert.IsFalse(provider.UpdateCertificateInfo("CertificateInfo", CertXmlThumbprint));
    }

    [TestMethod]
    public void UpdateCertificateInfo_UpdateInPlace_True()
    {
        AppSettings settings;
        FakeTelemetryLogger logger;
        (AppSettings, FakeTelemetryLogger) capture;
        TestCertificateInfoProvider provider = CreateTestCertificateInfoProvider(out capture, true);
        (settings, logger) = capture;

        string truthPath = Path.Combine(TestDataDirectory, CertInfoFileName);
        string originalPath = Path.Combine(settings.CertificateInfosLocation, CertInfoFileName);
        string updatedPath = Path.Combine(settings.UpdatedCertificateInfosLocation, CertInfoFileName);
        string thumbprint = "0123456789abcdef";

        provider.UpdateCertificateInfo("CertificateInfo", thumbprint);

        Assert.IsFalse(File.Exists(updatedPath));
        Assert.IsTrue(File.ReadAllText(originalPath).Contains($"<Thumbprint>{thumbprint}</Thumbprint>", StringComparison.InvariantCulture));

        string truthText = File.ReadAllText(truthPath).Replace(CertXmlThumbprint, "thumbprint", StringComparison.OrdinalIgnoreCase);
        string originalText = File.ReadAllText(originalPath).Replace(thumbprint, "thumbprint", StringComparison.OrdinalIgnoreCase);
        Assert.AreEqual(truthText, originalText);

        MethodArgs telemetryEvent = logger.Events
            .FirstOrDefault(e => e.Operation?.Message == "Updating certificate info XML");

        Assert.IsNotNull(telemetryEvent);
        Assert.AreEqual(thumbprint, telemetryEvent.Operation.UserDefinedContext.FirstOrDefault(kvp => kvp.Key == "CertThumbprint").Value);
        Assert.AreEqual(CertXmlThumbprint, telemetryEvent.Operation.UserDefinedContext.FirstOrDefault(kvp => kvp.Key == "OldThumbprint").Value);
        Assert.IsTrue(telemetryEvent.Operation.UserDefinedContext.FirstOrDefault(kvp => kvp.Key == "CertInfoFilepath").Value.EndsWith(originalPath, StringComparison.OrdinalIgnoreCase));
        Assert.IsTrue(telemetryEvent.Operation.UserDefinedContext.FirstOrDefault(kvp => kvp.Key == "UpdatedCertInfoFilePath").Value.EndsWith(originalPath, StringComparison.OrdinalIgnoreCase));
    }

    [TestMethod]
    public void UpdateCertificateInfoInternal_CleansUpStaleThumbprintFiles()
    {
        AppSettings settings;
        (AppSettings, FakeTelemetryLogger) capture;
        TestCertificateInfoProvider provider = CreateTestCertificateInfoProvider(out capture);
        (settings, _) = capture;

        string originalPath = Path.Combine(settings.CertificateInfosLocation, CertInfoFileName);
        string updatedPath = Path.Combine(settings.UpdatedCertificateInfosLocation, CertInfoFileName);
        string oldThumbprint = "0123456789abcdef";

        string oldThumbprintInfo = File.ReadAllText(originalPath).Replace(CertXmlThumbprint, oldThumbprint, StringComparison.OrdinalIgnoreCase);
        File.WriteAllText(updatedPath, oldThumbprintInfo);

        provider.UpdateCertificateInfoInternal(originalPath, updatedPath, CertXmlThumbprint, []);

        Assert.IsFalse(File.Exists(updatedPath));
        Assert.IsTrue(File.Exists(originalPath));

        DeleteIfPresent(updatedPath);
    }

    [TestMethod]
    public void IsCertificateAltInfoStale_FileNotFound_False()
    {
        TestCertificateInfoProvider provider = CreateTestCertificateInfoProvider(out _);

        bool result = provider.IsCertificateAltInfoStale("nonsensical_path", CertXmlThumbprint, []);

        Assert.IsFalse(result);
    }

    [TestMethod]
    public void IsCertificateAltInfoStale_MatchingThumbprint_False()
    {
        AppSettings settings;
        (AppSettings, FakeTelemetryLogger) capture;
        TestCertificateInfoProvider provider = CreateTestCertificateInfoProvider(out capture);
        (settings, _) = capture;

        string originalPath = Path.Combine(settings.CertificateInfosLocation, CertInfoFileName);
        string updatedPath = Path.Combine(settings.UpdatedCertificateInfosLocation, CertInfoFileName);

        File.Copy(originalPath, updatedPath);

        bool result = provider.IsCertificateAltInfoStale("nonsensical_path", CertXmlThumbprint, []);

        Assert.IsFalse(result);
    }

    [TestMethod]
    public void IsCertificateAltInfoStale_NotMatching_True()
    {
        AppSettings settings;
        (AppSettings, FakeTelemetryLogger) capture;
        TestCertificateInfoProvider provider = CreateTestCertificateInfoProvider(out capture);
        (settings, _) = capture;

        string originalPath = Path.Combine(settings.CertificateInfosLocation, CertInfoFileName);
        string updatedPath = Path.Combine(settings.UpdatedCertificateInfosLocation, CertInfoFileName);
        string oldThumbprint = "0123456789abcdef";

        string oldThumbprintInfo = File.ReadAllText(originalPath).Replace(CertXmlThumbprint, oldThumbprint, StringComparison.OrdinalIgnoreCase);
        File.WriteAllText(updatedPath, oldThumbprintInfo);

        bool result = provider.IsCertificateAltInfoStale(updatedPath, CertXmlThumbprint, []);

        Assert.IsTrue(result);
    }

    [TestMethod]
    public void DeleteCertificateAltInfo_DeletesFile_Exists()
    {
        TestCertificateInfoProvider provider = CreateTestCertificateInfoProvider(out _);

        string tempFile = Path.GetRandomFileName();
        File.WriteAllText(tempFile, "hello");

        Assert.IsTrue(File.Exists(tempFile));
        try
        {
            // should not throw
            provider.DeleteCertificateAltInfo(tempFile);
            Assert.IsFalse(File.Exists(tempFile));
        }
        finally
        {
            File.Delete(tempFile);
        }
    }

    [TestMethod]
    public void DeleteCertificateAltInfo_FileNotFound_DoesNotThrow()
    {
        TestCertificateInfoProvider provider = CreateTestCertificateInfoProvider(out _);

        // should not throw
        provider.DeleteCertificateAltInfo("nonsensical_path");
    }

    /// <summary>
    /// Test used to validate XML files
    /// </summary>
    [TestMethod]
    public void ValidateXMLIsReadable()
    {
        AppSettings settings;
        (AppSettings, FakeTelemetryLogger) capture;
        TestCertificateInfoProvider provider = CreateTestCertificateInfoProvider(out capture);
        (settings, _) = capture;

        // 1. Expected to be a valid XML
        string xmlFilePath = Path.Combine(TestDataDirectory, "IumppArmSha2.xml");
        provider.ValidateXMLIsReadable(xmlFilePath);

        string xmlFilePathWithMissingTag = Path.Combine(TestDataDirectory, "IumppArmSha2MissingElementTag.xml");

        // 2. Expected to be a invalid XML and should throw an error
        try
        {
            provider.ValidateXMLIsReadable(xmlFilePathWithMissingTag);
        }
        catch (XmlException actualXmlException)
        {
            Assert.IsTrue(actualXmlException.Message.Contains("The 'FileAllowList' start tag on line", StringComparison.OrdinalIgnoreCase), "did not get expected exception text");
        }
    }
}