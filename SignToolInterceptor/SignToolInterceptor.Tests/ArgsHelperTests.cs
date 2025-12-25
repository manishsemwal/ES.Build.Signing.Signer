// <copyright file="ArgsHelperTests.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.SignToolInterceptor.Tests;

using Microsoft.VisualStudio.TestTools.UnitTesting;

[TestClass]
public class ArgsHelperTests
{
    [TestMethod]
    public void DefaultValuesAreCorrect()
    {
        ArgsHelper argsHelper = new();

        Assert.IsNotNull(argsHelper.Scenarios);
        Assert.AreNotEqual(0, argsHelper.Scenarios.Length);
        Assert.IsNotNull(argsHelper.KnownEkus);
        Assert.AreNotEqual(0, argsHelper.KnownEkus.Length);
        Assert.IsNotNull(argsHelper.CertificateInfos);
        Assert.AreNotEqual(0, argsHelper.CertificateInfos.Length);

        Assert.IsNotNull(argsHelper.DefaultSigningScenario);
        Assert.AreEqual("WindowsSystemComponent", argsHelper.DefaultSigningScenario.Name);
        Assert.IsNotNull(argsHelper.DefaultSigningScenarioP7);
        Assert.AreEqual("WindowsSystemComponentP7", argsHelper.DefaultSigningScenarioP7.Name);
    }

    [TestMethod]
    [ExpectedException(typeof(ArgumentNullException))]
    public void GetArgValue_ThrowsPreconditions_ArgNameIsNull()
    {
        ArgsHelper.GetArgValue(null, ["a", "/b", "c"]);
    }

    [TestMethod]
    [ExpectedException(typeof(ArgumentNullException))]
    public void GetArgValue_ThrowsPreconditions_ArgsIsNull()
    {
        ArgsHelper.GetArgValue("/b", null);
    }

    [TestMethod]
    [ExpectedException(typeof(ArgumentOutOfRangeException))]
    public void GetArgValue_ThrowsPreconditions_ArgsIsEmpty()
    {
        ArgsHelper.GetArgValue("/b", []);
    }

    [TestMethod]
    public void GetArgValue_ArgumentFound()
    {
        string value1 = ArgsHelper.GetArgValue("/b", ["a", "/b", "c"]);
        Assert.AreEqual("c", value1);

        string value2 = ArgsHelper.GetArgValue("/b", ["a", "/b", "c", "/d", "e"]);
        Assert.AreEqual("c", value2);
        string value3 = ArgsHelper.GetArgValue("/d", ["a", "/b", "c", "/d", "e"]);
        Assert.AreEqual("e", value3);
    }

    [TestMethod]
    public void GetArgValue_ArgumentNotFound()
    {
        string value1 = ArgsHelper.GetArgValue("/q", ["a", "/b", "c"]);
        Assert.IsNull(value1);
    }

    [TestMethod]
    public void GetArgValue_ArgumentFoundButNoFollowingValue()
    {
        string value1 = ArgsHelper.GetArgValue("/b", ["a", "/b"]);
        Assert.IsNull(value1);
        string value2 = ArgsHelper.GetArgValue("/d", ["a", "/b", "c", "/d"]);
        Assert.IsNull(value1);
    }

    [TestMethod]
    [ExpectedException(typeof(ArgumentNullException))]
    public void ShouldInvokeSigner_ThrowsPreconditions_ArgsNull()
    {
        ArgsHelper argsHelper = new();
        argsHelper.ShouldInvokeSigner(null);
    }

    [TestMethod]
    [ExpectedException(typeof(ArgumentOutOfRangeException))]
    public void ShouldInvokeSigner_ArgsEmpty()
    {
        ArgsHelper argsHelper = new();
        argsHelper.ShouldInvokeSigner([]);
    }

