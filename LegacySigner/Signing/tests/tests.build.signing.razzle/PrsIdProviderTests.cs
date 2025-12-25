// ----------------------------------------------------------------------------------------
// <copyright file="PrsIdProviderTests.cs" company="Microsoft">
//      Copyright (c) Microsoft. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Internal.Windows.Tools.Signing.Razzle.Tests
{
    using System;
    using Autofac;
    using Autofac.Extras.Moq;
    using Microsoft.Build.Signing;
    using Moq;
    using VisualStudio.TestTools.UnitTesting;
    using PrsIdProvider = Microsoft.Build.Signing.Razzle.PrsIdProvider;

    [TestClass]
    public sealed class PrsIdProviderTests
    {
        private const string TestPoliciesFile = "TestPolicies.xml";

        private AutoMock BaseAutoMock { get; set; }

        [TestInitialize]
        public void TestInitialize()
        {
            BaseAutoMock = AutoMock.GetLoose();
        }

        [TestMethod]
        [ExpectedException(typeof(System.Xml.XmlException))]
        [DeploymentItem("TestData\\TestPolicyFileInvalidXml.xml")]
        public void GetPrsIdThrowsWhenPolicyFileXmlFormatIsCorrupt()
        {
            BaseAutoMock.Mock<IBuildConfigProvider>()
                .Setup(x => x.GetConfig(It.IsAny<string>()))
                .Returns("TestPolicyFileInvalidXml.xml");
            PrsIdProvider prsIdProviderUnderTest = BaseAutoMock.Create<PrsIdProvider>();
            prsIdProviderUnderTest.GetPrsId("cs", AlgorithmType.Sha2, HashType.File, "product", "any", SigningType.TestSignOnly);
        }

        [TestMethod]
        [ExpectedException(typeof(SignerException))]
        [DeploymentItem("TestData\\TestPolicies.xml")]
        public void GetPrsIdThrowsWhenSigningtypeNotInPolicyData()
        {
            BaseAutoMock.Mock<IBuildConfigProvider>()
                .Setup(x => x.GetConfig(It.IsAny<string>()))
                .Returns(TestPoliciesFile);
            PrsIdProvider prsIdProviderUnderTest = BaseAutoMock.Create<PrsIdProvider>();
            PrsId expectedPrsId = new PrsId { Id = 10500, Policy = TestConstants.SigningPolicyFlight };
            PrsId actualPrsId = prsIdProviderUnderTest.GetPrsId("missingProduction", AlgorithmType.Sha2, HashType.File, "product", "arm", SigningType.TestSignOnly);
        }
        
        [TestMethod]
        [DeploymentItem("TestData\\TestPolicies.xml")]
        public void GetPrsIdReturnsCorrectlyForPolicyCasing()
        {
            BaseAutoMock.Mock<IBuildConfigProvider>()
                .SetupSequence(x => x.GetConfig(It.IsAny<string>()))
                .Returns(TestPoliciesFile)
                .Returns(TestConstants.SigningPolicyFlight);
            PrsIdProvider prsIdProviderUnderTest = BaseAutoMock.Create<PrsIdProvider>();
            PrsId expectedPrsId = new PrsId { Id = 10500, Policy = TestConstants.SigningPolicyFlight };
            PrsId actualPrsId = prsIdProviderUnderTest.GetPrsId("cs", AlgorithmType.Sha2, HashType.File, "product", "any", SigningType.FlightSignAlways);

            Assert.AreEqual(expectedPrsId, actualPrsId);
        }

        [TestMethod]
        [DeploymentItem("TestData\\TestPolicies.xml")]
        public void GetPrsIdReturnsCorrectlyForFlightSigning()
        {
            BaseAutoMock.Mock<IBuildConfigProvider>()
                .SetupSequence(x => x.GetConfig(It.IsAny<string>()))
                .Returns(TestPoliciesFile)
                .Returns(TestConstants.SigningPolicyFlight);
            PrsIdProvider prsIdProviderUnderTest = BaseAutoMock.Create<PrsIdProvider>();
            PrsId expectedPrsId = new PrsId { Id = 10500, Policy = TestConstants.SigningPolicyFlight };
            PrsId actualPrsId = prsIdProviderUnderTest.GetPrsId("cs", AlgorithmType.Sha2, HashType.File, "product", "any", SigningType.FlightSignAlways);

            Assert.AreEqual(expectedPrsId, actualPrsId);
        }

        [TestMethod]
        [DeploymentItem("TestData\\TestPolicies.xml")]
        public void GetPrsIdReturnsCorrectlyForPreproductionSigning()
        {
            BaseAutoMock.Mock<IBuildConfigProvider>()
                .SetupSequence(x => x.GetConfig(It.IsAny<string>()))
                .Returns(TestPoliciesFile)
                .Returns(TestConstants.SigningPolicyPreproduction);
            PrsIdProvider prsIdProviderUnderTest = BaseAutoMock.Create<PrsIdProvider>();
            PrsId expectedPrsId = new PrsId { Id = 500, Policy = TestConstants.SigningPolicyPreproduction };
            PrsId actualPrsId = prsIdProviderUnderTest.GetPrsId("cs", AlgorithmType.Sha2, HashType.File, "product", "any", SigningType.ReleaseSignAlways);

            Assert.AreEqual(expectedPrsId, actualPrsId);
        }

        [TestMethod]
        [DeploymentItem("TestData\\TestPolicies.xml")]
        public void GetPrsIdReturnsCorrectlyForProductionSigning()
        {
            BaseAutoMock.Mock<IBuildConfigProvider>()
                .SetupSequence(x => x.GetConfig(It.IsAny<string>()))
                .Returns(TestPoliciesFile)
                .Returns(TestConstants.SigningPolicyProduction);
            PrsIdProvider prsIdProviderUnderTest = BaseAutoMock.Create<PrsIdProvider>();
            PrsId expectedPrsId = new PrsId { Id = 200, Policy = TestConstants.SigningPolicyProduction };
            PrsId actualPrsId = prsIdProviderUnderTest.GetPrsId("cs", AlgorithmType.Sha2, HashType.File, "product", "any", SigningType.ReleaseSignAlways);

            Assert.AreEqual(expectedPrsId, actualPrsId);
        }

        [TestMethod]
        [DeploymentItem("TestData\\TestPolicies.xml")]
        public void GetPrsIdReturnsPreproductionWhenSigningPolicyIsFlightAndSigningTypeIsReleaseSignAlways()
        {
            BaseAutoMock.Mock<IBuildConfigProvider>()
                .SetupSequence(x => x.GetConfig(It.IsAny<string>()))
                .Returns(TestPoliciesFile)
                .Returns(TestConstants.SigningPolicyPreproduction);
            PrsIdProvider prsIdProviderUnderTest = BaseAutoMock.Create<PrsIdProvider>();
            PrsId expectedPrsId = new PrsId { Id = 500, Policy = TestConstants.SigningPolicyPreproduction };
            PrsId actualPrsId = prsIdProviderUnderTest.GetPrsId("cs", AlgorithmType.Sha2, HashType.File, "product", "any", SigningType.ReleaseSignAlways);

            Assert.AreEqual(expectedPrsId, actualPrsId);
        }

        [TestMethod]
        [DeploymentItem("TestData\\TestPolicies.xml")]
        public void GetPrsIdReturnsCorrectlyForCpuType()
        {
            BaseAutoMock.Mock<IBuildConfigProvider>()
                .SetupSequence(x => x.GetConfig(It.IsAny<string>()))
                .Returns(TestPoliciesFile)
                .Returns(TestConstants.SigningPolicyPreproduction);

            PrsIdProvider prsIdProviderUnderTest = BaseAutoMock.Create<PrsIdProvider>();
            PrsId expectedPrsId = new PrsId { Id = 644, Policy = TestConstants.SigningPolicyPreproduction };
            PrsId actualPrsId = prsIdProviderUnderTest.GetPrsId("cs", AlgorithmType.Sha2, HashType.File, "product", "arm", SigningType.ReleaseSignAlways);

            Assert.AreEqual(expectedPrsId, actualPrsId);
        }

        [TestMethod]
        [ExpectedException(typeof(ArgumentException))]
        [DeploymentItem("TestData\\TestPolicies.xml")]
        public void GetPrsIdThrowsWhenUrtVersionNull()
        {
            BaseAutoMock.Mock<IBuildConfigProvider>()
                .Setup(x => x.GetConfig(It.IsAny<string>()))
                .Returns(TestPoliciesFile);
            PrsIdProvider prsIdProviderUnderTest = BaseAutoMock.Create<PrsIdProvider>();
            prsIdProviderUnderTest.GetPrsId(null, SigningType.TestSignOnly);
        }

        [TestMethod]
        [DeploymentItem("TestData\\TestPolicies.xml")]
        public void GetPrsIdReturnCorrectlyWhenUrtVersionOne()
        {
            BaseAutoMock.Mock<IBuildConfigProvider>()
                .SetupSequence(x => x.GetConfig(It.IsAny<string>()))
                .Returns(TestPoliciesFile)
                .Returns(TestConstants.SigningPolicyPreproduction);

            PrsIdProvider prsIdProviderUnderTest = BaseAutoMock.Create<PrsIdProvider>();
            PrsId expectedPrsId = new PrsId { Id = 35, Policy = TestConstants.SigningPolicyPreproduction };
            PrsId actualPrsId = prsIdProviderUnderTest.GetPrsId("1.1", SigningType.ReleaseSignAlways);

            Assert.AreEqual(expectedPrsId, actualPrsId, "PRS IDs is not Id '{0}', Policy '{1}'.", expectedPrsId.Id, expectedPrsId.Policy);
        }

        [TestMethod]
        [DeploymentItem("TestData\\TestPolicies.xml")]
        public void GetPrsIdReturnCorrectlyWhenUrtVersionNotOne()
        {
            BaseAutoMock.Mock<IBuildConfigProvider>()
                .SetupSequence(x => x.GetConfig(It.IsAny<string>()))
                .Returns(TestPoliciesFile)
                .Returns(TestConstants.SigningPolicyPreproduction);
            PrsIdProvider prsIdProviderUnderTest = BaseAutoMock.Create<PrsIdProvider>();
            PrsId expectedPrsId = new PrsId { Id = 72, Policy = TestConstants.SigningPolicyPreproduction };
            PrsId actualPrsId = prsIdProviderUnderTest.GetPrsId("4.0", SigningType.ReleaseSignAlways);
            Assert.AreEqual(expectedPrsId, actualPrsId, "PRS IDs is not Id '{0}', Policy '{1}'.", expectedPrsId.Id, expectedPrsId.Policy);
        }


        [TestMethod]
        [DeploymentItem("TestData\\TestPolicies.xml")]
        public void GetPrsIdUsesAnyArchitectureWhenGivenIsNotFound()
        {
            BaseAutoMock.Mock<IBuildConfigProvider>()
                .SetupSequence(x => x.GetConfig(It.IsAny<string>()))
                .Returns(TestPoliciesFile)
                .Returns(TestConstants.SigningPolicyPreproduction);
            PrsIdProvider prsIdProviderUnderTest = BaseAutoMock.Create<PrsIdProvider>();
            PrsId expectedPrsId = new PrsId { Id = 500, Policy = TestConstants.SigningPolicyPreproduction };

            // There is no x86 version of this tuple. This should return the "any" version
            PrsId actualPrsId = prsIdProviderUnderTest.GetPrsId("cs", AlgorithmType.Sha2, HashType.File, "product", "x86", SigningType.ReleaseSignAlways);

            Assert.AreEqual(expectedPrsId, actualPrsId, "PRS IDs is not ID '{0}', Policy '{1}'.", expectedPrsId, expectedPrsId.Policy);
        }
    }
}
