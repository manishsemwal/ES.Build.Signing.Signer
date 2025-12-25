// <copyright file="PrsIdProviderTests.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Signer.Tests;
[TestClass]
public sealed class PrsIdProviderTests : TestBase
{
    private const string TestPoliciesFile = "TestPolicies.xml";

    private AutoMock BaseAutoMock { get; set; }

    [TestInitialize]
    public override void TestInitialize()
    {
        BaseAutoMock = AutoMock.GetLoose();
        base.TestInitialize();
    }

    [TestMethod]
    [DeploymentItem("TestData\\TestPolicyFileInvalidXml.xml")]
    public void GetPrsIdThrowsWhenPolicyFileXmlFormatIsCorrupt()
    {
        Variables.SigningPolicyFile = "TestPolicyFileInvalidXml.xml";
        PrsIdProvider prsIdProviderUnderTest = BaseAutoMock.Create<PrsIdProvider>();
        Assert.ThrowsException<InvalidOperationException>(
            () => prsIdProviderUnderTest.GetPrsId("cs", AlgorithmType.Sha2, HashType.File, "product", "any", SigningType.TestSignOnly)
        );
    }

    [TestMethod]
    [ExpectedException(typeof(InvalidDataException))]
    [DeploymentItem("TestData\\TestPolicies.xml")]
    public void GetPrsIdThrowsWhenSigningtypeNotInPolicyData()
    {
        Variables.SigningPolicyFile = TestPoliciesFile;
        PrsIdProvider prsIdProviderUnderTest = BaseAutoMock.Create<PrsIdProvider>();
        prsIdProviderUnderTest.GetPrsId("missingProduction", AlgorithmType.Sha2, HashType.File, "product", "arm", SigningType.TestSignOnly);
    }

    [TestMethod]
    [DeploymentItem("TestData\\TestPolicies.xml")]
    public void GetPrsIdReturnsCorrectlyForPolicyCasing()
    {
        Variables.SigningPolicyFile = TestPoliciesFile;
        Variables.SigningPolicyName = TestConstantsRazzle.SigningPolicyFlight;

        PrsIdProvider prsIdProviderUnderTest = BaseAutoMock.Create<PrsIdProvider>();
        PrsId expectedPrsId = new() { Id = "10500", Policy = TestConstantsRazzle.SigningPolicyFlight };
        PrsId actualPrsId = prsIdProviderUnderTest.GetPrsId("cs", AlgorithmType.Sha2, HashType.File, "product", "any", SigningType.FlightSignAlways);

        Assert.AreEqual(expectedPrsId, actualPrsId);
    }

    [TestMethod]
    [DeploymentItem("TestData\\TestPolicies.xml")]
    public void GetPrsIdReturnsCorrectlyForTestSigning()
    {
        Variables.SigningPolicyFile = TestPoliciesFile;
        Variables.SigningPolicyName = TestConstantsRazzle.SigningPolicyTest;

        PrsIdProvider prsIdProviderUnderTest = BaseAutoMock.Create<PrsIdProvider>();
        PrsId expectedPrsId = new() { Id = "10501", Policy = TestConstantsRazzle.SigningPolicyTest };
        PrsId actualPrsId = prsIdProviderUnderTest.GetPrsId("cs", AlgorithmType.Sha2, HashType.File, "product", "any", SigningType.TestSignOnly);

        Assert.AreEqual(expectedPrsId, actualPrsId);
    }

    [TestMethod]
    [DeploymentItem("TestData\\TestPolicies.xml")]
    public void GetPrsIdReturnsNullForMissingTestSigning()
    {
        Variables.SigningPolicyFile = TestPoliciesFile;
        Variables.SigningPolicyName = TestConstantsRazzle.SigningPolicyTest;

        PrsIdProvider prsIdProviderUnderTest = BaseAutoMock.Create<PrsIdProvider>();
        PrsId expectedPrsId = new() { Id = null, Policy = TestConstantsRazzle.SigningPolicyTest };
        PrsId actualPrsId = prsIdProviderUnderTest.GetPrsId("cs", AlgorithmType.Sha2, HashType.File, "product", "arm", SigningType.TestSignOnly);

        Assert.AreEqual(expectedPrsId, actualPrsId);

    }

