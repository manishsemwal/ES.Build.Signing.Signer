// ----------------------------------------------------------------------------------------
// <copyright file="FlightIdMappingProviderTests.cs" company="Microsoft">
//      Copyright (c) Microsoft. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Internal.Windows.Tools.Signing.Razzle.Tests
{
    using System.Linq;
    using Microsoft.Build.Signing;
    using VisualStudio.TestTools.UnitTesting;
    using FlightIDMappingProvider = Microsoft.Build.Signing.Razzle.FlightIDMappingProvider;

    [DeploymentItem(@"TestData\FlightIdMappingEmpty.xml")]
    [TestClass]
    public sealed class FlightIdMappingProviderTests
    {
        private static string TempFolderPath { get; set; }

        [ClassInitialize]
        public static void ClassInitialize(TestContext context)
        {
            TempFolderPath = context.TestRunDirectory;
        }

        [ClassCleanup]
        public static void ClassCleanup()
        {
        }

        [TestMethod]
        [DeploymentItem(@"TestData\FlightIdMappingEmpty.xml")]
        public void FlightIdMappingLoadEmptyMap()
        {
            var testMapping = new FlightIDMappingProvider(TestConstants.FlightIdMappingEmptyFileName, TempFolderPath);
            Assert.IsTrue(0 == testMapping.FlightIds.ToList().Count);
        }

        [TestMethod]
        [DeploymentItem(@"TestData\FlightIdMappingOne.xml")]
        public void FlightIdMappingLoadOneEntryMap()
        {
            var testMapping = new FlightIDMappingProvider(TestConstants.FlightIdMappingOneFileName, TempFolderPath);
            Assert.IsTrue(1 == testMapping.FlightIds.ToList().Count);
        }

        [TestMethod]
        [DeploymentItem(@"TestData\FlightIdMappingOne.xml")]
        public void FlightIdMappingGetFileName()
        {
            var testMapping = new FlightIDMappingProvider(TestConstants.FlightIdMappingOneFileName, TempFolderPath);
            var flightIds = testMapping.FlightIds.ToList();
            Assert.IsTrue(1 == flightIds.Count);
            var filePath = testMapping.GetFile(flightIds[0]);
            Assert.IsTrue(filePath.StartsWith(TempFolderPath));
        }
    }
}