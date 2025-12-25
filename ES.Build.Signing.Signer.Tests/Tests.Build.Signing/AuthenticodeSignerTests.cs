// <copyright file="AuthenticodeSignerTests.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Signer.Tests;

using System.IO;
using ES.Build.Signing.Data;

[TestClass]
public sealed class AuthenticodeSignerTests : TestBase
{
    private const int FilesCount = 10; // Random number to ensure threading works.

    private static readonly List<FileMetadata> TestFiles = [];

    [ClassInitialize]
    public static void ClassInitialize(TestContext context)
    {
        // Make a temp folders
        string ntTreeTempFolder = Path.GetFullPath(Path.Combine(context.TestRunDirectory, TestConstantsRazzle.NtTreeEnv));
        Directory.CreateDirectory(ntTreeTempFolder);

        // Create temp files for signing.
        for (int i = 0; i <= FilesCount; i++)
        {
            FileMetadata tempFile = new(Path.GetRandomFileName());
            File.WriteAllText(tempFile.FileName, "AuthenticodeSignerTests file.");
            TestFiles.Add(tempFile);
        }
    }

    private static AutoMock? DefaultAutoMock;

    [TestInitialize]
    public override void TestInitialize()
    {
        DefaultAutoMock = InitializeAutoMockWithDefaults();
        base.TestInitialize();
    }

    // As part of the original unit-tests, the results of VerifyAllowList and the AuthenticodeSign operations were defaulted to true as part of initialization
    // To maintain this behavior and not need to rewrite the unit-tests and underlying code, this maintains that behavior
    // Subsequent setups for these functions in the unit-tests will overwrite these setups
    private static AutoMock InitializeAutoMockWithDefaults()
    {
        AutoMock mock = AutoMock.GetLoose();
        mock.Mock<IAuthenticodeTestSign>().
                Setup(x => x.AuthenticodeSign(It.IsAny<ScenarioHandle>(), It.IsAny<List<SignInfo>>())).
                Returns(true);
        mock.Mock<IAuthenticodeFlightSign>().
                Setup(x => x.AuthenticodeSign(It.IsAny<ScenarioHandle>(), It.IsAny<List<SignInfo>>())).
                Returns(true);
        mock.Mock<IAuthenticodeReleaseSign>().
                Setup(x => x.AuthenticodeSign(It.IsAny<ScenarioHandle>(), It.IsAny<List<SignInfo>>())).
                Returns(true);
        mock.Mock<IAllowListVerifier>().
            Setup(x => x.VerifyAllowList(It.IsAny<CertificateInfo>(), It.IsAny<List<string>>(), It.IsAny<bool>())).
            Returns(true);
        return mock;
    }

    public ScenarioHandle TestScenarioHandle()
    {
        ScenarioDescription scenarioDescription = new("TestScenario");
        return TestScenarioHandle(scenarioDescription);
    }

    public ScenarioHandle TestScenarioHandle(ScenarioDescription scenarioDescription)
    {
        // TestScenarioProvider will return a value regardless of parameter import.
        Scenario testScenario = new()
        {
            Name = scenarioDescription.ScenarioName ?? "TestScenario",
            EkuType = "cs",
            Algorithm = AlgorithmType.Sha2,
            Hash = HashType.File
        };
        ScenarioHandle handle = new()
        {
            Scenario = testScenario,
            TimeStamp = false,
            Architecture = "any",
            CertificateRoot = "product",
            BinaryId = string.Empty,
        };
        if ((scenarioDescription != null) && (scenarioDescription.SigningType.HasValue))
        {
            handle.SigningType = scenarioDescription.SigningType.Value;
        }

        handle.PrsId = new PrsId { Id = "1", Policy = "testgenerated" };

        handle.CertificateInfos.Add(TestCertificateInfo());
        handle.CertificateInfos.Add(TestCertificateInfo2());

        return handle;
    }

    private CertificateInfo TestCertificateInfo()
    {
        var certificateInfo = new CertificateInfo
        {
            AlgorithmType = AlgorithmType.Sha2,
            Architecture = "any",
            Description = "Microsoft Corp (SHA2)",
            EkuType = "Cs",
            HashAlgorithm = HashAlgorithm.Sha256,
            TemplateName = "MSITTestCodeSigningSha2-CS",
        };
        certificateInfo.Ekus.Add(new EnhancedKeyUsage { Type = "Cs" });
        certificateInfo.FileAllowList.Add(new AllowListFile
        {
            File = "MsMpEng.exe",
            Description = "Part of the anti-malware file set."
        });

        certificateInfo.FileAllowList.Add(new AllowListFile
        {
            File = "NisSrv.exe",
            Description = "Part of the anti-malware file set."
        });

        certificateInfo.FileAllowList.Add(new AllowListFile
        {
            File = "mpcmdrun.exe",
            Description = "Part of the anti-malware file set."
        });

        certificateInfo.FlightCertificateDetails = new FlightCertificateDetails
        {
            GenerateP7 = false,
            SignToolCommandArguments = "/a /dlib \"%RazzleToolPath %\\x86\\FssLib.dll\" /fd SHA256 /du \"http://microsoft.com/windows\" /d \"Microsoft Windows\""
        };
        certificateInfo.ReleaseCertificateDetails = new ReleaseCertificateDetails()
        {
            Root = "product"
        };
        certificateInfo.Subject = new CertificateSubject()
        {
            CommonName = "Microsoft Corporation",
            CountryOrRegion = "US",
            Location = "Redmond",
            Origin = "Microsoft Corporation",
            State = "Washington"
        };
        certificateInfo.TestCertificateDetails = new TestCertificateDetails()
        {
            GenerateP7 = true,
            P7co = "1.3.6.1.4.1.311.79.3",
            UpdateMethod = UpdateMethod.Manual,
        };
        return certificateInfo;
    }

