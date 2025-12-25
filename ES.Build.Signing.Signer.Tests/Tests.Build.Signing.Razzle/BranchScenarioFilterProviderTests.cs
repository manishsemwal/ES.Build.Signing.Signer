// <copyright file="BranchScenarioFilterProviderTests.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Signer.Tests;

using Autofac.Core;

[TestClass]
[DeploymentItem("TestData\\TestScenarioFilters.xml")]
public sealed class BranchScenarioFilterProviderTests : TestBase
{
    private AutoMock BaseAutoMock { get; set; }

    [TestInitialize]
    public override void TestInitialize()
    {
        base.TestInitialize();
        BaseAutoMock = AutoMock.GetLoose();
    }

    [TestMethod]
    [ExpectedException(typeof(FileNotFoundException))]
    public void ConstructorThrowsWhenConfigPathDoesNotExist()
    {
        Variables.SigningPolicyScenarioFilter = "doesntexist";
        try
        {
            BaseAutoMock.Create<BranchScenarioFilterProvider>();
        }
        catch (DependencyResolutionException e)
        {
            throw e.GetBaseException();
        }
    }

    [TestMethod]
    [DeploymentItem("TestData\\EmptyScenarioFilters.xml")]
    public void GetScenariosReturnsNullWhenNoFilters()
    {
        Variables.SigningPolicyScenarioFilter = "EmptyScenarioFilters.xml";
        var testProvider = BaseAutoMock.Create<BranchScenarioFilterProvider>();

        Assert.IsNull(testProvider.GetScenarios(string.Empty), "Scenarios were returned instead of null.");
    }

    [TestMethod]
    public void GetScenariosReturnsNullWhenKeyNullOrWhitespace()
    {
        Variables.SigningPolicyScenarioFilter = "TestScenarioFilters.xml";
        Variables._BuildBranch = string.Empty;
        var testProvider = BaseAutoMock.Create<BranchScenarioFilterProvider>();

        Assert.IsNull(testProvider.GetScenarios(string.Empty), "Scenarios were returned instead of null.");
    }

    [TestMethod]
    public void GetScenariosReturnsNullWhenKeyNotFound()
    {
        Variables.SigningPolicyScenarioFilter = "TestScenarioFilters.xml";
        var testProvider = BaseAutoMock.Create<BranchScenarioFilterProvider>();
        Assert.IsNull(testProvider.GetScenarios(string.Empty), "Scenarios were returned instead of null.");
    }

    [TestMethod]
    public void GetScenariosReturnsScenariosWhenExactMatchFound()
    {
        Variables.SigningPolicyScenarioFilter = "TestScenarioFilters.xml";
        Variables._BuildBranch = "foo";
        var testProvider = BaseAutoMock.Create<BranchScenarioFilterProvider>();

        IEnumerable<Scenario> scenarios = testProvider.GetScenarios(string.Empty);
        Assert.IsNotNull(scenarios, "Null was returned instead of scenarios.");
        Assert.AreEqual(scenarios.SingleOrDefault(), new Scenario { Name = "TestScenario" }, "Returned Scenarios does not contain correct Scenario.");
    }

    [TestMethod]
    public void GetScenariosReturnsScenariosWhenWildCardMatchFound()
    {
        Variables.SigningPolicyScenarioFilter = "TestScenarioFilters.xml";
        Variables._BuildBranch = "barfoo";
        var testProvider = BaseAutoMock.Create<BranchScenarioFilterProvider>();

        IEnumerable<Scenario> scenarios = testProvider.GetScenarios(string.Empty);
        Assert.IsNotNull(scenarios, "Null was returned instead of scenarios.");
        Assert.AreEqual(scenarios.SingleOrDefault(), new Scenario { EkuType = "cs", Algorithm = AlgorithmType.Sha2, Hash = HashType.File }, "Returned Scenarios does not contain correct Scenario.");
    }

    [TestMethod]
    public void GetScenariosReturnsScenariosWhenArchitectureFound()
    {
        Variables.SigningPolicyScenarioFilter = "TestScenarioFilters.xml";
        Variables._BuildBranch = "baz";
        var testProvider = BaseAutoMock.Create<BranchScenarioFilterProvider>();

        IEnumerable<Scenario> scenarios = testProvider.GetScenarios("x86");
        Assert.IsNotNull(scenarios, "Null was returned instead of scenarios.");
        var winningScenario = scenarios.SingleOrDefault();
        Assert.AreEqual(new Scenario { EkuType = "cs", Algorithm = AlgorithmType.Sha2, Hash = HashType.File }, winningScenario, "Returned Scenarios does not contain correct Scenario.");
        Assert.AreEqual(ArchitectureType.x86, winningScenario.ArchitectureCertificateInfos.FirstOrDefault().ArchitectureType);
    }

    [TestMethod]
    public void GetScenariosReturnsScenariosWhenAnyArchitectureFound()
    {
        Variables.SigningPolicyScenarioFilter = "TestScenarioFilters.xml";
        Variables._BuildBranch = "quux";
        var testProvider = BaseAutoMock.Create<BranchScenarioFilterProvider>();

        IEnumerable<Scenario> scenarios = testProvider.GetScenarios("x86");
        Assert.IsNotNull(scenarios, "Null was returned instead of scenarios.");
        var winningScenario = scenarios.SingleOrDefault();
        Assert.AreEqual(new Scenario { EkuType = "cs", Algorithm = AlgorithmType.Sha2, Hash = HashType.File }, winningScenario, "Returned Scenarios does not contain correct Scenario.");
        Assert.AreEqual(ArchitectureType.any, winningScenario.ArchitectureCertificateInfos.FirstOrDefault().ArchitectureType);
    }

    [TestMethod]
    public void GetScenariosReturnsScenariosWhenNullArchitectureFound()
    {
        Variables.SigningPolicyScenarioFilter = "TestScenarioFilters.xml";
        Variables._BuildBranch = "barfoo";
        var testProvider = BaseAutoMock.Create<BranchScenarioFilterProvider>();

        List<Scenario> scenarios = testProvider.GetScenarios("x86");
        Assert.IsNotNull(scenarios, "Null was returned instead of scenarios.");
        var winningScenario = scenarios.SingleOrDefault();
        Assert.AreEqual(1, scenarios.Count);
        Assert.AreEqual(winningScenario.Name, "bar* branch wildcard test");
        Assert.AreEqual(new Scenario { EkuType = "cs", Algorithm = AlgorithmType.Sha2, Hash = HashType.File }, winningScenario, "Returned Scenarios does not contain correct Scenario.");
    }

    [TestMethod]
    public void GetScenariosReturnsEmptyWhenArchitectureNotFound()
    {
        Variables.SigningPolicyScenarioFilter = "TestScenarioFilters.xml";
        Variables._BuildBranch = "baz";
        var testProvider = BaseAutoMock.Create<BranchScenarioFilterProvider>();

        IEnumerable<Scenario> scenarios = testProvider.GetScenarios(ArchitectureType.arm.ToString());
        Assert.IsNotNull(scenarios, "Null was returned instead of scenarios.");
        Assert.IsFalse(scenarios.Any());
    }
}