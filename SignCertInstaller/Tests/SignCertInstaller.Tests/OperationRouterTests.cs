// <copyright file="OperationRouterTests.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.SignCertInstaller.Tests;

using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Threading.Tasks;
using Autofac.Extras.Moq;
using ES.Build.Signing.SignCertInstaller;
using ES.Build.Signing.SignCertInstaller.Implementations;
using ES.Build.Signing.SignCertInstaller.Interfaces;
using ES.Build.Signing.SignCertInstaller.Library.Types;
using ES.Build.Signing.SignCertInstaller.Types;
using Microsoft.Internal.Windows.Tools.Build.Utilities;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using TDK;
using KVP = KeyValuePair<string, string>;

[TestClass]
public sealed class OperationRouterTests
{
    [TestMethod]
    public async Task RouteWorkAsync_ReturnCodeFromCertificateSetupIsGivenToTelemetryAndReturned()
    {
        using AutoMock mock = AutoMock.GetLoose();

        ReturnCode expectedReturnCode = ReturnCode.SignCertInstallerNotEnabled;

        mock.Mock<IScenarioHandler>()
            .Setup(x => x.Run())
            .Returns(Task.FromResult(expectedReturnCode));

        mock.Mock<ITelemetryContext>()
            .Setup(x => x.Info(It.IsAny<string>(), It.IsAny<IEnumerable<KVP>>(), null))
            .Verifiable("TelemetryContext Info was not logged");

        Assert.AreEqual(expectedReturnCode, await mock.Create<OperationRouter>().RouteWorkAsync().ConfigureAwait(false));
    }

    [TestMethod]
    public async Task RouteWorkAsync_FailureCodeGivenToTelemetryAndReturnedIfAnExceptionIsThrown()
    {
        using AutoMock mock = AutoMock.GetLoose();

        ReturnCode expectedReturnCode = ReturnCode.Unknown;

        mock.Mock<IScenarioHandler>()
            .Setup(x => x.Run())
            .Throws(new Exception());

        mock.Mock<ITelemetryContext>()
            .Setup(x => x.Info(It.IsAny<string>(), It.IsAny<IEnumerable<KVP>>(), null))
            .Verifiable("TelemetryContext Info was not logged");

        ReturnCode actualReturnCode = await mock.Create<OperationRouter>().RouteWorkAsync().ConfigureAwait(false);

        Assert.AreEqual(expectedReturnCode, actualReturnCode);
    }

#if false
    // Disabling because it depends on a static value which behaves weird in PR builds
    [TestMethod]
    public async Task RouteWorkAsync_VerboseModeSetFromAppSettings()
    {
        var writer = new StringWriter();
        using CommandTraceListener commandTraceListener = new CommandTraceListener(writer, writer);
        Trace.Listeners.Add(commandTraceListener);

        using AutoMock mock = AutoMock.GetLoose();
        AppSettings appSettings = new()
        {
            Verbose = true
        };
        mock.Provide(appSettings);

        await mock.Create<OperationRouter>().RouteWorkAsync();

        string expected = "Verbose mode activated.";
        var actual = writer.ToString();
        Assert.IsTrue(actual.Contains(expected), "String \"" + expected + "\" not found in trace output: " + actual);
    }
#endif

    [TestMethod]
    public async Task RouteWorkAsync_VerboseModeNotSetWhenNotInAppSettings()
    {
        var writer = new StringWriter();
        using var commandTraceListener = new CommandTraceListener(writer, writer);
        Trace.Listeners.Add(commandTraceListener);

        using AutoMock mock = AutoMock.GetLoose();

        await mock.Create<OperationRouter>().RouteWorkAsync().ConfigureAwait(false);

        string expected = "Verbose mode activated.";
        var actual = writer.ToString();
        Assert.IsFalse(actual.Contains(expected, StringComparison.OrdinalIgnoreCase), "String \"" + expected + "\" was found in trace output: " + actual);
    }

