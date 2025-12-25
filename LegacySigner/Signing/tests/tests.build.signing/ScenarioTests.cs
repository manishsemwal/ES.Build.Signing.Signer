// ----------------------------------------------------------------------------------------
// <copyright file="ScenarioTests.cs" company="Microsoft">
//      Copyright (c) Microsoft. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Internal.Windows.Tools.Signing.Tests
{
    using System;
    using Microsoft.Build.Signing;
    using VisualStudio.TestTools.UnitTesting;

    [TestClass]
    public sealed class ScenarioTests
    {
        private Scenario testScenario;

        [TestInitialize]
        public void TestInitialize()
        {
            this.testScenario = new Scenario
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
            Assert.IsFalse(this.testScenario.Equals(null), "Equals returning true on null value.");
        }

        [TestMethod]
        public void ObjectsAreNotEqualWhenTypesAreNotEqual()
        {
            Assert.IsFalse(this.testScenario.Equals(new Exception()), "Equals returning true when types are not equal.");
        }

        [TestMethod]
        public void ObjectsAreEqualWhenEverythingIsEqual()
        {
            Scenario scenario = new Scenario
            {
                Name = "TestScenario",
                EkuType = "TestEku",
                Algorithm = AlgorithmType.Sha2,
                Hash = HashType.File
            };

            Assert.AreEqual(scenario, this.testScenario, "Instances are not equal even though names and trios are the same.");
        }

        [TestMethod]
        public void ObjectsAreEqualWhenNamesAreEqualButTrioIsDifferent()
        {
            Scenario scenario = new Scenario
            {
                Name = "TestScenario",
                EkuType = "BadEku",
                Algorithm = AlgorithmType.Sha1,
                Hash = HashType.Block
            };

            Assert.AreEqual(scenario, this.testScenario, "Instances are not equal even though names are the same.");
        }

        [TestMethod]
        public void ObjectsAreNotEqualWhenNamesAreNotEqualAndTrioIsEqual()
        {
            Scenario scenario = new Scenario
            {
                Name = "BadScenario",
                EkuType = "TestEku",
                Algorithm = AlgorithmType.Sha2,
                Hash = HashType.File
            };

            Assert.AreNotEqual(scenario, this.testScenario, "Instances are equal even though names are different.");
        }

        [TestMethod]
        public void ObjectsAreEqualWhenOneHasNoNameAndTrioIsEqual()
        {
            Scenario scenario = new Scenario
            {
                EkuType = "TestEku",
                Algorithm = AlgorithmType.Sha2,
                Hash = HashType.File
            };

            Assert.AreEqual(scenario, this.testScenario, "Instances are not equal even though one has no name, and trios are the same.");
        }

        [TestMethod]
        public void ObjectsAreNotEqualWhenOneHasNoNameAndTriosAreNotEqual()
        {
            Scenario scenario = new Scenario
            {
                EkuType = "BadEku",
                Algorithm = AlgorithmType.Sha1,
                Hash = HashType.Block
            };

            Assert.AreNotEqual(scenario, this.testScenario, "Instances are equal even though one has no name and trios are different.");
        }
    }
}