    private CertificateInfo TestCertificateInfo2()
    {
        var certificateInfo = new CertificateInfo
        {
            AlgorithmType = AlgorithmType.Sha1,
            Architecture = "any",
            Description = "Microsoft Corp (SHA1)",
            EkuType = "Cs",
            HashAlgorithm = HashAlgorithm.Sha1,
            TemplateName = "MSITTestCodeSigningSha1-CS",
        };
        certificateInfo.Ekus.Add(new EnhancedKeyUsage { Type = "Cs" });
        certificateInfo.FlightCertificateDetails = new FlightCertificateDetails
        {
            GenerateP7 = false,
            SignToolCommandArguments = "/a /dlib \"%RazzleToolPath %\\x86\\FssLib.dll\" /fd SHA256 /du \"http://microsoft.com/windows\" /d \"Microsoft Windows\""
        };
        certificateInfo.ReleaseCertificateDetails = new ReleaseCertificateDetails()
        {
            Root = "product"
        };
        certificateInfo.Subject = new CertificateSubject()
        {
            CommonName = "Microsoft Corporation",
            CountryOrRegion = "US",
            Location = "Redmond",
            Origin = "Microsoft Corporation",
            State = "Washington"
        };
        certificateInfo.TestCertificateDetails = new TestCertificateDetails();

        return certificateInfo;
    }

    [TestMethod]
    [ExpectedException(typeof(ArgumentNullException))]
    public void SignThrowsWhenScenarioHandleNullWithSigningType()
    {
        AuthenticodeSigner authenticodeSigner = DefaultAutoMock.Create<AuthenticodeSigner>();
        authenticodeSigner.Sign(SigningType.TestSignOnly, null, TestFiles);
    }

    [TestMethod]
    [ExpectedException(typeof(ArgumentNullException))]
    public void SignThrowsWhenScenarioHandleNull()
    {
        AuthenticodeSigner authenticodeSigner = DefaultAutoMock.Create<AuthenticodeSigner>();
        authenticodeSigner.Sign(null, TestFiles);
    }

    [TestMethod]
    [ExpectedException(typeof(ArgumentNullException))]
    public void SignFailsFilesNull()
    {
        AuthenticodeSigner authenticodeSigner = DefaultAutoMock.Create<AuthenticodeSigner>();
        ScenarioHandle testHandle = TestScenarioHandle();
        Assert.IsFalse(authenticodeSigner.Sign(testHandle, null));
    }

    [TestMethod]
    public void SignFailsWhenFilesEmpty()
    {
        AuthenticodeSigner authenticodeSigner = DefaultAutoMock.Create<AuthenticodeSigner>();
        ScenarioHandle testHandle = TestScenarioHandle();
        Assert.IsFalse(authenticodeSigner.Sign(testHandle, []));
    }

    [TestMethod]
    public void SignFailsWhenFilesNotFound()
    {
        DefaultAutoMock.Mock<IScenarioFilterProvider>().
                Setup(x => x.GetScenarios(It.IsAny<string>())).
                Returns([TestScenarioHandle().Scenario]);

        AuthenticodeSigner authenticodeSigner = DefaultAutoMock.Create<AuthenticodeSigner>();
        ScenarioHandle testHandle = TestScenarioHandle();
        Assert.IsFalse(authenticodeSigner.Sign(testHandle, [new("foo")]));
    }

    [TestMethod]
    public void SignSucceedsWhenDuplicateFilesFound()
    {
        DefaultAutoMock.Mock<IScenarioFilterProvider>().
                Setup(x => x.GetScenarios(It.IsAny<string>())).
                Returns([TestScenarioHandle().Scenario]);

        AuthenticodeSigner authenticodeSigner = DefaultAutoMock.Create<AuthenticodeSigner>();
        ScenarioHandle testHandle = TestScenarioHandle();
        Assert.IsFalse(authenticodeSigner.Sign(testHandle, [new("foo"), new("foo")]));
    }

    [TestMethod]
    public void SignReturnsFalseWhenFilesNotInAllowList()
    {
        DefaultAutoMock.Mock<IAllowListVerifier>().
                Setup(x => x.VerifyAllowList(It.IsAny<CertificateInfo>(), It.IsAny<List<string>>(), It.IsAny<bool>())).
                Returns(false);

        DefaultAutoMock.Mock<IScenarioFilterProvider>().
            Setup(x => x.GetScenarios(It.IsAny<string>())).
            Returns([TestScenarioHandle().Scenario]);

        // Can't just add a file to an existing certificate info's allow list, because the serialized XML for those certificates has no allow list entry,
        // thus it is deserialized as null.
        CertificateInfo certificateInfo = new();
        certificateInfo.FileAllowList.Add(new AllowListFile { File = "foo.exe" });

        ScenarioHandle testHandle = TestScenarioHandle();
        testHandle.CertificateInfos.Add(certificateInfo);

        AuthenticodeSigner authenticodeSigner = DefaultAutoMock.Create<AuthenticodeSigner>();
        Assert.IsFalse(authenticodeSigner.Sign(testHandle, TestFiles), "Sign did not return false when files are not in allow list.");
    }

    [TestMethod]
    public void SignReturnsTrueWhenFilesOnAllowList()
    {
        DefaultAutoMock.Mock<IAllowListVerifier>().
                Setup(x => x.VerifyAllowList(It.IsAny<CertificateInfo>(), It.IsAny<List<string>>(), It.IsAny<bool>())).
                Returns(false);

        DefaultAutoMock.Mock<IScenarioFilterProvider>().
            Setup(x => x.GetScenarios(It.IsAny<string>())).
            Returns([TestScenarioHandle().Scenario]);

        // Can't just add a file to an existing certificate info's allow list, because the serialized XML for those certificates has no allow list entry,
        // thus it is deserialized as null.
        CertificateInfo certificateInfo = new();
        foreach (var testFile in TestFiles)
        {
            certificateInfo.FileAllowList.Add(new AllowListFile { File = testFile.FileName });
        }
        ScenarioHandle testHandle = TestScenarioHandle();
        testHandle.CertificateInfos.Add(certificateInfo);

        AuthenticodeSigner authenticodeSigner = DefaultAutoMock.Create<AuthenticodeSigner>();
        Assert.IsFalse(authenticodeSigner.Sign(testHandle, TestFiles), "Sign did not return false when files are not in allow list.");
    }

