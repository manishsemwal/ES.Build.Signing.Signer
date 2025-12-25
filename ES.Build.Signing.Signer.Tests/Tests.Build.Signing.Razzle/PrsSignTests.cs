// <copyright file="PrsSignTests.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Signer.Tests;

using ES.Build.Signing.Data;

[TestClass]
[DeploymentItem("TestData\\TestCertificateInfo.xml")]
[DeploymentItem("TestData\\TestCertificateInfo2.xml")]
public sealed class PrsSignTests : TestBase
{
    // There is a lot of magic (tm) in this value.  If this value is over the value of
    // Build.Signing.Razzle.Settings.Default.MaxPrsFiles (100) then we hit parallelism in the code that
    // calls to SubmitToPrs.  This results in more than one active call to failthenpasscommand.bat which
    // can result in all callers failing.  This really needs to be refactored to use a functor rather than
    // actually invoking the tool.
    private const int FilesCount = 10;

    private static readonly List<SignInfo> TestSignInfos = [];

    private static string NtTreeTempFolder { get; set; }
    private static string SdxRootTempFolder { get; set; }

    private ScenarioHandle TestHandle()
    {
        ScenarioDescription scenarioDescription = new("TestScenario");

        Scenario testScenario = new()
        {
            Name = "TestScenario",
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

        handle.CertificateInfos.Add(TestConstantsRazzle.TestCertificateInfo());
        handle.CertificateInfos.Add(TestConstantsRazzle.TestCertificateInfo2());

        return handle;
    }

    [ClassInitialize]
    public static void ClassInitialize(TestContext context)
    {
        // Make a temp folders
        NtTreeTempFolder = Path.GetFullPath(Path.Combine(context.TestRunDirectory, TestConstantsRazzle.NtTreeEnv));
        Directory.CreateDirectory(NtTreeTempFolder);

        SdxRootTempFolder = Path.GetFullPath(Path.Combine(context.TestRunDirectory, TestConstantsRazzle.SdxRootEnv));
        Directory.CreateDirectory(SdxRootTempFolder);

        // Point _NTTREE at the test temp folder so that SignInfo creation doesn't fail
        Variables._NTTREE = NtTreeTempFolder;
        Variables.SDXROOT = SdxRootTempFolder;

        // Create temp files for signing.
        for (int i = 0; i <= FilesCount; i++)
        {
            string tempFile = Path.Combine(SdxRootTempFolder, Path.GetRandomFileName());
            File.WriteAllText(tempFile, "PrsSignTests file.");
            TestSignInfos.Add(new SignInfo(tempFile));
        }
        {
            string tempFile = Path.Combine(SdxRootTempFolder, Path.GetRandomFileName() + ".appx");
            File.WriteAllText(tempFile, "PrsSignTests file.");
            TestSignInfos.Add(new SignInfo(tempFile));
        }
    }

    [ClassCleanup]
    public static void ClassCleanup()
    {
        if (Directory.Exists(NtTreeTempFolder))
        {
            Directory.Delete(NtTreeTempFolder, true);
        }
        if (Directory.Exists(SdxRootTempFolder))
        {
            Directory.Delete(SdxRootTempFolder, true);
        }

        Variables._NTTREE = null;
        Variables.SDXROOT = null;
    }

    private static AutoMock BaseAutoMock;

    [TestInitialize]
    public override void TestInitialize()
    {
        base.TestInitialize();
        BaseAutoMock = AutoMock.GetLoose();
    }

    [TestMethod]
    public void AuthenticodeSignReturnsTrueWhenAllSignInfosFiltered()
    {
        BaseAutoMock.Mock<IAuthenticodeReleaseSign>().
                Setup(x => x.IsEnvironmentSmartSignConfigured()).
                Returns(true);
        BaseAutoMock.Mock<IAllowListVerifier>().
            Setup(x => x.VerifyAllowList(It.IsAny<CertificateInfo>(), It.IsAny<List<string>>(), It.IsAny<bool>())).
            Returns(true);
        BaseAutoMock.Mock<IAuthenticodeTestSign>().
            Setup(x => x.AuthenticodeSign(It.IsAny<ScenarioHandle>(), It.IsAny<List<SignInfo>>())).
            Returns(true);
        BaseAutoMock.Mock<IAuthenticodeReleaseSign>().
            Setup(x => x.AuthenticodeSign(It.IsAny<ScenarioHandle>(), It.IsAny<List<SignInfo>>())).
            Returns(false);
        BaseAutoMock.Mock<ISignInfoFactory>().
            Setup(x => x.CreateSignInfo(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<SigningType>())).
            Returns((string filename, string binaryId, string codeAuth, string scenarioName, SigningType type) => new SignInfo(filename) { BinaryId = binaryId, CodeAuthorization = codeAuth, SigningScenario = scenarioName, SigningType = type });

        var signInfos = TestSignInfos.Where(si => si.FileName.EndsWith(".appx"))
            .ToList();

        AuthenticodeSigner authenticodeSigner = BaseAutoMock.Create<AuthenticodeSigner>();
        Assert.IsTrue(authenticodeSigner.Sign(TestHandle(), signInfos.Select(si => new FileMetadata(si.FileName)).ToList()));
    }

    [TestMethod]
    public void IsEnvironmentReleasedSignConfiguredReturnsTrueWhenConfigured()
    {
        PrsSign prsSign = BaseAutoMock.Create<PrsSign>();
        Variables.PRSSign = "ALL";

        Assert.IsTrue(prsSign.IsEnvironmentReleaseSignConfigured(), "IsEnvironmentReleaseSignConfigured does not return true when configured.");
    }

    [TestMethod]
    public void IsEnvironmentSmartSigningConfiguredReturnsTrueWhenConfigured()
    {
        Variables.SigningSmartSignEnabled = PrsSign.SmartSigningEnabledValue;
        PrsSign prsSign = BaseAutoMock.Create<PrsSign>();
        Assert.IsTrue(prsSign.IsEnvironmentSmartSignConfigured(), "IsEnvironmentSmartSignConfigured does not return true when build configuration is set.");
    }

    [TestMethod]
    public void IsEnvironmentSmartSigningConfiguredReturnsFalseWhenNotConfigured()
    {
        PrsSign prsSign = BaseAutoMock.Create<PrsSign>();
        Assert.IsFalse(prsSign.IsEnvironmentSmartSignConfigured(), "IsEnvironmentSmartSignConfigured does not return false when signing method configured, but also test environment.");
    }
}