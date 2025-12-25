// <copyright file="ScenarioTests.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Signer.Tests;

[TestClass]
public sealed class ScenarioTests : TestBase
{
    private Scenario TestScenario;

    [TestInitialize]
    public override void TestInitialize()
    {
        base.TestInitialize();
        TestScenario = new Scenario
        {
            Name = "TestScenario",
            EkuType = "TestEku",
            Algorithm = AlgorithmType.Sha2,
            Hash = HashType.File
        };
    }

    [TestMethod]
    public void ObjectsAreNotEqualWhenOneIsNull()
    {
        Assert.IsFalse(TestScenario.Equals(null), "Equals returning true on null value.");
    }

    [TestMethod]
    public void ObjectsAreNotEqualWhenTypesAreNotEqual()
    {
        Assert.IsFalse(TestScenario.Equals(new Exception()), "Equals returning true when types are not equal.");
    }

    [TestMethod]
    public void ObjectsAreEqualWhenEverythingIsEqual()
    {
        Scenario scenario = new()
        {
            Name = "TestScenario",
            EkuType = "TestEku",
            Algorithm = AlgorithmType.Sha2,
            Hash = HashType.File
        };

        Assert.AreEqual(scenario, TestScenario, "Instances are not equal even though names and trios are the same.");
    }

    [TestMethod]
    public void ObjectsAreEqualWhenNamesAreEqualButTrioIsDifferent()
    {
        Scenario scenario = new()
        {
            Name = "TestScenario",
            EkuType = "BadEku",
            Algorithm = AlgorithmType.Sha1,
            Hash = HashType.Block
        };

        Assert.AreEqual(scenario, TestScenario, "Instances are not equal even though names are the same.");
    }

    [TestMethod]
    public void ObjectsAreNotEqualWhenNamesAreNotEqualAndTrioIsEqual()
    {
        Scenario scenario = new()
        {
            Name = "BadScenario",
            EkuType = "TestEku",
            Algorithm = AlgorithmType.Sha2,
            Hash = HashType.File
        };

        Assert.AreNotEqual(scenario, TestScenario, "Instances are equal even though names are different.");
    }

    [TestMethod]
    public void ObjectsAreEqualWhenOneHasNoNameAndTrioIsEqual()
    {
        Scenario scenario = new()
        {
            EkuType = "TestEku",
            Algorithm = AlgorithmType.Sha2,
            Hash = HashType.File
        };

        Assert.AreEqual(scenario, TestScenario, "Instances are not equal even though one has no name, and trios are the same.");
    }

    [TestMethod]
    public void ObjectsAreNotEqualWhenOneHasNoNameAndTriosAreNotEqual()
    {
        Scenario scenario = new()
        {
            EkuType = "BadEku",
            Algorithm = AlgorithmType.Sha1,
            Hash = HashType.Block
        };

        Assert.AreNotEqual(scenario, TestScenario, "Instances are equal even though one has no name and trios are different.");
    }
}