    [TestMethod]
    public void SignReturnsTrueWhenTestSignOnlySucceeds()
    {
        DefaultAutoMock.Mock<IAuthenticodeTestSign>().
                Setup(x => x.AuthenticodeSign(It.IsAny<ScenarioHandle>(), It.IsAny<List<SignInfo>>())).
                Returns(true);

        ScenarioHandle testHandle = TestScenarioHandle();
        DefaultAutoMock.Mock<IScenarioFilterProvider>().
            Setup(x => x.GetScenarios(It.IsAny<string>())).
            Returns([testHandle.Scenario]);

        AuthenticodeSigner authenticodeSigner = DefaultAutoMock.Create<AuthenticodeSigner>();
        Assert.IsTrue(authenticodeSigner.Sign(testHandle, TestFiles), "Sign did not return true on TestSignOnly succeeding.");
    }

    [TestMethod]
    public void SignReturnsFalseWhenTestSignOnlyFails()
    {
        DefaultAutoMock.Mock<IAuthenticodeTestSign>().
                Setup(x => x.AuthenticodeSign(It.IsAny<ScenarioHandle>(), It.IsAny<List<SignInfo>>())).
                Returns(false);

        ScenarioHandle testHandle = TestScenarioHandle();
        DefaultAutoMock.Mock<IScenarioFilterProvider>().
            Setup(x => x.GetScenarios(It.IsAny<string>())).
            Returns([testHandle.Scenario]);

        AuthenticodeSigner authenticodeSigner = DefaultAutoMock.Create<AuthenticodeSigner>();
        Assert.IsFalse(authenticodeSigner.Sign(testHandle, TestFiles), "Sign did not return false on TestSignOnly failing.");
    }

    [TestMethod]
    public void SignReturnsTrueWhenPrsSignSucceeds()
    {
        // This also tests when there are NULL filters returned.
        DefaultAutoMock.Mock<IAuthenticodeTestSign>().
            Setup(x => x.AuthenticodeSign(It.IsAny<ScenarioHandle>(), It.IsAny<List<SignInfo>>())).
            Returns(true);
        DefaultAutoMock.Mock<IAuthenticodeReleaseSign>().
            Setup(x => x.AuthenticodeSign(It.IsAny<ScenarioHandle>(), It.IsAny<List<SignInfo>>())).
            Returns(true);

        ScenarioHandle testHandle = TestScenarioHandle();
        DefaultAutoMock.Mock<IScenarioFilterProvider>().
            Setup(x => x.GetScenarios(It.IsAny<string>())).
            Returns([testHandle.Scenario]);

        AuthenticodeSigner authenticodeSigner = DefaultAutoMock.Create<AuthenticodeSigner>();
        Assert.IsTrue(authenticodeSigner.Sign(testHandle, TestFiles), "Sign did not return true on PrsSign succeeding.");
    }

    [TestMethod]
    public void SignDoesNotFilterSignInfosWhenDeferredSignIsDisabledAndTestSignAlwaysIsFalse()
    {
        ScenarioDescription testDescription = new("TestScenario")
        {
            SigningType = SigningType.ReleaseSignAlways
        };
        ScenarioHandle testHandle = TestScenarioHandle(testDescription);
        DefaultAutoMock.Mock<IDeferredSign>().
            Setup(x => x.FilterSignInfos(It.IsAny<List<SignInfo>>())).
            Callback(delegate () { Assert.Fail(); }).
            Returns(delegate (List<SignInfo> x) { return x; });

        AuthenticodeSigner authenticodeSigner = DefaultAutoMock.Create<AuthenticodeSigner>();
        authenticodeSigner.Sign(testHandle, TestFiles);
    }

    [TestMethod]
    public void SignDoesNotFilterSignInfosWhenDeferredSignIsDisabledAndTestSignAlwaysIsTrue()
    {
        ScenarioDescription testDescription = new("TestScenario")
        {
            SigningType = SigningType.TestSignOnly
        };
        ScenarioHandle testHandle = TestScenarioHandle(testDescription);
        DefaultAutoMock.Mock<IDeferredSign>().
            Setup(x => x.FilterSignInfos(It.IsAny<List<SignInfo>>())).
            Callback(delegate () { Assert.Fail(); }).
            Returns(delegate (List<SignInfo> x) { return x; });
        AuthenticodeSigner authenticodeSigner = DefaultAutoMock.Create<AuthenticodeSigner>();
        authenticodeSigner.Sign(testHandle, TestFiles);
    }

    [TestMethod]
    public void SignDoesNotFilterSignInfosWhenDeferredSignIsEnabledAndTestSignAlwaysIsTrue()
    {
        ScenarioDescription testDescription = new("TestScenario")
        {
            SigningType = SigningType.TestSignOnly
        };
        ScenarioHandle testHandle = TestScenarioHandle(testDescription);
        DefaultAutoMock.Mock<IDeferredSign>().
            Setup(x => x.FilterSignInfos(It.IsAny<List<SignInfo>>())).
            Callback(delegate () { Assert.Fail(); }).
            Returns(delegate (List<SignInfo> x) { return x; });
        DefaultAutoMock.Mock<IDeferredSign>().
            Setup(x => x.IsEnabled()).
            Returns(true);
        AuthenticodeSigner authenticodeSigner = DefaultAutoMock.Create<AuthenticodeSigner>();
        authenticodeSigner.Sign(testHandle, TestFiles);
    }

    [TestMethod]
    public void SignReturnsTrueWhenPrsSignSucceedsDoesntCallDeferredIfNotEnabled()
    {
        DefaultAutoMock.Mock<IDeferredSign>().
                Setup(x => x.FilterSignInfos(It.IsAny<List<SignInfo>>())).
                Callback(delegate () { Assert.Fail(); }).
                Returns(delegate (List<SignInfo> x) { return x; });

        // This also tests when there are NULL filters returned.
        DefaultAutoMock.Mock<IAuthenticodeReleaseSign>().
            Setup(x => x.AuthenticodeSign(It.IsAny<ScenarioHandle>(), It.IsAny<List<SignInfo>>())).
            Returns(true);
        DefaultAutoMock.Mock<IAuthenticodeTestSign>().
            Setup(x => x.AuthenticodeSign(It.IsAny<ScenarioHandle>(), It.IsAny<List<SignInfo>>())).
            Returns(true);

        ScenarioDescription testDescription = new("TestScenario");
        ScenarioHandle testHandle = TestScenarioHandle(testDescription);
        AuthenticodeSigner authenticodeSigner = DefaultAutoMock.Create<AuthenticodeSigner>();
        Assert.IsTrue(authenticodeSigner.Sign(testHandle, TestFiles), "Sign did not return true on PrsSign succeeding.");
    }