    [TestMethod]
    [DeploymentItem("TestData\\TestPolicies.xml")]
    public void GetPrsIdReturnsEmptyForEmptyTestSigning()
    {
        Variables.SigningPolicyFile = TestPoliciesFile;
        Variables.SigningPolicyName = TestConstantsRazzle.SigningPolicyTest;

        PrsIdProvider prsIdProviderUnderTest = BaseAutoMock.Create<PrsIdProvider>();
        PrsId expectedPrsId = new() { Id = "", Policy = TestConstantsRazzle.SigningPolicyTest };
        PrsId actualPrsId = prsIdProviderUnderTest.GetPrsId("missingProduction", AlgorithmType.Sha2, HashType.File, "product", "arm", SigningType.TestSignOnly);

        Assert.AreEqual(expectedPrsId, actualPrsId);

    }

    [TestMethod]
    [DeploymentItem("TestData\\TestPolicies.xml")]
    public void GetPrsIdReturnsCorrectlyForFlightSigning()
    {
        Variables.SigningPolicyFile = TestPoliciesFile;
        Variables.SigningPolicyName = TestConstantsRazzle.SigningPolicyFlight;

        PrsIdProvider prsIdProviderUnderTest = BaseAutoMock.Create<PrsIdProvider>();
        PrsId expectedPrsId = new() { Id = "10500", Policy = TestConstantsRazzle.SigningPolicyFlight };
        PrsId actualPrsId = prsIdProviderUnderTest.GetPrsId("cs", AlgorithmType.Sha2, HashType.File, "product", "any", SigningType.FlightSignAlways);

        Assert.AreEqual(expectedPrsId, actualPrsId);
    }

    [TestMethod]
    [DeploymentItem("TestData\\TestPolicies.xml")]
    public void GetPrsIdReturnsCorrectlyForPreproductionSigning()
    {
        Variables.SigningPolicyFile = TestPoliciesFile;
        Variables.SigningPolicyName = TestConstantsRazzle.SigningPolicyPreproduction;

        PrsIdProvider prsIdProviderUnderTest = BaseAutoMock.Create<PrsIdProvider>();
        PrsId expectedPrsId = new() { Id = "500", Policy = TestConstantsRazzle.SigningPolicyPreproduction };
        PrsId actualPrsId = prsIdProviderUnderTest.GetPrsId("cs", AlgorithmType.Sha2, HashType.File, "product", "any", SigningType.ReleaseSignAlways);

        Assert.AreEqual(expectedPrsId, actualPrsId);
    }

    [TestMethod]
    [DeploymentItem("TestData\\TestPolicies.xml")]
    public void GetPrsIdReturnsCorrectlyForProductionSigning()
    {
        Variables.SigningPolicyFile = TestPoliciesFile;
        Variables.SigningPolicyName = TestConstantsRazzle.SigningPolicyProduction;

        PrsIdProvider prsIdProviderUnderTest = BaseAutoMock.Create<PrsIdProvider>();
        PrsId expectedPrsId = new() { Id = "200", Policy = TestConstantsRazzle.SigningPolicyProduction };
        PrsId actualPrsId = prsIdProviderUnderTest.GetPrsId("cs", AlgorithmType.Sha2, HashType.File, "product", "any", SigningType.ReleaseSignAlways);

        Assert.AreEqual(expectedPrsId, actualPrsId);
    }

    [TestMethod]
    [DeploymentItem("TestData\\TestPolicies.xml")]
    public void GetPrsIdReturnsPreproductionWhenSigningPolicyIsFlightAndSigningTypeIsReleaseSignAlways()
    {
        Variables.SigningPolicyFile = TestPoliciesFile;
        Variables.SigningPolicyName = TestConstantsRazzle.SigningPolicyPreproduction;

        PrsIdProvider prsIdProviderUnderTest = BaseAutoMock.Create<PrsIdProvider>();
        PrsId expectedPrsId = new() { Id = "500", Policy = TestConstantsRazzle.SigningPolicyPreproduction };
        PrsId actualPrsId = prsIdProviderUnderTest.GetPrsId("cs", AlgorithmType.Sha2, HashType.File, "product", "any", SigningType.ReleaseSignAlways);

        Assert.AreEqual(expectedPrsId, actualPrsId);
    }

    [TestMethod]
    [DeploymentItem("TestData\\TestPolicies.xml")]
    public void GetPrsIdReturnsCorrectlyForCpuType()
    {
        Variables.SigningPolicyFile = TestPoliciesFile;
        Variables.SigningPolicyName = TestConstantsRazzle.SigningPolicyPreproduction;

        PrsIdProvider prsIdProviderUnderTest = BaseAutoMock.Create<PrsIdProvider>();
        PrsId expectedPrsId = new() { Id = "644", Policy = TestConstantsRazzle.SigningPolicyPreproduction };
        PrsId actualPrsId = prsIdProviderUnderTest.GetPrsId("cs", AlgorithmType.Sha2, HashType.File, "product", "arm", SigningType.ReleaseSignAlways);

        Assert.AreEqual(expectedPrsId, actualPrsId);
    }

