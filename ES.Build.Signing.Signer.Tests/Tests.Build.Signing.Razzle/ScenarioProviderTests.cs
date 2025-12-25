// <copyright file="ScenarioProviderTests.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Signer.Tests;

using System.IO;
using System.Runtime.Serialization;
using ES.Build.Signing.Data;

[TestClass]
[DeploymentItem("TestData\\TestScenarios.xml")]
public sealed class ScenarioProviderTests : TestBase
{
    private const string TestScenario = "TestScenario";
    private const string TestCertificateInfo = "TestCertificateInfo";
    private const string TestCertificateInfo2 = "TestCertificateInfo2";
    private const string TestCertificateInfoArm = "TestCertificateInfoArm";
    private ScenarioProvider TestProvider;

    [TestInitialize]
    public override void TestInitialize()
    {
        base.TestInitialize();

        // Use the current directory that the tests are running from.
        TestProvider = new ScenarioProvider("TestScenarios.xml");
    }

    [TestMethod]
    public void ConstructorUsesDefaultPathForNull()
    {
        ScenarioProvider testProvider = new(null);

        Assert.AreEqual(ResourceConstants.ScenariosFilePath, testProvider.ScenariosFilePath);
    }

    [TestMethod]
    [ExpectedException(typeof(ArgumentNullException))]
    public void GetScenarioThrowsWhenScenarioDescriptionNull()
    {
        TestProvider.GetScenario(null);
    }

    [TestMethod]
    [ExpectedException(typeof(FileNotFoundException))]
    public void GetScenarioThrowsWhenScenariosXmlDoesNotExist()
    {
        TestProvider = new ScenarioProvider("foo.xml");
        TestProvider.GetScenario(new ScenarioDescription(TestScenario));
    }

    [TestMethod]
    [DeploymentItem("TestData\\TestFakeSchema.xml")]
    [ExpectedException(typeof(InvalidOperationException))]
    public void GetScenarioThrowsWhenScenarioSchemaNotCorrect()
    {
        TestProvider = new ScenarioProvider("TestFakeSchema.xml");
        TestProvider.GetScenario(new ScenarioDescription(TestScenario));
    }

    [TestMethod]
    [ExpectedException(typeof(ArgumentException))]
    public void GetScenarioThrowsWhenScenarioDoesNotExist()
    {
        TestProvider.GetScenario(new ScenarioDescription("foo"));
    }

    [TestMethod]
    [ExpectedException(typeof(SerializationException))]
    public void GetScenarioThrowsWhenScenarioMissingName()
    {
        TestProvider.GetScenario(new ScenarioDescription("cs1", AlgorithmType.Sha2, HashType.File));
    }

    [TestMethod]
    [ExpectedException(typeof(SerializationException))]
    public void GetScenarioThrowsWhenScenarioMissingAlgorithm()
    {
        TestProvider.GetScenario(new ScenarioDescription("MissingAlgorithm"));
    }

    [TestMethod]
    [ExpectedException(typeof(SerializationException))]
    public void GetScenarioThrowsWhenScenarioMissingEku()
    {
        TestProvider.GetScenario(new ScenarioDescription("MissingEku"));
    }

    [TestMethod]
    [ExpectedException(typeof(SerializationException))]
    public void GetScenarioThrowsWhenScenarioMissingHash()
    {
        TestProvider.GetScenario(new ScenarioDescription("MissingHash"));
    }

    [TestMethod]
    [ExpectedException(typeof(SerializationException))]
    public void GetScenarioThrowsWhenScenarioMissingAllCertInfo()
    {
        TestProvider.GetScenario(new ScenarioDescription("MissingAllCertificateInfo"));
    }

    [TestMethod]
    public void GetScenarioDoesNotThrowsWhenScenarioMissingDefaultCertInfo()
    {
        TestProvider.GetScenario(new ScenarioDescription("MissingDefaultCertInfo"));
    }

    [TestMethod]
    public void GetScenarioDoesNotThrowsWhenScenarioMissingArchitectureCertInfo()
    {
        TestProvider.GetScenario(new ScenarioDescription("MissingArchitectureCertInfo"));
    }

    [TestMethod]
    public void GetScenarioByNameReturnsScenarioCorrectly()
    {
        ScenarioDescription scenarioDescription = new(TestScenario);
        ValidateScenario(TestProvider.GetScenario(scenarioDescription));
    }

    [TestMethod]
    public void GetScenarioByOverridesReturnsScenarioCorrectly()
    {
        ValidateScenario(TestProvider.GetScenario(new ScenarioDescription("cs", AlgorithmType.Sha2, HashType.File)));
    }

    private static void ValidateScenario(Scenario scenario)
    {
        const AlgorithmType ExpectedAlgorithm = AlgorithmType.Sha2;
        const HashType ExpectedHash = HashType.File;
        const string ExpectedEku = "cs";
        const int ExpectedArchCount = 1;
        const ArchitectureType ExpectedArchitecture = ArchitectureType.arm;
        string[] expectedCertificateInfos = [TestCertificateInfo, TestCertificateInfo2];
        string[] expectedArchCertificateInfos = [TestCertificateInfoArm];

        Assert.AreEqual(ExpectedAlgorithm, scenario.Algorithm, "Algorithm is not '{0}'.", ExpectedAlgorithm);
        Assert.AreEqual(ExpectedHash, scenario.Hash, "Hash is not '{0}'.", ExpectedHash);
        Assert.AreEqual(ExpectedEku, scenario.EkuType, "EKU is not '{0}'.", ExpectedEku);

        CollectionAssert.AreEquivalent(expectedCertificateInfos, scenario.CertificateInfos.ToArray(), "Certificate Infos are not equivalent.");

        Assert.AreEqual(ExpectedArchCount, scenario.ArchitectureCertificateInfos.FirstOrDefault().CertificateInfos.Count, $"Architecture count is not {ExpectedArchCount}.");
        Assert.AreEqual(ExpectedArchitecture, scenario.ArchitectureCertificateInfos.FirstOrDefault().ArchitectureType, $"Architecture certificate info does not contain '{ExpectedArchitecture}'.");
        CollectionAssert.AreEquivalent(expectedArchCertificateInfos, scenario.ArchitectureCertificateInfos.FirstOrDefault().CertificateInfos.ToArray(), "Architecture Certificate Infos are not equivalent.");
    }
}