    [TestMethod]
    public void SignReturnsTrueWhenSigningTypeNoSigningAndTestSigningFails()
    {
        DefaultAutoMock.Mock<IDeferredSign>().
            Setup(x => x.FilterSignInfos(It.IsAny<List<SignInfo>>())).
            Callback(delegate () { Assert.Fail(); }).
            Returns(delegate (List<SignInfo> x) { return x; });

        DefaultAutoMock.Mock<IAuthenticodeTestSign>().
            Setup(x => x.AuthenticodeSign(It.IsAny<ScenarioHandle>(), It.IsAny<List<SignInfo>>())).
            Returns(false);

        ScenarioDescription testDescription = new("TestScenario");
        ScenarioHandle testHandle = TestScenarioHandle(testDescription);
        testHandle.SigningType = SigningType.NoSigning;
        AuthenticodeSigner authenticodeSigner = DefaultAutoMock.Create<AuthenticodeSigner>();
        Assert.IsTrue(authenticodeSigner.Sign(testHandle, TestFiles), "Sign did not return true when signingtype is NoSigning and test signing fails.");
    }

    [TestMethod]
    public void SignReturnsTrueWhenScenarioDisabledAndTestSignWouldFail()
    {
        DefaultAutoMock.Mock<IDeferredSign>().
            Setup(x => x.FilterSignInfos(It.IsAny<List<SignInfo>>())).
            Callback(delegate () { Assert.Fail(); }).
            Returns(delegate (List<SignInfo> x) { return x; });

        DefaultAutoMock.Mock<IAuthenticodeTestSign>().
            Setup(x => x.AuthenticodeSign(It.IsAny<ScenarioHandle>(), It.IsAny<List<SignInfo>>())).
            Returns(false);

        Variables.DisabledScenarios = ["SomeScenario", "TestScenario", "OtherScenario"];
        ScenarioDescription testDescription = new("TestScenario");
        ScenarioHandle testHandle = TestScenarioHandle(testDescription);
        testHandle.SigningType = SigningType.TestSignOnly;
        AuthenticodeSigner authenticodeSigner = DefaultAutoMock.Create<AuthenticodeSigner>();
        Assert.IsTrue(authenticodeSigner.Sign(testHandle, TestFiles),
            "Sign did not return true when the scenario was disabled and test signing should fail.");
    }

    [TestMethod]
    public void SignReturnsFalseWhenPrsSignFails()
    {
        DefaultAutoMock.Mock<IAuthenticodeReleaseSign>().
                Setup(x => x.AuthenticodeSign(It.IsAny<ScenarioHandle>(), It.IsAny<List<SignInfo>>())).
                Returns(false);

        ScenarioDescription testDescription = new("TestScenario")
        {
            SigningType = SigningType.ReleaseSignAlways
        };
        ScenarioHandle testHandle = TestScenarioHandle(testDescription);
        DefaultAutoMock.Mock<IScenarioFilterProvider>().
            Setup(x => x.GetScenarios(It.IsAny<string>())).
            Returns([testHandle.Scenario]);

        AuthenticodeSigner authenticodeSigner = DefaultAutoMock.Create<AuthenticodeSigner>();
        Assert.IsFalse(authenticodeSigner.Sign(testHandle, TestFiles), "Sign did not return false on PrsSign failing.");
    }

    [TestMethod]
    public void SignReturnsTrueWhenTestSignOnlyAndBuildConfigured()
    {
        // Release sign should not be called, and if it is, this should configure Sign to fail.
        DefaultAutoMock.Mock<IAuthenticodeReleaseSign>().
            Setup(x => x.AuthenticodeSign(It.IsAny<ScenarioHandle>(), It.IsAny<List<SignInfo>>())).
            Returns(false);

        DefaultAutoMock.Mock<IAuthenticodeReleaseSign>().
            Setup(x => x.IsEnvironmentReleaseSignConfigured()).
            Returns(true);
        ScenarioDescription testDescription = new("TestScenario")
        {
            SigningType = SigningType.TestSignOnly
        };
        ScenarioHandle testHandle = TestScenarioHandle(testDescription);
        DefaultAutoMock.Mock<IScenarioFilterProvider>().
            Setup(x => x.GetScenarios(It.IsAny<string>())).
            Returns([testHandle.Scenario]);

        AuthenticodeSigner authenticodeSigner = DefaultAutoMock.Create<AuthenticodeSigner>();
        Assert.IsTrue(authenticodeSigner.Sign(testHandle, TestFiles), "Sign did not return true on TestSignOnly when build is configured.");
    }

    [TestMethod]
    public void FilterSigningReturnsFalseOnEmptyFilterSet()
    {
        // NULL filters is tested by "SignReturnsTrueWhenPrsSignSucceeds"
        DefaultAutoMock.Mock<IScenarioFilterProvider>().
            Setup(x => x.GetScenarios(It.IsAny<string>())).
            Returns([]);

        ScenarioDescription testDescription = new("TestScenario")
        {
            SigningType = SigningType.ReleaseSignAlways
        };
        ScenarioHandle testHandle = TestScenarioHandle(testDescription);

        AuthenticodeSigner authenticodeSigner = DefaultAutoMock.Create<AuthenticodeSigner>();
        Assert.IsFalse(authenticodeSigner.FilterSigning(testHandle), "Signing filtering on emptry filters");
    }

    [TestMethod]
    public void FilterSigningWhenScenarioInFilterSet()
    {
        ScenarioDescription testDescription = new("TestScenario")
        {
            SigningType = SigningType.ReleaseSignAlways
        };
        ScenarioHandle testHandle = TestScenarioHandle(testDescription);

        DefaultAutoMock.Mock<IScenarioFilterProvider>().
            Setup(x => x.GetScenarios(It.IsAny<string>())).
            Returns([testHandle.Scenario]);

        AuthenticodeSigner authenticodeSigner = DefaultAutoMock.Create<AuthenticodeSigner>();
        Assert.IsFalse(authenticodeSigner.FilterSigning(testHandle), "Filtering when scenario on filter list should return false");
    }