    [TestMethod]
    [DeploymentItem("TestData\\TestPolicies.xml")]
    public void GetPrsIdReturnCorrectlyWhenUrtVersionNotOne()
    {
        Variables.SigningPolicyFile = TestPoliciesFile;
        Variables.SigningPolicyName = TestConstantsRazzle.SigningPolicyPreproduction;
        Variables.StrongNameCopsId = "72";

        PrsIdProvider prsIdProviderUnderTest = BaseAutoMock.Create<PrsIdProvider>();
        PrsId expectedPrsId = new() { Id = "72", Policy = TestConstantsRazzle.SigningPolicyPreproduction };

        PrsId actualPrsId = prsIdProviderUnderTest.GetStrongNamePrsId(SigningType.ReleaseSignAlways);
        Assert.AreEqual(expectedPrsId, actualPrsId, "PRS IDs is not Id '{0}', Policy '{1}'.", expectedPrsId.Id, expectedPrsId.Policy);
    }

    [TestMethod]
    [DeploymentItem("TestData\\TestPolicies.xml")]
    public void GetPrsIdUsesAnyArchitectureWhenGivenIsNotFound()
    {
        Variables.SigningPolicyFile = TestPoliciesFile;
        Variables.SigningPolicyName = TestConstantsRazzle.SigningPolicyPreproduction;

        PrsIdProvider prsIdProviderUnderTest = BaseAutoMock.Create<PrsIdProvider>();
        PrsId expectedPrsId = new() { Id = "500", Policy = TestConstantsRazzle.SigningPolicyPreproduction };

        // There is no x86 version of this tuple. This should return the "any" version
        PrsId actualPrsId = prsIdProviderUnderTest.GetPrsId("cs", AlgorithmType.Sha2, HashType.File, "product", "x86", SigningType.ReleaseSignAlways);

        Assert.AreEqual(expectedPrsId, actualPrsId, "PRS IDs is not ID '{0}', Policy '{1}'.", expectedPrsId, expectedPrsId.Policy);
    }

    [TestMethod]
    [DeploymentItem("TestData\\TestPolicies.xml")]
    [DataRow(GenericConstants.DisabledPrsId, "Test")]
    [DataRow(GenericConstants.LegacyDisabledPrsId, "LegacyTest")]
    public void GetPrsIdParsesDisabledPrsIdCorrectly(string disabledPrsId, string eku)
    {
        Variables.SigningPolicyFile = TestPoliciesFile;
        Variables.SigningPolicyName = TestConstantsRazzle.SigningPolicyFlight;

        PrsIdProvider prsIdProviderUnderTest = BaseAutoMock.Create<PrsIdProvider>();
        PrsId expectedPrsId = new() { Id = disabledPrsId, Policy = TestConstantsRazzle.SigningPolicyFlight };
        PrsId actualPrsId = prsIdProviderUnderTest.GetPrsId(eku, AlgorithmType.Sha2, HashType.File, "product", "arm", SigningType.FlightSignAlways);

        Assert.AreEqual(expectedPrsId, actualPrsId, $"PRS IDs is not ID '{expectedPrsId.Id}', Policy '{expectedPrsId.Policy}'.");
    }

    [TestMethod]
    [DeploymentItem("TestData\\TestPolicies.xml")]
    public void GetPrsIdReturnsDefaultWhenNoMatchFoundAndLogsError()
    {
        Variables.SigningPolicyFile = TestPoliciesFile;
        Variables.SigningPolicyName = TestConstantsRazzle.SigningPolicyFlight;

        PrsIdProvider prsIdProviderUnderTest = BaseAutoMock.Create<PrsIdProvider>();
        PrsId expectedPrsId = new() { Id = GenericConstants.DisabledPrsId, Policy = "Unmapped" };
        PrsId actualPrsId = prsIdProviderUnderTest.GetPrsId("dummy", AlgorithmType.Sha2, HashType.File, "product", "arm", SigningType.FlightSignAlways);

        Assert.AreEqual(expectedPrsId, actualPrsId, $"PRS IDs is not ID '{expectedPrsId.Id}', Policy '{expectedPrsId.Policy}'.");
        Assert.IsTrue(LogErrorMessages.Count > 0);
    }
}