    [TestMethod]
    public async Task RouteWorkAsync_HandlesNotEnoughDiskSpace()
    {
        using AutoMock mock = AutoMock.GetLoose();

        ReturnCode expectedReturnCode = ReturnCode.NotEnoughDiskSpace;

        mock.Mock<IScenarioHandler>()
            .Setup(x => x.Run())
            .Throws(new IOException() { HResult = unchecked((int)0x80070070) });

        mock.Mock<ITelemetryContext>()
            .Setup(x => x.Info(It.IsAny<string>(), It.IsAny<IEnumerable<KVP>>(), null))
            .Verifiable("TelemetryContext Info was not logged");

        ReturnCode actualReturnCode = await mock.Create<OperationRouter>().RouteWorkAsync().ConfigureAwait(false);

        Assert.AreEqual(expectedReturnCode, actualReturnCode);
    }

    [TestMethod]
    public async Task RouteWorkAsync_HandlesTemporaryProfile()
    {
        using AutoMock mock = AutoMock.GetLoose();

        ReturnCode expectedReturnCode = ReturnCode.TemporaryProfile;

        mock.Mock<IScenarioHandler>()
            .Setup(x => x.Run())
            .Throws(new CryptographicException() { HResult = unchecked((int)0x80090024) });

        mock.Mock<ITelemetryContext>()
            .Setup(x => x.Info(It.IsAny<string>(), It.IsAny<IEnumerable<KVP>>(), null))
            .Verifiable("TelemetryContext Info was not logged");

        ReturnCode actualReturnCode = await mock.Create<OperationRouter>().RouteWorkAsync().ConfigureAwait(false);

        Assert.AreEqual(expectedReturnCode, actualReturnCode);
    }

    [TestMethod]
    public void PopulateBooleans_FillsInOnlyUnresolvedValues()
    {
        string[] args = ["/arg1:value", "/arg2", "val2", "/arg3=val3", "/verbose", "/officialbuild=true", "/useazurearc", "true", "/noninteractive"];
        string[] expected = ["/arg1:value", "/arg2", "val2", "/arg3=val3", "/verbose", "true", "/officialbuild=true", "/useazurearc", "true", "/noninteractive", "true"];
        Assert.AreEqual(string.Join(", ", expected), string.Join(", ", Initializer.PopulateBooleans(args, typeof(AppSettings).GetProperties())));
    }

    [TestMethod]
    public void AppSettings_ParsesLogFilePathCorrectly()
    {
        string validFolder = LongDirectory.GetCurrentDirectory();
        string validFolderWithEnvironmentVariable = "%WINDIR%\\system32";
        string relativeFolderPath = GetCousin(validFolder);
        string validFile = $"{validFolder}\\filename.log";
        string fileWithSpaces = $"{validFolder}\\a file name with spaces.log";
        AppSettings appSettings = new();

        foreach (var path in new string[] { validFolder, validFolderWithEnvironmentVariable, relativeFolderPath })
        {
            // create the logger to cause directories to be made
            appSettings.LogPath = path;
            SCILogger logger = new(appSettings);

            Assert.IsTrue(logger.LogFile.Directory.Exists, $"Folder path {path} set log file to {logger.LogFile}, whose parent folder does not exist.");
        }

        foreach (var path in new string[] { validFile, fileWithSpaces })
        {
            appSettings.LogPath = path;
            SCILogger logger = new(appSettings);

            Assert.IsTrue(Uri.TryCreate(appSettings.LogPath, UriKind.Absolute, out _), $"Could not create a valid URI from file path {path}, which was converted to {appSettings.LogPath}");
            Assert.IsTrue(logger.LogFile.Directory.Exists, $"File path {path} was converted to {logger.LogFile}, whose parent folder doesn't exist.");
        }
    }

    private static string GetCousin(string dirName)
    {
        var self = new LongDirectoryInfo(dirName);
        var dir = new LongDirectoryInfo(dirName);
        do
        {
            dir = dir.Parent;
        } while (dir.GetDirectories().Length == 1 && dir != dir.Root);
        // Can't use LongPath here because it doesn't support GetRelativePath
        return Path.GetRelativePath(self.FullName, dir.GetDirectories().First(d => d != self).FullName);
    }
}