    [TestMethod]
    public void FilterSigningWhenScenarioNotInFilterSet()
    {
        ScenarioDescription testDescription = new("TestScenario")
        {
            SigningType = SigningType.ReleaseSignAlways
        };
        ScenarioHandle testHandle = TestScenarioHandle(testDescription);

        List<Scenario> scenList =
        [ new Scenario() {
                Name = "TestFooScenario",
                EkuType = "foo",
                Algorithm = AlgorithmType.Sha1,
                Hash = HashType.Page
            }];
        DefaultAutoMock.Mock<IScenarioFilterProvider>().
            Setup(x => x.GetScenarios(It.IsAny<string>())).
            Returns(scenList);

        AuthenticodeSigner authenticodeSigner = DefaultAutoMock.Create<AuthenticodeSigner>();
        Assert.IsTrue(authenticodeSigner.FilterSigning(testHandle), "Filtering when scenario not on filter list should return true");
    }

    [TestMethod]
    public void AuthenticodeSignFiltersTestSigningOnConfig()
    {
        DefaultAutoMock.Mock<IAuthenticodeTestSign>().
                Setup(x => x.AuthenticodeSign(It.IsAny<ScenarioHandle>(), It.IsAny<List<SignInfo>>())).
                Returns(false);
        ScenarioHandle testHandle = TestScenarioHandle();
        List<Scenario> scenList =
        [
            new Scenario()
            {
                Name = "TestFooScenario",
                EkuType = "foo",
                Algorithm = AlgorithmType.Sha1,
                Hash = HashType.Page
            }
        ];
        DefaultAutoMock.Mock<IScenarioFilterProvider>().
            Setup(x => x.GetScenarios(It.IsAny<string>())).
            Returns(scenList);

        AuthenticodeSigner authenticodeSigner = DefaultAutoMock.Create<AuthenticodeSigner>();
        Assert.IsFalse(authenticodeSigner.Sign(testHandle, TestFiles), "Filtering not on so test signing indicates failure.");

        Variables.SigningPolicyFilterSigning = "unknown";
        authenticodeSigner = DefaultAutoMock.Create<AuthenticodeSigner>();
        Assert.IsFalse(authenticodeSigner.Sign(testHandle, TestFiles), "Filtering not set to all should not filter test signing.");

        Variables.SigningPolicyFilterSigning = "all";
        authenticodeSigner = DefaultAutoMock.Create<AuthenticodeSigner>();
        Assert.IsTrue(authenticodeSigner.Sign(testHandle, TestFiles), "Filtering not on so test signing indicates failure.");
    }

    [TestMethod]
    public void AuthenticodeSignFiltersPrsSigning()
    {
        DefaultAutoMock.Mock<IAuthenticodeReleaseSign>().
                Setup(x => x.AuthenticodeSign(It.IsAny<ScenarioHandle>(), It.IsAny<List<SignInfo>>())).
                Returns(false);

        //Set up to fail on release signign but the filtering should cause us to return true
        ScenarioDescription testDescription = new("TestScenario")
        {
            SigningType = SigningType.ReleaseSignAlways
        };
        ScenarioHandle testHandle = TestScenarioHandle(testDescription);
        List<Scenario> scenList =
        [
            new Scenario()
            {
                Name = "TestFooScenario",
                EkuType = "foo",
                Algorithm = AlgorithmType.Sha1,
                Hash = HashType.Page,
            }
        ];
        DefaultAutoMock.Mock<IScenarioFilterProvider>().
            Setup(x => x.GetScenarios(It.IsAny<string>())).
            Returns(scenList);

        AuthenticodeSigner authenticodeSigner = DefaultAutoMock.Create<AuthenticodeSigner>();
        Assert.IsTrue(authenticodeSigner.Sign(testHandle, TestFiles), "Sign returns true as filtering skips failed release signing");
    }

    [TestMethod]
    public void SignReturnsTrueWhenPrsPerfSimulationMissingMinKey()
    {
        ScenarioDescription testDescription = new("TestScenario")
        {
            SigningType = SigningType.ReleaseSignAlways
        };
        ScenarioHandle testHandle = TestScenarioHandle(testDescription);
        List<Scenario> scenList = [testHandle.Scenario];
        DefaultAutoMock.Mock<IScenarioFilterProvider>().
            Setup(x => x.GetScenarios(It.IsAny<string>())).
            Returns(scenList);
        AuthenticodeSigner authenticodeSigner = DefaultAutoMock.Create<AuthenticodeSigner>();
        Assert.IsTrue(authenticodeSigner.Sign(testHandle, TestFiles), "Sign did not return true when Prs signing perf missing min key.");
    }

    [TestMethod]
    public void SignReturnsTrueWhenPrsPerfSimulationMissingMaxKey()
    {
        ScenarioDescription testDescription = new("TestScenario")
        {
            SigningType = SigningType.ReleaseSignAlways
        };
        ScenarioHandle testHandle = TestScenarioHandle(testDescription);
        List<Scenario> scenList = [testHandle.Scenario];
        DefaultAutoMock.Mock<IScenarioFilterProvider>().
            Setup(x => x.GetScenarios(It.IsAny<string>())).
            Returns(scenList);

        AuthenticodeSigner authenticodeSigner = DefaultAutoMock.Create<AuthenticodeSigner>();
        Assert.IsTrue(authenticodeSigner.Sign(testHandle, TestFiles), "Sign did not return true when Prs signing perf missing max key.");
    }

    [TestMethod]
    public void SignReturnsTrueWhenPrsPerfSimulationMissingAllKeys()
    {
        ScenarioDescription testDescription = new("TestScenario")
        {
            SigningType = SigningType.ReleaseSignAlways
        };
        ScenarioHandle testHandle = TestScenarioHandle(testDescription);
        List<Scenario> scenList = [testHandle.Scenario];
        DefaultAutoMock.Mock<IScenarioFilterProvider>().
            Setup(x => x.GetScenarios(It.IsAny<string>())).
            Returns(scenList);

        AuthenticodeSigner authenticodeSigner = DefaultAutoMock.Create<AuthenticodeSigner>();
        Assert.IsTrue(authenticodeSigner.Sign(testHandle, TestFiles), "Sign did not return true when Prs signing perf missing all keys.");
    }

