// ----------------------------------------------------------------------------------------
// <copyright file="ScenarioProviderTests.cs" company="Microsoft">
//      Copyright (c) Microsoft. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Internal.Windows.Tools.Signing.Razzle.Tests
{
    using System;
    using System.IO;
    using System.Linq;
    using System.Runtime.Serialization;
    using Microsoft.Build.Signing;
    using VisualStudio.TestTools.UnitTesting;
    using ScenarioProvider = Microsoft.Build.Signing.Razzle.ScenarioProvider;

    [TestClass]
    [DeploymentItem("TestData\\TestScenarios.xml")]
    public sealed class ScenarioProviderTests
    {
        private const string TestScenario = "TestScenario";

        private const string TestCertificateInfo = "TestCertificateInfo";

        private const string TestCertificateInfo2 = "TestCertificateInfo2";

        private const string TestCertificateInfoArm = "TestCertificateInfoArm";

        private ScenarioProvider testProvider;

        [TestInitialize]
        public void TestInitialize()
        {
            this.testProvider = new ScenarioProvider("TestScenarios.xml"); // Use the current directory that the tests are running from.
        }

        [TestMethod]
        [ExpectedException(typeof(ArgumentException))]
        public void ConstructorThrowsWhenScenariosFilePathNull()
        {
            this.testProvider = new ScenarioProvider(null);
        }

        [TestMethod]
        [ExpectedException(typeof(ArgumentNullException))]
        public void GetScenarioThrowsWhenScenarioDescriptionNull()
        {
            this.testProvider.GetScenario(null);
        }

        [TestMethod]
        [ExpectedException(typeof(FileNotFoundException))]
        public void GetScenarioThrowsWhenScenariosXmlDoesNotExist()
        {
            this.testProvider = new ScenarioProvider("foo.xml");
            this.testProvider.GetScenario(new ScenarioDescription(TestScenario));
        }

        [TestMethod]
        [DeploymentItem("TestData\\TestFakeSchema.xml")]
        [ExpectedException(typeof(SerializationException))]
        public void GetScenarioThrowsWhenScenarioSchemaNotCorrect()
        {
            this.testProvider = new ScenarioProvider("TestFakeSchema.xml");
            this.testProvider.GetScenario(new ScenarioDescription(TestScenario));
        }

        [TestMethod]
        [ExpectedException(typeof(ArgumentException))]
        public void GetScenarioThrowsWhenScenarioDoesNotExist()
        {
            this.testProvider.GetScenario(new ScenarioDescription("foo"));
        }

        [TestMethod]
        [ExpectedException(typeof(SerializationException))]
        public void GetScenarioThrowsWhenScenarioMissingName()
        {
            this.testProvider.GetScenario(new ScenarioDescription("cs1", AlgorithmType.Sha2, HashType.File));
        }

        [TestMethod]
        [ExpectedException(typeof(SerializationException))]
        public void GetScenarioThrowsWhenScenarioMissingAlgorithm()
        {
            this.testProvider.GetScenario(new ScenarioDescription("MissingAlgorithm"));
        }

        [TestMethod]
        [ExpectedException(typeof(SerializationException))]
        public void GetScenarioThrowsWhenScenarioMissingEku()
        {
            this.testProvider.GetScenario(new ScenarioDescription("MissingEku"));
        }

        [TestMethod]
        [ExpectedException(typeof(SerializationException))]
        public void GetScenarioThrowsWhenScenarioMissingHash()
        {
            this.testProvider.GetScenario(new ScenarioDescription("MissingHash"));
        }

        [TestMethod]
        [ExpectedException(typeof(SerializationException))]
        public void GetScenarioThrowsWhenScenarioMissingAllCertInfo()
        {
            this.testProvider.GetScenario(new ScenarioDescription("MissingAllCertificateInfo"));
        }

        [TestMethod]
        public void GetScenarioDoesNotThrowsWhenScenarioMissingDefaultCertInfo()
        {
            this.testProvider.GetScenario(new ScenarioDescription("MissingDefaultCertInfo"));
        }

        [TestMethod]
        public void GetScenarioDoesNotThrowsWhenScenarioMissingArchitectureCertInfo()
        {
            this.testProvider.GetScenario(new ScenarioDescription("MissingArchitectureCertInfo"));
        }

        [TestMethod]
        public void GetScenarioByNameReturnsScenarioCorrectly()
        {
            ValidateScenario(this.testProvider.GetScenario(new ScenarioDescription(TestScenario)));
        }

        [TestMethod]
        public void GetScenarioByOverridesReturnsScenarioCorrectly()
        {
            ValidateScenario(this.testProvider.GetScenario(new ScenarioDescription("cs", AlgorithmType.Sha2, HashType.File)));
        }

        private static void ValidateScenario(Scenario scenario)
        {
            const AlgorithmType ExpectedAlgorithm = AlgorithmType.Sha2;
            const HashType ExpectedHash = HashType.File;
            const string ExpectedEku = "cs";
            const int ExpectedArchCount = 1;
            const string ExpectedArchitecture = "arm";
            string[] expectedCertificateInfos = { TestCertificateInfo, TestCertificateInfo2 };
            string[] expectedArchCertificateInfos = { TestCertificateInfoArm };

            Assert.AreEqual(ExpectedAlgorithm, scenario.Algorithm, "Algorithm is not '{0}'.", ExpectedAlgorithm);
            Assert.AreEqual(ExpectedHash, scenario.Hash, "Hash is not '{0}'.", ExpectedHash);
            Assert.AreEqual(ExpectedEku, scenario.EkuType, "EKU is not '{0}'.", ExpectedEku);

            CollectionAssert.AreEquivalent(expectedCertificateInfos, scenario.CertificateInfos.ToArray(), "Certificate Infos are not equivalent.");

            Assert.AreEqual(ExpectedArchCount, scenario.ArchitectureCertificateInfos.Count, "Architecture count is not {0}.", ExpectedArchCount);
            Assert.IsTrue(scenario.ArchitectureCertificateInfos.ContainsKey(ExpectedArchitecture), "Architecture certificate info does not contain '{0}'.", ExpectedArchitecture);
            CollectionAssert.AreEquivalent(expectedArchCertificateInfos, scenario.ArchitectureCertificateInfos[ExpectedArchitecture].ToArray(), "Architecture Certificate Infos are not equivalent.");
        }
    }
}
