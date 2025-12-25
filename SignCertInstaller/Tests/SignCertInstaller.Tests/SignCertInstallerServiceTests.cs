// <copyright file="SignCertInstallerServiceTests.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.SignCertInstaller.Tests;

using ES.Build.Signing.SignCertInstaller.Telemetry;
using Microsoft.VisualStudio.TestTools.UnitTesting;

[TestClass]
public sealed class SignCertInstallerServiceTests
{
    [TestMethod]
    public void Version()
    {
        SignCertInstallerService service = new();
        Assert.AreNotEqual(string.Empty, service.SignCertInstallerVersion);
    }
}