    [TestMethod]
    public void SignReturnsTrueWhenPrsPerfSimulationMinNonZero()
    {
        ScenarioDescription testDescription = new("TestScenario")
        {
            SigningType = SigningType.ReleaseSignAlways
        };
        ScenarioHandle testHandle = TestScenarioHandle(testDescription);
        List<Scenario> scenList = [testHandle.Scenario];
        DefaultAutoMock.Mock<IScenarioFilterProvider>().
            Setup(x => x.GetScenarios(It.IsAny<string>())).
            Returns(scenList);

        AuthenticodeSigner authenticodeSigner = DefaultAutoMock.Create<AuthenticodeSigner>();
        Assert.IsTrue(authenticodeSigner.Sign(testHandle, TestFiles), "Sign did not return true when Prs signing perf min non zero");
    }

    [TestMethod]
    public void SignReturnsTrueWhenPrsPerfSimulationMaxNonZero()
    {
        ScenarioDescription testDescription = new("TestScenario")
        {
            SigningType = SigningType.ReleaseSignAlways
        };
        ScenarioHandle testHandle = TestScenarioHandle(testDescription);
        List<Scenario> scenList = [testHandle.Scenario];
        DefaultAutoMock.Mock<IScenarioFilterProvider>().
            Setup(x => x.GetScenarios(It.IsAny<string>())).
            Returns(scenList);

        AuthenticodeSigner authenticodeSigner = DefaultAutoMock.Create<AuthenticodeSigner>();
        Assert.IsTrue(authenticodeSigner.Sign(testHandle, TestFiles), "Sign did not return true when Prs signing perf max non zero.");
    }

    [TestMethod]
    public void SignReturnsTrueWhenPrsPerfSimulationMaxLessThanMin()
    {
        DefaultAutoMock.Mock<IAuthenticodeTestSign>().
                Setup(x => x.AuthenticodeSign(It.IsAny<ScenarioHandle>(), It.IsAny<List<SignInfo>>())).
                Returns(true);
        ScenarioDescription testDescription = new("TestScenario")
        {
            SigningType = SigningType.ReleaseSignAlways
        };
        ScenarioHandle testHandle = TestScenarioHandle(testDescription);
        List<Scenario> scenList = [testHandle.Scenario];
        DefaultAutoMock.Mock<IScenarioFilterProvider>().
            Setup(x => x.GetScenarios(It.IsAny<string>())).
            Returns(scenList);

        AuthenticodeSigner authenticodeSigner = DefaultAutoMock.Create<AuthenticodeSigner>();
        Assert.IsTrue(authenticodeSigner.Sign(testHandle, TestFiles), "Sign did not return true when Prs signing perf max less then min.");
    }

    [TestMethod]
    public void SignReturnsFalseWhenPRSIDIsNullOrEmpty()
    {
        DefaultAutoMock.Mock<IAuthenticodeTestSign>().
               Setup(x => x.AuthenticodeSign(It.IsAny<ScenarioHandle>(), It.IsAny<List<SignInfo>>())).
               Returns(true);
        ScenarioDescription testDescription = new("TestScenario")
        {
            SigningType = SigningType.ReleaseSignAlways
        };
        ScenarioHandle testHandle = TestScenarioHandle(testDescription);
        testHandle.PrsId.Id = null;
        List<Scenario> scenList = [testHandle.Scenario];
        DefaultAutoMock.Mock<IScenarioFilterProvider>().
            Setup(x => x.GetScenarios(It.IsAny<string>())).
            Returns(scenList);

        AuthenticodeSigner authenticodeSigner = DefaultAutoMock.Create<AuthenticodeSigner>();
        Assert.IsFalse(authenticodeSigner.Sign(testHandle, TestFiles), "Sign did not return false when Prs ID is null for given scenario.");
        Assert.IsTrue(Log.LoggedError, "Log.LoggedError is not set to true for PRSID null case");
        Assert.AreEqual(ErrorCodes.PrsIDError, Log.LastErrorCode, "Sign did not return excepected Error code for PRS ID Null scenario");
    }

    [TestMethod]
    public void SignIsSkippedAndReturnsTrueWhenPrsIdIsDisabled()
    {
        ScenarioDescription testDescription = new("TestScenario")
        {
            SigningType = SigningType.ReleaseSignAlways
        };
        ScenarioHandle testHandle = TestScenarioHandle(testDescription);
        testHandle.PrsId.Id = "disabled";

        AuthenticodeSigner authenticodeSigner = DefaultAutoMock.Create<AuthenticodeSigner>();
        Assert.IsTrue(authenticodeSigner.Sign(testHandle, TestFiles), "Sign did not return true when Prs ID is disabled.");
        Assert.IsFalse(Log.LoggedError, "LoggedError is set to true for disabled PRSID case.");

        // Test for "000" id coming from policy files from OS repo.
        testHandle.PrsId.Id = GenericConstants.LegacyDisabledPrsId;
        Assert.IsTrue(authenticodeSigner.Sign(testHandle, TestFiles), "Sign did not return true when Prs ID is disabled.");
        Assert.IsFalse(Log.LoggedError, "LoggedError is set to true for disabled PRSID case.");

        DefaultAutoMock.Mock<IAuthenticodeTestSign>().
               Verify(x => x.AuthenticodeSign(It.IsAny<ScenarioHandle>(), It.IsAny<List<SignInfo>>()), Times.Never);
        DefaultAutoMock.Mock<IScenarioFilterProvider>().
               Verify(x => x.GetScenarios(It.IsAny<string>()), Times.Never);
    }

