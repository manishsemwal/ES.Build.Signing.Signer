// ----------------------------------------------------------------------------------------
// <copyright file="BranchScenarioFilterProviderTests.cs" company="Microsoft">
//      Copyright (c) Microsoft. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Internal.Windows.Tools.Signing.Razzle.Tests
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Autofac.Core;
    using Autofac.Extras.Moq;
    using Microsoft.Build.Common.OsgTools;
    using Microsoft.Build.Signing;
    using Microsoft.Build.Signing.Razzle;
    using Moq;
    using VisualStudio.TestTools.UnitTesting;

    [TestClass]
    [DeploymentItem("TestData\\TestScenarioFilters.xml")]
    public sealed class BranchScenarioFilterProviderTests
    {
        private const string BranchVariable = "_BuildBranch";

        private static string OriginalBuildBranch{ get; set; }

        private AutoMock BaseAutoMock { get; set; }

        [ClassInitialize]
        public static void ClassInitialize(TestContext context)
        {
            OriginalBuildBranch = Environment.GetEnvironmentVariable(BranchVariable);
        }

        [ClassCleanup]
        public static void ClassCleanup()
        {
            Environment.SetEnvironmentVariable(BranchVariable, OriginalBuildBranch);
        }

        [TestInitialize]
        public void TestInitialize()
        {
            BaseAutoMock = AutoMock.GetLoose();    
            Environment.SetEnvironmentVariable(BranchVariable, OriginalBuildBranch);
        }

        [TestMethod]
        [ExpectedException(typeof(System.IO.FileNotFoundException))]
        public void ConstructorThrowsWhenConfigPathDoesNotExist()
        {
            BaseAutoMock.Mock<IBuildConfigProvider>()
                .Setup(x => x.GetConfig(It.IsAny<string>()))
                .Returns("doesntexist");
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
            BaseAutoMock.Mock<IBuildConfigProvider>()
                .Setup(x => x.GetConfig(It.IsAny<string>()))
                .Returns("EmptyScenarioFilters.xml");

            var testProvider = BaseAutoMock.Create<BranchScenarioFilterProvider>();

            Assert.IsNull(testProvider.GetScenarios(String.Empty), "Scenarios were returned instead of null.");
        }
        
        [TestMethod]
        public void GetScenariosReturnsNullWhenKeyNullOrWhitespace()
        {
            BaseAutoMock.Mock<IBuildConfigProvider>()
                .Setup(x => x.GetConfig(It.IsAny<string>()))
                .Returns("TestScenarioFilters.xml");

            Environment.SetEnvironmentVariable(BranchVariable, string.Empty);
            var testProvider = BaseAutoMock.Create<BranchScenarioFilterProvider>();

            Assert.IsNull(testProvider.GetScenarios(String.Empty), "Scenarios were returned instead of null.");
        }

        [TestMethod]
        public void GetScenariosReturnsNullWhenKeyNotFound()
        {
            BaseAutoMock.Mock<IBuildConfigProvider>()
                .Setup(x => x.GetConfig(It.IsAny<string>()))
                .Returns("TestScenarioFilters.xml");

            var testProvider = BaseAutoMock.Create<BranchScenarioFilterProvider>();
            Assert.IsNull(testProvider.GetScenarios(String.Empty), "Scenarios were returned instead of null.");
        }

        [TestMethod]
        public void GetScenariosReturnsScenariosWhenExactMatchFound()
        {
            BaseAutoMock.Mock<IBuildConfigProvider>()
                .Setup(x => x.GetConfig(It.IsAny<string>()))
                .Returns("TestScenarioFilters.xml");

            Environment.SetEnvironmentVariable(BranchVariable, "foo");
            var testProvider = BaseAutoMock.Create<BranchScenarioFilterProvider>();

            IEnumerable<Scenario> scenarios = testProvider.GetScenarios(String.Empty);
            Assert.IsNotNull(scenarios, "Null was returned instead of scenarios.");
            Assert.AreEqual(scenarios.SingleOrDefault(), new Scenario { Name = "TestScenario" }, "Returned Scenarios does not contain correct Scenario.");
        }

        [TestMethod]
        public void GetScenariosReturnsScenariosWhenWildCardMatchFound()
        {
            BaseAutoMock.Mock<IBuildConfigProvider>()
                .Setup(x => x.GetConfig(It.IsAny<string>()))
                .Returns("TestScenarioFilters.xml");

            Environment.SetEnvironmentVariable(BranchVariable, "barfoo");
            var testProvider = BaseAutoMock.Create<BranchScenarioFilterProvider>();

            IEnumerable<Scenario> scenarios = testProvider.GetScenarios(String.Empty);
            Assert.IsNotNull(scenarios, "Null was returned instead of scenarios.");
            Assert.AreEqual(scenarios.SingleOrDefault(), new Scenario { EkuType = "cs", Algorithm = AlgorithmType.Sha2, Hash = HashType.File }, "Returned Scenarios does not contain correct Scenario.");
        }

        [TestMethod]
        public void GetScenariosReturnsScenariosWhenArchitectureFound()
        {
            BaseAutoMock.Mock<IBuildConfigProvider>()
               .Setup(x => x.GetConfig(It.IsAny<string>()))
               .Returns("TestScenarioFilters.xml");

            Environment.SetEnvironmentVariable(BranchVariable, "baz");
            var testProvider = BaseAutoMock.Create<BranchScenarioFilterProvider>();

            IEnumerable<Scenario> scenarios = testProvider.GetScenarios("x86");
            Assert.IsNotNull(scenarios, "Null was returned instead of scenarios.");
            var winningScenario = scenarios.SingleOrDefault();
            Assert.AreEqual(new Scenario { EkuType = "cs", Algorithm = AlgorithmType.Sha2, Hash = HashType.File }, winningScenario, "Returned Scenarios does not contain correct Scenario.");
            Assert.AreEqual("x86", winningScenario.ArchitectureCertificateInfos.FirstOrDefault().Key);
        }

        [TestMethod]
        public void GetScenariosReturnsScenariosWhenAnyArchitectureFound()
        {
            BaseAutoMock.Mock<IBuildConfigProvider>()
               .Setup(x => x.GetConfig(It.IsAny<string>()))
               .Returns("TestScenarioFilters.xml");

            Environment.SetEnvironmentVariable(BranchVariable, "quux");
            var testProvider = BaseAutoMock.Create<BranchScenarioFilterProvider>();

            IEnumerable<Scenario> scenarios = testProvider.GetScenarios("x86");
            Assert.IsNotNull(scenarios, "Null was returned instead of scenarios.");
            var winningScenario = scenarios.SingleOrDefault();
            Assert.AreEqual(new Scenario { EkuType = "cs", Algorithm = AlgorithmType.Sha2, Hash = HashType.File }, winningScenario, "Returned Scenarios does not contain correct Scenario.");
            Assert.AreEqual("any", winningScenario.ArchitectureCertificateInfos.FirstOrDefault().Key);
        }

        [TestMethod]
        public void GetScenariosReturnsScenariosWhenNullArchitectureFound()
        {
            BaseAutoMock.Mock<IBuildConfigProvider>()
               .Setup(x => x.GetConfig(It.IsAny<string>()))
               .Returns("TestScenarioFilters.xml");

            Environment.SetEnvironmentVariable(BranchVariable, "barfoo");
            var testProvider = BaseAutoMock.Create<BranchScenarioFilterProvider>();

            IEnumerable<Scenario> scenarios = testProvider.GetScenarios("x86");
            Assert.IsNotNull(scenarios, "Null was returned instead of scenarios.");
            var winningScenario = scenarios.SingleOrDefault();
            Assert.AreEqual(new Scenario { EkuType = "cs", Algorithm = AlgorithmType.Sha2, Hash = HashType.File }, winningScenario, "Returned Scenarios does not contain correct Scenario.");
        }

        [TestMethod]
        public void GetScenariosReturnsEmptyWhenArchitectureNotFound()
        {
            BaseAutoMock.Mock<IBuildConfigProvider>()
               .Setup(x => x.GetConfig(It.IsAny<string>()))
               .Returns("TestScenarioFilters.xml");

            Environment.SetEnvironmentVariable(BranchVariable, "baz");
            var testProvider = BaseAutoMock.Create<BranchScenarioFilterProvider>();

            IEnumerable<Scenario> scenarios = testProvider.GetScenarios("arm");
            Assert.IsNotNull(scenarios, "Null was returned instead of scenarios.");
            Assert.IsFalse(scenarios.Any());
        }
    }
}
