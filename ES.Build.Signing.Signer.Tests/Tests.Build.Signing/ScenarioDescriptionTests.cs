// <copyright file="ScenarioDescriptionTests.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Signer.Tests;

[TestClass]
public sealed class ScenarioDescriptionTests : TestBase
{
    [TestMethod]
    [ExpectedException(typeof(ArgumentException))]
    public void ConstructorThrowsWhenScenarioNameNull()
    {
        ScenarioDescription description = new(null);
    }

    [TestMethod]
    [ExpectedException(typeof(ArgumentException))]
    public void ConstructorThrowsWhenEkuTypeNull()
    {
        ScenarioDescription description = new(null, AlgorithmType.Sha2, HashType.File);
    }
}