    // test cases taken from actual OS source examples, filenames redacted
    [TestMethod]
    [DataRow(false, "/a;b;/c;d")]
    [DataRow(false, "/s;testfile.rdp")]
    [DataRow(false, "verify;/q;/pa;testfile.exe")]
    [DataRow(false, "verify;/v;/all;testfile.cab")]
    [DataRow(false, "verify;/pa;/r;Microsoft Test Root Authority 2010;testfile.cat")]
    [DataRow(false, "timestamp;/t;http://timestamp.verisign.com/scripts/timstamp.dll;testfile.cab")]
    [DataRow(false, "timestamp;/tr;http://timestamp.verisign.com/scripts/timstamp.dll;/td;sha256;testfile.cab")]
    [DataRow(false, "sign;/v;/a;/fd;sha256;/f;testcert.pfx;testfile.exe")]
    [DataRow(false, "sign;/a;/v;/fd;sha256;/f;testcert.pfx;testfile.exe")]
    [DataRow(false, "sign;/v;/fd;sha256;/f;testcert.pfx;testfile.exe")]
    [DataRow(false, "sign;/fd;sha256;/f;testcert.pfx;testfile.exe")]
    [DataRow(false, "sign;/f;testcert.pfx;testfile.ps1")]
    [DataRow(false, "sign;/f;testcert.pfx;/p;REDACTED;/q;/t;http://timestamp.verisign.com/scripts/timstamp.dll;testfile.ps1")]
    [DataRow(false, "sign;/v;/ph;/a;/uw;/r;NotOurCert;/d;Microsoft Windows TEST;/du;http://ntbld;testfile.exe")]
    [DataRow(false, "sign;/a;/v;/s;PrivateCertStore;/n;driversigning.com;/t;http://timestamp.verisign.com/scripts/timestamp.dll;testfile.dll")]
    [DataRow(false, "sign;/fd;sha256;/p7;.;/p7co;1.2.840.113549.1.7.1;/p7ce;DetachedSignedData;/f;testcert.pfx;/p;REDACTED;testfile.bin")]
    [DataRow(false, "sign;/fd;sha256;/p7;.;/p7co;1.2.840.113549.1.7.1;/p7ce;DetachedSignedData;/a;/u;1.3.6.1.4.1.311.79.2.1;/f;testcert.pfx;/p;REDACTED;testfile.bin")]
    [DataRow(false, "sign;-a;-t;http://timestamp.verisign.com/scripts/timestamp.dll;-s;My;-n;NotOurCert;testfile.dll")]
    [DataRow(false, "sign;/kc;TESTCONTAINER;/csp;Microsoft Base Smart Card Crypto Provider;testfile.exe")]
    [DataRow(false, "sign;-v;-s;PrivateCertStore;-n;NotOurCert;testfile.dll")]
    [DataRow(false, "sign;/v;/debug;/nph;/a;/r;Microsoft Testing Root Certificate Authority 2010;/sha1;BEFA1AD344DB24C881529AA1780E4BEEF4912C2B;/fd;Sha256;/s;My;/d;SSC\\RnDDevBLDA;\\\\?\\d:\\os\\obj\\amd64fre\\onecoreuap\\sdktools\\commontest\\common\\indexerutility\\interop.searchapi\\objfre\\amd64\\Interop.SearchAPI.dll")]
    [DataRow(true, "sign;/v;/ph;/a;/uw;/r;Microsoft Testing Root Certificate Authority 2010;/d;Microsoft Windows;/du;http://ntbld;testfile.exe")]
    [DataRow(true, "sign;-A;-V;testfile.exe")]
    [DataRow(true, "sign;/a;/ph;/u;1.3.6.1.4.1.311.76.5.10;/r;Microsoft Testing Root Certificate Authority 2010;/fd;SHA256;/s;my;/c;1.3.6.1.4.1.311.21.8.7587021.751874.11030412.6202749.3702260.207.4167089.4524209")]
    [DataRow(true, "sign;/q;/p7;.;/p7co;1.3.6.1.4.1.311.79.1;/a;/u;1.3.6.1.4.1.311.10.3.6;/r;Microsoft Testing Root Certificate Authority 2010;/fd;SHA256;/s;my;/n;Microsoft Windows;/c;1.3.6.1.4.1.311.21.8.7587021.751874.11030412.6202749.3702260.207.8829161.11032221;policyfile.bin")]
    [DataRow(true, "sign;/q;/a;/uw;/r;Microsoft Testing Root;/d;Microsoft Windows TEST;/du;http://ntbld;testfile.exe")]
    [DataRow(true, "sign;/a;/u;1.3.6.1.4.1.311.10.3.6;/r;Microsoft Test Root Authority 2010;/fd;SHA256;/s;my;/n;Microsoft Windows;/c;MSIT Test Code Signing Sha2 WSCV-CS;/nph;testfile.cat")]
    public void ShouldInvokeSigner_Multi_ReturnsCorrectResult(bool expected, string argsString)
    {
        ArgsHelper argsHelper = new();
        string[] args = argsString.Split(';');
        bool result = argsHelper.ShouldInvokeSigner(args);
        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    [ExpectedException(typeof(ArgumentNullException))]
    public void EkusToCertificateInfos_ThrowsPreconditions_ArgsNull()
    {
        ArgsHelper argsHelper = new();
        argsHelper.EkusToCertificateInfos(null);
    }

    [TestMethod]
    [ExpectedException(typeof(ArgumentOutOfRangeException))]
    public void EkusToCertificateInfos_ThrowsPreconditions_ArgsIsEmpty()
    {
        ArgsHelper argsHelper = new();
        argsHelper.EkusToCertificateInfos([]);
    }

    [TestMethod]
    [DataRow(null, "1.2.3.4")]
    [DataRow(null, "1.2.3.4;5.6.7.8")]
    [DataRow(null, "1.3.6.1.5.5.7.3.3;1.3.6.1.4.1.311.76.3.1;1.3.6.1.4.1.311.10.3.37;1.3.6.1.4.1.311.76.31.2")]
    [DataRow("CsWp2Sha2", "1.3.6.1.4.1.311.76.5.10")]
    [DataRow("PplWpSha2", "1.3.6.1.4.1.311.76.5.10;1.3.6.1.4.1.311.10.3.22")]
    [DataRow("AmpplSha2", "1.3.6.1.4.1.311.76.11.1")]
    [DataRow("WhdvKitSha2", "1.3.6.1.4.1.311.10.3.5")]
    [DataRow("NugetSha2", "1.3.6.1.5.5.7.3.3")]
    [DataRow("UapThirdSha2", "1.3.6.1.4.1.311.76.5.300")]
    // We can't check sbomSha2 until after the Certificate Info is updated to include this eku
    // that Certificate Info can't be updated until after the new certs are produced with the
    // correct EKU and updated in all key vaults.
    //[DataRow("SBOMSha2", "1.3.6.1.4.1.311.76.59.1.1")]
    [DataRow("SlsSha2", "1.3.6.1.4.1.311.10.3.6")]
    [DataRow("SlsArmSha2", "1.3.6.1.4.1.311.10.3.6;1.3.6.1.4.1.311.10.3.21")]
    [DataRow("3rdParty", "1.3.6.1.4.1.311.10.3.21")]
    [DataRow("WscvDevToolSha2", "1.3.6.1.4.1.311.10.3.30;1.3.6.1.4.1.311.10.3.6;1.3.6.1.5.5.7.3.3")]
    public void EkusToCertificateInfos_Multi_ReturnsCorrectResult(string expectedCertificateInfoName, string ekusString)
    {
        ArgsHelper argsHelper = new();
        string[] ekus = ekusString.Split(';');

        CertificateInfo result = argsHelper.OrderCertificateInfos(argsHelper.EkusToCertificateInfos(ekus), false)
            .FirstOrDefault();
        if (expectedCertificateInfoName is null)
        {
            Assert.IsNull(result, $"Got {result?.Name} instead");
        }
        else
        {
            Assert.IsNotNull(result);
            Assert.AreEqual(expectedCertificateInfoName, result.Name);
        }
    }

    [TestMethod]
    [ExpectedException(typeof(ArgumentNullException))]
    public void CertificateInfosToScenario_ThrowsPreconditions_ArgsNull()
    {
        ArgsHelper argsHelper = new();
        argsHelper.CertificateInfosToScenario(null, HashType.File, false);
    }

    [TestMethod]
    [ExpectedException(typeof(ArgumentOutOfRangeException))]
    public void CertificateInfosToScenario_ThrowsPreconditions_ArgIsEmpty()
    {
        ArgsHelper argsHelper = new();
        argsHelper.CertificateInfosToScenario([], HashType.File, false);
    }

    [TestMethod]
    [DataRow("WindowsSystemComponentP7", "WscvSha2p7", HashType.Block, true)]
    [DataRow("WindowsSystemComponentP7", "WscvSha2", HashType.Block, true)]
    [DataRow(null, "WscvSha2p7", HashType.Block, false)]
    [DataRow("WindowsSystemComponentPagehash", "WscvSha2", HashType.Page, false)]
    [DataRow("WindowsSystemComponent", "WscvSha2", HashType.File, false)]
    [DataRow("WindowsSystemComponent", "WscvSha2;WscvArmSha2", HashType.File, false)]
    [DataRow("WindowsLicenses", "SlsSha2;SlsArmSha2", HashType.File, false)]
    [DataRow("WindowsLicenses", "SlsSha2;SlsArmSha2", HashType.Block, false)]
    [DataRow("AntiMalwareProtectedProcessLight", "AmpplSha2", HashType.Page, false)]
    [DataRow("UapThirdPartyPPL", "UapThirdPplSha2", HashType.Block, false)]
    [DataRow(null, "UapThirdPplSha2", HashType.File, false)]
    public void CertificateInfosToScenario_Multi_ReturnsCorrectResult(string expectedScenarioName, string certificateInfoNames, HashType hashType, bool useP7)
    {
        ArgsHelper argsHelper = new();
        Scenario exptected = argsHelper.Scenarios.FirstOrDefault(s => s.Name == expectedScenarioName);
        CertificateInfo[] certificateInfos = certificateInfoNames
            .Split(";")
            .Select(n => argsHelper.CertificateInfos.First(c => c.Name == n))
            .ToArray();

        Scenario result = argsHelper.CertificateInfosToScenario(certificateInfos, hashType, useP7);

        if (exptected is null)
        {
            Assert.IsNull(result, $"Got {result?.Name} instead");
        }
        else
        {
            Assert.IsNotNull(result);
            Assert.AreEqual(exptected.Name, result.Name);
        }
    }

    [TestMethod]
    [ExpectedException(typeof(ArgumentNullException))]
    public void GetBestScenario_ThrowsPreconditions_ArgsNull()
    {
        ArgsHelper argsHelper = new();
        argsHelper.GetBestScenario(null);
    }

    [TestMethod]
    [DataRow(null, "")]
    [DataRow("WindowsSystemComponent", "WindowsSystemComponent")]
    [DataRow("WindowsSystemComponent", "AzCatlog;WindowsSystemComponent")]
    [DataRow("WindowsSOCDriver", "WindowsSystemComponentFlightSetupAuthorized;WindowsSOCDriver")]
    [DataRow("AppStoreSkypeSha2", "AppStoreSkypeSha2;HalExtension")]
    [DataRow("MicrosoftCorporationBlockHash", "MicrosoftCorporationPageHash;MicrosoftCorporationBlockHash")]
    [DataRow("MicrosoftCorporationPageHash", "MicrosoftCorporationPageHash;WindowsSOCDriverPagehash")]
    public void GetBestScenario_Multi_ReturnsCorrectResult(string expectedScenarioName, string scenarioNames)
    {
        ArgsHelper argsHelper = new();
        Scenario exptected = argsHelper.Scenarios.FirstOrDefault(s => s.Name == expectedScenarioName);
        Scenario[] scenarios = scenarioNames
            .Split(";", StringSplitOptions.RemoveEmptyEntries)
            .Select(n => argsHelper.Scenarios.First(c => c.Name == n))
            .ToArray();

        Scenario result = argsHelper.GetBestScenario(scenarios);

        if (exptected is null)
        {
            Assert.IsNull(result, $"Got {result?.Name} instead");
        }
        else
        {
            Assert.IsNotNull(result);
            Assert.AreEqual(exptected.Name, result.Name);
        }
    }

    [TestMethod]
    [ExpectedException(typeof(ArgumentNullException))]
    public void GetBestScenarioFromSignToolArgs_ThrowsPreconditions_ArgsNull()
    {
        ArgsHelper argsHelper = new();
        argsHelper.GetBestScenarioFromSignToolArgs(null);
    }

    [TestMethod]
    [ExpectedException(typeof(ArgumentOutOfRangeException))]
    public void GetBestScenarioFromSignToolArgs_ThrowsPreconditions_ArgIsEmpty()
    {
        ArgsHelper argsHelper = new();
        argsHelper.GetBestScenarioFromSignToolArgs([]);
    }

    [TestMethod]
    [DataRow(null, "sign;not;valid;args")]
    [DataRow("WindowsSystemComponentPagehash", "sign;/v;/ph;/a;/uw;/r;Microsoft Testing Root Certificate Authority 2010;/d;Microsoft Windows;/du;http://ntbld;testfile.exe")]
    [DataRow("WindowsSystemComponent", "sign;/v;/a;/uw;/r;Microsoft Testing Root Certificate Authority 2010;/d;Microsoft Windows;/du;http://ntbld;testfile.exe")]
    [DataRow("WindowsSystemComponent", "sign;-A;-V;testfile.exe")]
    [DataRow("WscvWpPageHash", "sign;/a;/ph;/u;1.3.6.1.4.1.311.76.5.10;/r;Microsoft Testing Root Certificate Authority 2010;/fd;SHA256;/s;my;/c;1.3.6.1.4.1.311.21.8.7587021.751874.11030412.6202749.3702260.207.4167089.4524209;testfile.dll")]
    [DataRow("WscvWpPageHash", "sign;/a;/ph;/u;1.3.6.1.4.1.311.76.5.10;/r;Microsoft Testing Root Certificate Authority 2010;/fd;SHA256;/s;my;testfile.dll")]
    [DataRow("CSWP2FileHash", "sign;/a;/nph;/u;1.3.6.1.4.1.311.76.5.10;/r;Microsoft Testing Root Certificate Authority 2010;/fd;SHA256;/s;my;testfile.dll")]
    [DataRow("CSWP2FileHash", "sign;/a;/u;1.3.6.1.4.1.311.76.5.10;/r;Microsoft Testing Root Certificate Authority 2010;/fd;SHA256;/s;my;testfile.dll")]
    [DataRow("WindowsSystemComponentP7", "sign;/q;/p7;.;/p7co;1.3.6.1.4.1.311.79.1;/a;/u;1.3.6.1.4.1.311.10.3.6;/r;Microsoft Testing Root Certificate Authority 2010;/fd;SHA256;/s;my;/n;Microsoft Windows;/c;1.3.6.1.4.1.311.21.8.7587021.751874.11030412.6202749.3702260.207.8829161.11032221;policyfile.bin")]
    [DataRow("WindowsSystemComponent", "sign;/q;/a;/u;1.3.6.1.4.1.311.10.3.6;/r;Microsoft Testing Root Certificate Authority 2010;/fd;SHA256;/s;my;/n;Microsoft Windows;/c;1.3.6.1.4.1.311.21.8.7587021.751874.11030412.6202749.3702260.207.8829161.11032221;policyfile.bin")]
    [DataRow("WindowsSystemComponentPagehash", "sign;/q;/a;/ph;/u;1.3.6.1.4.1.311.10.3.6;/r;Microsoft Testing Root Certificate Authority 2010;/fd;SHA256;/s;my;/n;Microsoft Windows;/c;1.3.6.1.4.1.311.21.8.7587021.751874.11030412.6202749.3702260.207.8829161.11032221;policyfile.bin")]
    [DataRow("WindowsSystemComponent", "sign;/q;/a;/uw;/r;Microsoft Testing Root;/d;Microsoft Windows TEST;/du;http://ntbld;testfile.exe")]
    [DataRow("WindowsSystemComponent", "sign;/a;/u;1.3.6.1.4.1.311.10.3.6;/r;Microsoft Test Root Authority 2010;/fd;SHA256;/s;my;/n;Microsoft Windows;/c;MSIT Test Code Signing Sha2 WSCV-CS;/nph;testfile.cat")]
    public void GetBestScenarioFromSignToolArgs_Multi_ReturnsCorrectResult(string expectedScenarioName, string argsString)
    {
        ArgsHelper argsHelper = new();
        Scenario exptected = argsHelper.Scenarios.FirstOrDefault(s => s.Name == expectedScenarioName);
        string[] args = argsString.Split(";");

        Scenario result = argsHelper.GetBestScenarioFromSignToolArgs(args);

        if (exptected is null)
        {
            Assert.IsNull(result, $"Got {result?.Name} instead");
        }
        else
        {
            Assert.IsNotNull(result);
            Assert.AreEqual(exptected.Name, result.Name);
        }
    }

    [TestMethod]
    [ExpectedException(typeof(ArgumentNullException))]
    public void GetSignerArgs_ThrowsPreconditions_ScenarioNull()
    {
        ArgsHelper argsHelper = new();
        argsHelper.GetSignerArgs(null, null);
    }

    [TestMethod]
    [ExpectedException(typeof(ArgumentNullException))]
    public void GetSignerArgs_ThrowsPreconditions_ArgsNull()
    {
        ArgsHelper argsHelper = new();
        argsHelper.GetSignerArgs(argsHelper.Scenarios.First(), null);
    }

    [TestMethod]
    [ExpectedException(typeof(ArgumentOutOfRangeException))]
    public void GetSignerArgs_ThrowsPreconditions_ArgIsEmpty()
    {
        ArgsHelper argsHelper = new();
        argsHelper.GetSignerArgs(argsHelper.Scenarios.First(), []);
    }

    [TestMethod]
    [DataRow("WindowsSystemComponentPagehash", "sign;/v;/ph;/a;/uw;/r;Microsoft Testing Root Certificate Authority 2010;/d;Microsoft Windows;/du;http://ntbld;testfile.exe")]
    [DataRow("WindowsSystemComponent", "sign;/v;/a;/uw;/r;Microsoft Testing Root Certificate Authority 2010;/d;Microsoft Windows;/du;http://ntbld;testfile.exe")]
    [DataRow("WindowsSystemComponent", "sign;-A;-V;testfile.exe")]
    [DataRow("WscvWpPageHash", "sign;/a;/ph;/u;1.3.6.1.4.1.311.76.5.10;/r;Microsoft Testing Root Certificate Authority 2010;/fd;SHA256;/s;my;/c;1.3.6.1.4.1.311.21.8.7587021.751874.11030412.6202749.3702260.207.4167089.4524209;testfile.dll")]
    [DataRow("WscvWpPageHash", "sign;/a;/ph;/u;1.3.6.1.4.1.311.76.5.10;/r;Microsoft Testing Root Certificate Authority 2010;/fd;SHA256;/s;my;testfile.dll")]
    [DataRow("CSWP2FileHash", "sign;/a;/nph;/u;1.3.6.1.4.1.311.76.5.10;/r;Microsoft Testing Root Certificate Authority 2010;/fd;SHA256;/s;my;testfile.dll")]
    [DataRow("CSWP2FileHash", "sign;/a;/u;1.3.6.1.4.1.311.76.5.10;/r;Microsoft Testing Root Certificate Authority 2010;/fd;SHA256;/s;my;testfile.dll")]
    [DataRow("WindowsSystemComponentP7", "sign;/q;/p7;.;/p7co;1.3.6.1.4.1.311.79.1;/a;/u;1.3.6.1.4.1.311.10.3.6;/r;Microsoft Testing Root Certificate Authority 2010;/fd;SHA256;/s;my;/n;Microsoft Windows;/c;1.3.6.1.4.1.311.21.8.7587021.751874.11030412.6202749.3702260.207.8829161.11032221;policyfile.bin")]
    [DataRow("WindowsSystemComponent", "sign;/q;/a;/u;1.3.6.1.4.1.311.10.3.6;/r;Microsoft Testing Root Certificate Authority 2010;/fd;SHA256;/s;my;/n;Microsoft Windows;/c;1.3.6.1.4.1.311.21.8.7587021.751874.11030412.6202749.3702260.207.8829161.11032221;policyfile.bin")]
    [DataRow("WindowsSystemComponentPagehash", "sign;/q;/a;/ph;/u;1.3.6.1.4.1.311.10.3.6;/r;Microsoft Testing Root Certificate Authority 2010;/fd;SHA256;/s;my;/n;Microsoft Windows;/c;1.3.6.1.4.1.311.21.8.7587021.751874.11030412.6202749.3702260.207.8829161.11032221;policyfile.bin")]
    [DataRow("WindowsSystemComponent", "sign;/q;/a;/uw;/r;Microsoft Testing Root;/d;Microsoft Windows TEST;/du;http://ntbld;testfile.exe")]
    [DataRow("WindowsSystemComponent", "sign;/a;/u;1.3.6.1.4.1.311.10.3.6;/r;Microsoft Test Root Authority 2010;/fd;SHA256;/s;my;/n;Microsoft Windows;/c;MSIT Test Code Signing Sha2 WSCV-CS;/nph;testfile.cat")]
    [DataRow("WindowsSystemComponent", "sign;/a;/u;1.3.6.1.4.1.311.10.3.6;/r;Microsoft Test Root Authority 2010;/fd;SHA256;/s;my;/n;Microsoft Windows;/c;MSIT Test Code Signing Sha2 WSCV-CS;/nph;C:\\users\\testUser\\testfile.cat")]
    [DataRow("WindowsSystemComponent", "sign;/a;/u;1.3.6.1.4.1.311.10.3.6;/r;Microsoft Test Root Authority 2010;/fd;SHA256;/s;my;/n;Microsoft Windows;/c;MSIT Test Code Signing Sha2 WSCV-CS;/nph;\\\\?\\C:\\users\\testUser\\testfile.cat")]
    public void GetSignerArgs_Multi_ReturnsCorrectResult(string scenarioName, string argsString)
    {
        ArgsHelper argsHelper = new();
        Scenario scenario = argsHelper.Scenarios.FirstOrDefault(s => s.Name == scenarioName);
        string[] args = argsString.Split(";");
        string fileName = args[^1];
        fileName = Path.IsPathRooted(fileName) is false ? Path.Combine(Environment.CurrentDirectory, fileName) : fileName;
        fileName = fileName.StartsWith(ArgsHelper.LongPathPrefix) is false ? ArgsHelper.LongPathPrefix + fileName : fileName;
        string[] expectedArgs = [
            "authenticode",
            "-s", scenario.Name!,
            "-f", fileName
        ];

        string[] result = argsHelper.GetSignerArgs(scenario, args);

        Assert.AreEqual(expectedArgs.Length, result.Length);
        for(int i = 0; i < expectedArgs.Length; i++)
        {
            Assert.AreEqual(expectedArgs[i], result[i]);
        }
    }
}