    [TestMethod]
    [DataRow(false, 100)]
    [DataRow(true, 0)]
    public void TestAuthenticodeTestSignWithEsrpClientTestClientConfigs(bool signingEsrpClientTestSignEnabled, int signingPrssEsrpClientLoadPercentage)
    {
        Variables.SigningEsrpClientTestSignEnabled = signingEsrpClientTestSignEnabled;
        Variables.SigningPrssEsrpClientLoadPercentage = signingPrssEsrpClientLoadPercentage;

        DefaultAutoMock.Mock<IAuthenticodeTestSign>().
                Setup(x => x.AuthenticodeSign(It.IsAny<ScenarioHandle>(), It.IsAny<List<SignInfo>>())).
                Returns(true);

        ScenarioHandle testHandle = TestScenarioHandle();

        AuthenticodeSigner authenticodeSigner = DefaultAutoMock.Create<AuthenticodeSigner>();
        Assert.IsTrue(authenticodeSigner.Sign(testHandle, TestFiles), "Sign did not return true on TestSignOnly succeeding.");
        DefaultAutoMock.Mock<IAuthenticodeTestSign>().
               Verify(x => x.AuthenticodeSign(It.IsAny<ScenarioHandle>(), It.IsAny<List<SignInfo>>()), Times.Once);
        DefaultAutoMock.Mock<IAuthenticodeFlightSign>().
               Verify(x => x.AuthenticodeDigestSign(It.IsAny<ScenarioHandle>(), It.IsAny<List<SignInfo>>()), Times.Never);
    }

    [TestMethod]
    public void TestAuthenticodeDigestSignWhenEsrpTestSignIsEnabled()
    {
        Variables.SigningEsrpClientTestSignEnabled = true;
        Variables.SigningPrssEsrpClientLoadPercentage = 100;

        DefaultAutoMock.Mock<IAuthenticodeFlightSign>().
                Setup(x => x.AuthenticodeDigestSign(It.IsAny<ScenarioHandle>(), It.IsAny<List<SignInfo>>())).
                Returns(true);

        ScenarioHandle testHandle = TestScenarioHandle();

        AuthenticodeSigner authenticodeSigner = DefaultAutoMock.Create<AuthenticodeSigner>();
        Assert.IsTrue(authenticodeSigner.Sign(testHandle, TestFiles), "Sign did not return true on TestSignOnly succeeding.");
        DefaultAutoMock.Mock<IAuthenticodeTestSign>().
               Verify(x => x.AuthenticodeSign(It.IsAny<ScenarioHandle>(), It.IsAny<List<SignInfo>>()), Times.Never);
        DefaultAutoMock.Mock<IAuthenticodeFlightSign>().
               Verify(x => x.AuthenticodeDigestSign(It.IsAny<ScenarioHandle>(), It.IsAny<List<SignInfo>>()), Times.Once);
    }

    /// <summary>
    /// Skip signing when SkipTest is true and signing type is test.
    /// </summary>
    /// <param name="signingEsrpClientTestSignEnabled"></param>
    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void SkipSignWhenSkipTestIsTrueAndTestSignIsConfigured(bool signingEsrpClientTestSignEnabled)
    {
        Variables.SigningEsrpClientTestSignEnabled = signingEsrpClientTestSignEnabled;

        ScenarioHandle testHandle = TestScenarioHandle();
        testHandle.SkipTest = true;
        testHandle.SigningType = SigningType.TestSignOnly;

        AuthenticodeSigner authenticodeSigner = DefaultAutoMock.Create<AuthenticodeSigner>();
        Assert.IsTrue(authenticodeSigner.Sign(testHandle, TestFiles), "Sign did not return true on TestSignOnly succeeding.");
        DefaultAutoMock.Mock<IAuthenticodeTestSign>().
               Verify(x => x.AuthenticodeSign(It.IsAny<ScenarioHandle>(), It.IsAny<List<SignInfo>>()), Times.Never);
        DefaultAutoMock.Mock<IAuthenticodeFlightSign>().
               Verify(x => x.AuthenticodeDigestSign(It.IsAny<ScenarioHandle>(), It.IsAny<List<SignInfo>>()), Times.Never);
        DefaultAutoMock.Mock<IAuthenticodeReleaseSign>().
               Verify(x => x.AuthenticodeSign(It.IsAny<ScenarioHandle>(), It.IsAny<List<SignInfo>>()), Times.Never);
    }

    /// <summary>
    /// When SkipTest is true and signing type is flight, we go ahead with signing as SkipTest is applicable only for test signing.
    /// </summary>
    [TestMethod]
    public void PerformFlightSignWhenSkipTestIsTrueAndFlightSignIsConfigured()
    {
        DefaultAutoMock.Mock<IAuthenticodeFlightSign>().
                Setup(x => x.AuthenticodeDigestSign(It.IsAny<ScenarioHandle>(), It.IsAny<List<SignInfo>>())).
                Returns(true);

        ScenarioHandle testHandle = TestScenarioHandle();
        testHandle.SkipTest = true;
        testHandle.SigningType = SigningType.FlightSignAlways;

        AuthenticodeSigner authenticodeSigner = DefaultAutoMock.Create<AuthenticodeSigner>();
        Assert.IsTrue(authenticodeSigner.Sign(testHandle, TestFiles), "Sign did not return true on TestSignOnly succeeding.");
        DefaultAutoMock.Mock<IAuthenticodeTestSign>().
               Verify(x => x.AuthenticodeSign(It.IsAny<ScenarioHandle>(), It.IsAny<List<SignInfo>>()), Times.Never);
        DefaultAutoMock.Mock<IAuthenticodeFlightSign>().
               Verify(x => x.AuthenticodeDigestSign(It.IsAny<ScenarioHandle>(), It.IsAny<List<SignInfo>>()), Times.Once);
        DefaultAutoMock.Mock<IAuthenticodeReleaseSign>().
               Verify(x => x.AuthenticodeSign(It.IsAny<ScenarioHandle>(), It.IsAny<List<SignInfo>>()), Times.Never);
    }

