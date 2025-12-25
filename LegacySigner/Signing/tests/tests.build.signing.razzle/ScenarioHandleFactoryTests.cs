// ----------------------------------------------------------------------------------------
// <copyright file="ScenarioHandleFactoryTests.cs" company="Microsoft">
//      Copyright (c) Microsoft. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Internal.Windows.Tools.Signing.Razzle.Tests
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Autofac.Extras.Moq;
    using Microsoft.Build.Common.OsgTools;
    using Microsoft.Build.Signing;
    using Microsoft.Build.Signing.Razzle;
    using Moq;
    using VisualStudio.TestTools.UnitTesting;
    using ScenarioHandleFactory = Microsoft.Build.Signing.Razzle.ScenarioHandleFactory;

    [TestClass]
    public sealed class ScenarioHandleFactoryTests
    {
        private CertificateInfo TestCertificate => TestConstants.TestCertificateInfo();

        private const string TestCertificateName = "TestCertificateInfo";

        private CertificateInfo TestCertificate2 => TestConstants.TestCertificateInfo2();

        private const string TestCertificate2Name = "TestCertificateInfo2";

        private CertificateInfo TestCertificateArm => TestConstants.TestCertificateInfoArm();

        private const string TestCertificateArmName = "TestCertificateInfoArm";

        private ScenarioDescription TestDescription => new ScenarioDescription("cs", AlgorithmType.Sha2, HashType.File);

        private Scenario TestScenario => new Scenario
        {
            Name = "TestScenario",
            EkuType = "cs",
            Algorithm = AlgorithmType.Sha2,
            Hash = HashType.File,
            CertificateInfos = new List<string>
            {
                TestCertificateName,
                TestCertificate2Name,
            },
            ArchitectureCertificateInfos = new Dictionary<string, ICollection<string>>
            {
                {"arm", new[] { TestCertificateArmName }}
            }
        };

        private Scenario TrustedAppScenario => new Scenario
        {
            Name = "TrustedAppScenario",
            EkuType = "TrustedApp",
            Algorithm = AlgorithmType.Sha384,
            Hash = HashType.Page,
            CertificateInfos = new List<string>
            {
                TestCertificateName,
                TestCertificate2Name,
            },
        };

        private AutoMock BaseAutoMock { get; set; }

        [ClassCleanup]
        public static void ClassCleanup()
        {
            //Clean this up so its not leaked between tests
            Environment.SetEnvironmentVariable(TestConstants.BuildArchEnv, null);
        }

        [TestInitialize]
        public void TestInitialize()
        {
            Environment.SetEnvironmentVariable(TestConstants.BuildArchEnv, "x86");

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
            Scenario testScenario = new Scenario
            {
                Name = "TestScenario",
                Algorithm = AlgorithmType.Sha2,
                Hash = HashType.File,
                EkuType = "cs",
            };
            testScenario.ArchitectureCertificateInfos.Add("arm", new[] { "TestCertificateInfoArm" }); // Make sure there are no defaults.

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
            ScenarioDescription TestDescription = new ScenarioDescription("cs", AlgorithmType.Sha2, HashType.File);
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
        public void CreateReturnsCorrectlyInTrustedAppScenario()
        {
            BaseAutoMock.Mock<IScenarioProvider>()
                .Setup(x => x.GetScenario(It.IsAny<ScenarioDescription>()))
                .Returns(TrustedAppScenario);
            ScenarioDescription description = new ScenarioDescription("TrustedApp", AlgorithmType.Sha384, HashType.Page);
            VerifyScenarioHandle(BaseAutoMock.Create<ScenarioHandleFactory>().Create(description), "", description);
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

        private void VerifyScenarioHandle(ScenarioHandle handle, string arch = "", ScenarioDescription description = null)
        {
            if (description == null)
            {
                description = TestDescription;
            }

            const int CertificateCount = 2;
            const int ArmCertificateCount = 1;

            Assert.AreEqual(description.HashType, handle.Scenario.Hash, "HashType is not '{0}'.", description.HashType);
            Assert.AreEqual(description.TimeStamp, handle.TimeStamp, "TimeStamp is not '{0}'.", description.TimeStamp);
            Assert.AreEqual(description.EkuType, handle.Scenario.EkuType, "EkuType is not '{0}'.", description.EkuType);
            Assert.AreEqual(description.AlgorithmType, handle.Scenario.Algorithm, "Algorithm is not '{0}'.", description.AlgorithmType);

            if (arch.EqualsIgnoreCase("arm"))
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
}
