// <copyright file="AppSettingsTests.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.SignCertInstaller.Tests;

using ES.Build.Signing.SignCertInstaller.Types;
using Microsoft.Internal.Windows.Tools.Utilities.Certificates.Implementations;
using Microsoft.VisualStudio.TestTools.UnitTesting;

[TestClass]
public sealed class AppSettingsTests
{
    [TestMethod]
    public void ReinstallFlagSetsCertAction()
    {
        AppSettings settings = new()
        {
            ReinstallCerts = true
        };

        Assert.AreEqual(CertAction.Reinstall, settings.Action);
    }

    [TestMethod]
    public void CleanFlagSetsCertAction()
    {
        AppSettings settings = new()
        {
            Clean = true
        };

        Assert.AreEqual(CertAction.Clean, settings.Action);
    }

    [TestMethod]
    public void ReinstallFlagWins()
    {
        AppSettings settings = new()
        {
            ReinstallCerts = true,
            Clean = true
        };

        Assert.AreEqual(CertAction.Reinstall, settings.Action);
    }
}