    /// <summary>
    /// When SkipTest is true and signing type is release sign, we go ahead with signing as SkipTest is applicable only for test signing.
    /// </summary>
    [TestMethod]
    public void PerformReleaseSignWhenSkipTestIsTrueAndReleaseSignIsConfigured()
    {
        DefaultAutoMock.Mock<IAuthenticodeReleaseSign>().
                Setup(x => x.AuthenticodeSign(It.IsAny<ScenarioHandle>(), It.IsAny<List<SignInfo>>())).
                Returns(true);

        ScenarioHandle testHandle = TestScenarioHandle();
        testHandle.SkipTest = true;
        testHandle.SigningType = SigningType.ReleaseSignAlways;

        AuthenticodeSigner authenticodeSigner = DefaultAutoMock.Create<AuthenticodeSigner>();
        Assert.IsTrue(authenticodeSigner.Sign(testHandle, TestFiles), "Sign did not return true on TestSignOnly succeeding.");
        DefaultAutoMock.Mock<IAuthenticodeTestSign>().
               Verify(x => x.AuthenticodeSign(It.IsAny<ScenarioHandle>(), It.IsAny<List<SignInfo>>()), Times.Never);
        DefaultAutoMock.Mock<IAuthenticodeFlightSign>().
               Verify(x => x.AuthenticodeDigestSign(It.IsAny<ScenarioHandle>(), It.IsAny<List<SignInfo>>()), Times.Never);
        DefaultAutoMock.Mock<IAuthenticodeReleaseSign>().
               Verify(x => x.AuthenticodeSign(It.IsAny<ScenarioHandle>(), It.IsAny<List<SignInfo>>()), Times.Once);
    }

    /// <summary>
    /// CheckExpirationDateAndInvalidateCache when signed file does not exist
    /// </summary>
    [TestMethod]
    public void CheckExpirationDateAndInvalidateCacheWhenSignedFileNotExists()
    {
        ScenarioDescription testDescription = new("TestScenario");
        ScenarioHandle testHandle = TestScenarioHandle(testDescription);
        testHandle.SigningType = SigningType.TestSignOnly;

        string cachePath = Path.Combine(TestContext?.TestDeploymentDir, "TestData\\cache");
        Variables.ExpirationDateFolderPath = Path.Combine(cachePath, GenericConstants.ExpirationDateFolderName);
        Variables.InvalidateCacheFilePath = Path.Combine(cachePath, GenericConstants.InvalidateCache);
        List<FileMetadata> fileMetadataList = [new FileMetadata(Path.Combine(cachePath, "signedsamplefiles\\TestSignOnly\\invalidsigningtest.exe"))];

        AuthenticodeSigner authenticodeSigner = DefaultAutoMock.Create<AuthenticodeSigner>();

        authenticodeSigner.CheckExpirationDateAndInvalidateCache(testHandle, fileMetadataList);

        string? actualLogMessage = LogWarningMessages.FirstOrDefault(m => m.Contains("The system cannot find the file specified."));
        Assert.IsNotNull(actualLogMessage, $"expected log message that contains The system cannot find the file specified.");
    }

    /// <summary>
    /// CheckExpirationDateAndInvalidateCache for file types that are not supported like vsix
    /// </summary>
    [TestMethod]
    public void CheckExpirationDateAndInvalidateCacheForUnsupportedFileTypes()
    {
        ScenarioDescription testDescription = new("TestScenario");
        ScenarioHandle testHandle = TestScenarioHandle(testDescription);
        testHandle.SigningType = SigningType.TestSignOnly;

        string cachePath = Path.Combine(TestContext?.TestDeploymentDir, "TestData\\cache");
        Variables.ExpirationDateFolderPath = Path.Combine(cachePath, GenericConstants.ExpirationDateFolderName);
        Variables.InvalidateCacheFilePath = Path.Combine(cachePath, GenericConstants.InvalidateCache);
        Variables.SignToolPath = Path.Combine(Environment.CurrentDirectory, "external\\DesktopSigningTools\\signtool.exe");
        List<FileMetadata> fileMetadataList = [
            new FileMetadata(Path.Combine(TestContext?.TestDeploymentDir, "TestData\\testvsix.vsix")),
        ];

        AuthenticodeSigner authenticodeSigner = DefaultAutoMock.Create<AuthenticodeSigner>();

        authenticodeSigner.CheckExpirationDateAndInvalidateCache(testHandle, fileMetadataList);

        string? actualInfoMessage = LogInfoMessages.FirstOrDefault(m => m.Contains("Failed to parse expiration date"));
        Assert.IsNotNull(actualInfoMessage, $"expected log message that contains Failed to parse expiration date");

        actualInfoMessage = LogInfoMessages.FirstOrDefault(m => m.Contains("Reading invalidate cache file"));
        Assert.IsNotNull(actualInfoMessage, $"expected log message does not contain Reading invalidate cache file");
    }

    /// <summary>
    /// CheckExpirationDateAndInvalidateCache for Drtm
    /// </summary>
    [TestMethod]
    public void CheckExpirationDateAndInvalidateCacheForDrtm()
    {
        ScenarioDescription testDescription = new("Drtm");
        ScenarioHandle testHandle = TestScenarioHandle(testDescription);
        testHandle.SigningType = SigningType.TestSignOnly;

        string cachePath = Path.Combine(TestContext?.TestDeploymentDir, "TestData\\cache");
        Variables.ExpirationDateFolderPath = Path.Combine(cachePath, GenericConstants.ExpirationDateFolderName);
        Variables.InvalidateCacheFilePath = Path.Combine(cachePath, GenericConstants.InvalidateCache);
        Variables.SignToolPath = Path.Combine(Environment.CurrentDirectory, "external\\DesktopSigningTools\\signtool.exe");
        List<FileMetadata> fileMetadataList = [
            new FileMetadata(Path.Combine(TestContext?.TestDeploymentDir, "TestData\\drtmtest.txt")),
        ];

        AuthenticodeSigner authenticodeSigner = DefaultAutoMock.Create<AuthenticodeSigner>();

        authenticodeSigner.CheckExpirationDateAndInvalidateCache(testHandle, fileMetadataList);

        string? actualInfoMessage = LogInfoMessages.FirstOrDefault(m => m.Contains("Failed to parse expiration date"));
        Assert.IsNotNull(actualInfoMessage, $"expected log message that contains Failed to parse expiration date");

        actualInfoMessage = LogInfoMessages.FirstOrDefault(m => m.Contains("Reading invalidate cache file"));
        Assert.IsNotNull(actualInfoMessage, $"expected log message does not contain Reading invalidate cache file");
    }
}