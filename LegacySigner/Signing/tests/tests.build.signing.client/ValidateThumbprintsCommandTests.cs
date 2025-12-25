// ----------------------------------------------------------------------------------------
// <copyright file="ValidateThumbprintsCommandTests.cs" company="Microsoft">
//      Copyright (c) Microsoft. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Internal.Windows.Tools.Signing.Client.Tests
{
    using Autofac;
    using Autofac.Extras.Moq;
    using Moq;
    using Microsoft.Build.Signing;
    using Microsoft.Build.Signing.Client;
    using Microsoft.Build.Signing.Razzle;
    using System;
    using System.IO;
    using System.Collections.Generic;
    using System.Security.Cryptography;
    using System.Security.Cryptography.X509Certificates;
    using VisualStudio.TestTools.UnitTesting;
    using Microsoft.Internal.Windows.Tools.Build.Utilities;

    [TestClass]
    [DeploymentItem("TestData\\builddata\\certificates\\", "TestData\\builddata\\certificates")]
    public sealed class ValidateThumbprintsCommandTests
    {
        private string scenariosFilePath = "%RazzleToolPath%\\builddata\\certificates\\Scenarios.xml";
        private string ekuValueFilePath =  "%RazzleToolPath%\\builddata\\certificates\\EkuValues.xml";
        private string CertificateInfoFolderPath = "%RazzleToolPath%\\builddata\\certificates";

        private string ThumbprintsFolderPath = LongPath.Combine(Path.GetTempPath(), "validatethumbprints");

        private static string DeploymentDirectory { get; set; }

        [ClassInitialize]
        public static void ClassInitialize(TestContext context)
        {
            DeploymentDirectory = context.DeploymentDirectory;
        }

        [TestInitialize]
        public void TestInitialize()
        {
            LongDirectory.CreateDirectory(ThumbprintsFolderPath);
            Environment.SetEnvironmentVariable("RazzleToolPath", LongPath.Combine(DeploymentDirectory, "TestData"));
        }

        [TestCleanup]
        public void TestCleanup()
        {
            LongDirectory.Delete(ThumbprintsFolderPath, true);
            Environment.SetEnvironmentVariable("RazzleToolPath", null);
        }

        private IThumbprintProvider GetThumbprintProviderMock1()
        {
            var mock = AutoMock.GetLoose();

            mock.Mock<IThumbprintProvider>().
                Setup(x => x.GetTestCertThumbprint(It.IsAny<string>(), It.IsAny<ICollection<EnhancedKeyUsage>>(), It.IsAny<bool>())).
                Returns("1234567890");

            return mock.Create<IThumbprintProvider>();
        }

        [TestMethod]
        public void ValidateThumbprintsSuccessTest()
        {
            Environment.SetEnvironmentVariable("RazzleToolPath", LongPath.Combine(DeploymentDirectory, "TestData"));

            ValidateThumbprintsCommand command = new ValidateThumbprintsCommand();
            command.ThumbprintsFolderPath = ThumbprintsFolderPath;

            LongFile.WriteAllText(LongPath.Combine(ThumbprintsFolderPath, "CN=Microsoft Corporation, O=Microsoft Corporation, L=Redmond, S=Washington, C=US_CS.txt"), "1234567890");
            LongFile.WriteAllText(LongPath.Combine(ThumbprintsFolderPath, "CN=Microsoft Corporation, O=Microsoft Corporation, L=Redmond, S=Washington, C=US_Arm.txt"), "1234567890");

            Assert.IsTrue(command.validateThumbprints(
                new ScenarioProvider(scenariosFilePath),
                new CertificateInfoProvider(new EkuValueProvider(ekuValueFilePath), CertificateInfoFolderPath, CertificateInfoFolderPath, CertificateInfoFolderPath),
                GetThumbprintProviderMock1()));
        }

        [TestMethod]
        public void ValidateThumbprintsFailureTest()
        {
            Environment.SetEnvironmentVariable("RazzleToolPath", LongPath.Combine(DeploymentDirectory, "TestData"));

            ValidateThumbprintsCommand command = new ValidateThumbprintsCommand();
            command.ThumbprintsFolderPath = ThumbprintsFolderPath;

            LongFile.WriteAllText(LongPath.Combine(ThumbprintsFolderPath, "CN=Microsoft Corporation, O=Microsoft Corporation, L=Redmond, S=Washington, C=US_CS.txt"), "1234567890");
            LongFile.WriteAllText(LongPath.Combine(ThumbprintsFolderPath, "CN=Microsoft Corporation, O=Microsoft Corporation, L=Redmond, S=Washington, C=US_Arm.txt"), "invalid");

            Assert.IsFalse(command.validateThumbprints(
                new ScenarioProvider(scenariosFilePath),
                new CertificateInfoProvider(new EkuValueProvider(ekuValueFilePath), CertificateInfoFolderPath, CertificateInfoFolderPath, CertificateInfoFolderPath),
                GetThumbprintProviderMock1()));
        }

    }
}
