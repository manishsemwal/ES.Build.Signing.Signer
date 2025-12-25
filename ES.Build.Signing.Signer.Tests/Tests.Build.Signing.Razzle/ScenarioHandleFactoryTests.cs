// <copyright file="ScenarioHandleFactoryTests.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Signer.Tests;

using ES.Build.Signing.Data.Interfaces;

[TestClass]
public sealed class ScenarioHandleFactoryTests : TestBase
{
    private CertificateInfo TestCertificate => TestConstantsRazzle.TestCertificateInfo();

    private const string TestCertificateName = "TestCertificateInfo";

    private CertificateInfo TestCertificate2 => TestConstantsRazzle.TestCertificateInfo2();

    private const string TestCertificate2Name = "TestCertificateInfo2";

    private CertificateInfo TestCertificateArm => TestConstantsRazzle.TestCertificateInfoArm();

    private const string TestCertificateArmName = "TestCertificateInfoArm";

    private ScenarioDescription TestDescription => new("TestScenario");

    private Scenario TestScenario => new()
    {
        Name = "TestScenario",
        EkuType = "cs",
        Algorithm = AlgorithmType.Sha2,
        Hash = HashType.File,
        CertificateInfos =
        [
            TestCertificateName,
            TestCertificate2Name,
        ],
        ArchitectureCertificateInfos =
        [
            new ArchitectureCertificateInfo()
            {
                ArchitectureType = ArchitectureType.arm,
                CertificateInfos = [TestCertificateArmName]
            }
        ],
        //ArchitectureCertificateInfoLookupTable = new Dictionary<string, List<string>>
        //{
        //    {"arm", new List<string> { TestCertificateArmName }}
        //}
    };

    private AutoMock BaseAutoMock { get; set; }

    [ClassCleanup]
    public static void ClassCleanup()
    {
        // Clean this up so its not leaked between tests
        Variables._BuildArch = null;
    }

    [TestInitialize]
    public override void TestInitialize()
    {
        base.TestInitialize();

        Variables._BuildArch = "x86";
        Variables.EkuValuesFilePath = @"c:\path\does\not\exist\ekuvalues.xml";
        Variables.CertificateInfoFolderPath = @"c:\cert\info\path\does\not\exist";
        Variables.EsrpFailedLogPath = @"c:\esrp\failed\log\path\does\not\exist";
        Variables.EsrpPerformanceLogPath = @"c:\esrp\performance\log\path\does\not\exist";
        Variables.EsrpDefaultConfig = @"c:\esrp\default\config\path\does\not\exist";
        BaseAutoMock = SetupBaseAutoMock();
    }

    public AutoMock SetupBaseAutoMock()
    {
        AutoMock mock = AutoMock.GetLoose();
        mock.Mock<ICertificateInfoProvider>()
            .Setup(x => x.GetCertificateInfo(It.Is<string>(y => y.Equals(TestCertificateName))))
            .Returns(TestCertificate);
        mock.Mock<ICertificateInfoProvider>()
            .Setup(x => x.GetCertificateInfo(It.Is<string>(y => y.Equals(TestCertificate2Name))))
            .Returns(TestCertificate2);
        mock.Mock<ICertificateInfoProvider>()
            .Setup(x => x.GetCertificateInfo(It.Is<string>(y => y.Equals(TestCertificateArmName))))
            .Returns(TestCertificateArm);

        return mock;
    }

    [TestMethod]
    [ExpectedException(typeof(ArgumentNullException))]
    public void CreateThrowsWhenScenarioDescriptionNull()
    {
        BaseAutoMock.Create<ScenarioHandleFactory>().Create(null);
    }

    [TestMethod]
    [ExpectedException(typeof(ArgumentException))]
    public void CreateThrowsWhenNoDefaultCertificatesAndArchitectureNotFound()
    {
        Scenario testScenario = new()
        {
            Name = "TestScenario",
            Algorithm = AlgorithmType.Sha2,
            Hash = HashType.File,
            EkuType = "cs",
        };

        BaseAutoMock.Mock<IScenarioProvider>()
            .Setup(x => x.GetScenario(It.IsAny<ScenarioDescription>()))
            .Returns(testScenario);

        BaseAutoMock.Create<ScenarioHandleFactory>().Create(TestDescription);
    }

    [TestMethod]
    public void CreateReturnCorrectlyForScenarioDescriptionWithOnlyOverrides()
    {
        BaseAutoMock.Mock<IScenarioProvider>()
            .Setup(x => x.GetScenario(It.IsAny<ScenarioDescription>()))
            .Returns(TestScenario);
        ScenarioDescription TestDescription = new("cs", AlgorithmType.Sha2, HashType.File);
        VerifyScenarioHandle(BaseAutoMock.Create<ScenarioHandleFactory>().Create(TestDescription));
    }

    [TestMethod]
    public void CreateReturnsCorrectlyForScenarioDescriptionWithOnlyName()
    {
        BaseAutoMock.Mock<IScenarioProvider>()
            .Setup(x => x.GetScenario(It.IsAny<ScenarioDescription>()))
            .Returns(TestScenario);
        VerifyScenarioHandle(BaseAutoMock.Create<ScenarioHandleFactory>().Create(TestDescription));
    }

    [TestMethod]
    public void CreateReturnsCorrectlyWhenArchitectureIsSpecified()
    {
        BaseAutoMock.Mock<IScenarioProvider>()
            .Setup(x => x.GetScenario(It.IsAny<ScenarioDescription>()))
            .Returns(TestScenario);
        ScenarioDescription description = TestDescription;
        description.Architecture = "arm";
        VerifyScenarioHandle(BaseAutoMock.Create<ScenarioHandleFactory>().Create(description), "arm");
    }

    [TestMethod]
    public void CreateReturnsCorrectlyWithDefaultsWhenArchitectureIsSpecifiedButDoesNotExist()
    {
        BaseAutoMock.Mock<IScenarioProvider>()
            .Setup(x => x.GetScenario(It.IsAny<ScenarioDescription>()))
            .Returns(TestScenario);
        ScenarioDescription description = TestDescription;
        description.Architecture = "x86";
        VerifyScenarioHandle(BaseAutoMock.Create<ScenarioHandleFactory>().Create(description));
    }

    /// <summary>
    /// When ScenarioDescription SigningType is null, which would be the case when the type passed is not present in <see cref="SigningType"/>
    /// ScenarioHandle SigningType should be set to type corresponding to signing.policy.name read from build config <see cref="PrsIdProvider.GetSigningTypeByPolicy"/>
    /// </summary>
    [TestMethod]
    public void TestScenarioHandleSigningType_WhenScenarioDescriptionSigningTypeIsNull()
    {
        BaseAutoMock.Mock<IPrsIdProvider>()
            .Setup(x => x.GetSigningTypeByPolicy())
            .Returns(SigningType.FlightSignAlways);
        BaseAutoMock.Mock<IScenarioProvider>()
            .Setup(x => x.GetScenario(It.IsAny<ScenarioDescription>()))
            .Returns(TestScenario);
        ScenarioDescription description = TestDescription;
        ScenarioHandle scenarioHandle = BaseAutoMock.Create<ScenarioHandleFactory>().Create(description);
        Assert.IsTrue(scenarioHandle.SigningType == SigningType.FlightSignAlways);
    }

    /// <summary>
    /// When ScenarioDescription SigningType is valid according to <see cref="SigningType"/>,
    /// SigningType.FlightSignBuildConfigured should map to SigningType.FlightSignAlways.
    /// </summary>
    [TestMethod]
    public void TestScenarioHandleSigningType_WhenScenarioDescriptionSigningType_Is_FlightSignBuildConfigured()
    {
        BaseAutoMock.Mock<IScenarioProvider>()
            .Setup(x => x.GetScenario(It.IsAny<ScenarioDescription>()))
            .Returns(TestScenario);
        ScenarioDescription description = TestDescription;
#pragma warning disable CS0618 // Type or member is obsolete
        description.SigningType = SigningType.FlightSignBuildConfigured;
#pragma warning restore CS0618 // Type or member is obsolete
        ScenarioHandle scenarioHandle = BaseAutoMock.Create<ScenarioHandleFactory>().Create(description);
        Assert.IsTrue(scenarioHandle.SigningType == SigningType.FlightSignAlways);
    }

    /// <summary>
    /// When ScenarioDescription SigningType is valid according to <see cref="SigningType"/>,
    /// SigningType.ReleaseSignBuildConfigured should map to SigningType.ReleaseSignAlways.
    /// </summary>
    [TestMethod]
    public void TestScenarioHandleSigningType_WhenScenarioDescriptionSigningType_Is_ReleaseSignBuildConfigured()
    {
        BaseAutoMock.Mock<IScenarioProvider>()
            .Setup(x => x.GetScenario(It.IsAny<ScenarioDescription>()))
            .Returns(TestScenario);
        ScenarioDescription description = TestDescription;
#pragma warning disable CS0618 // Type or member is obsolete
        description.SigningType = SigningType.ReleaseSignBuildConfigured;
#pragma warning restore CS0618 // Type or member is obsolete
        ScenarioHandle scenarioHandle = BaseAutoMock.Create<ScenarioHandleFactory>().Create(description);
        Assert.IsTrue(scenarioHandle.SigningType == SigningType.ReleaseSignAlways);
    }

    private void VerifyScenarioHandle(ScenarioHandle handle, string arch = "")
    {
        const int CertificateCount = 2;
        const int ArmCertificateCount = 1;
        const HashType DefaultHashType = HashType.File;

        Assert.AreEqual(DefaultHashType, handle.Scenario.Hash, "HashType is not '{0}'.", TestDescription.HashType);
        Assert.AreEqual(TestDescription.TimeStamp, handle.TimeStamp, "TimeStamp is not '{0}'.", TestDescription.TimeStamp);

        if (arch.Equals("arm", StringComparison.OrdinalIgnoreCase))
        {
            Assert.AreEqual(ArmCertificateCount, handle.CertificateInfos.Count, "Certificate count is not {0}.", CertificateCount);
            TestUtilities.CompareCertificateInfo(TestCertificateArm, handle.CertificateInfos.Single());
        }
        else
        {
            Assert.AreEqual(CertificateCount, handle.CertificateInfos.Count, "Certificate count is not {0}.", CertificateCount);
            TestUtilities.CompareCertificateInfo(TestCertificate, handle.CertificateInfos.Single(certificate => certificate.AlgorithmType == AlgorithmType.Sha2));
            TestUtilities.CompareCertificateInfo(TestCertificate2, handle.CertificateInfos.Single(certificate => certificate.AlgorithmType == AlgorithmType.Sha1));
        }
    }
}