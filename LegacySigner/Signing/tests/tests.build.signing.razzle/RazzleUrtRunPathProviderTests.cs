// ----------------------------------------------------------------------------------------
// <copyright file="RazzleUrtRunPathProviderTests.cs" company="Microsoft">
//      Copyright (c) Microsoft. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Internal.Windows.Tools.Signing.Razzle.Tests
{
    using Autofac.Extras.Moq;
    using Microsoft.Build.Signing.Razzle;
    using VisualStudio.TestTools.UnitTesting;


    [TestClass]
    [DeploymentItem("TestData\\TestVersions.xml")]
    public sealed class RazzleUrtRunPathProviderTests
    {
        [TestMethod]
        public void ReturnsDefaultUrtRunPathWhenToolsJsonNotFound()
        {
            AutoMock mock = AutoMock.GetLoose();
            Assert.AreNotEqual(string.Empty, mock.Create<RazzleUrtRunPathProvider>().UrtRunToolPath());
        }

        [TestMethod]
        public void ReturnsPathFromSettingsWhenToolsJsonNotFound()
        {
            // We can't mock the static ToolLocator, so instead supply real and fake values
            string expected = "My";
            Assert.AreEqual(expected, PathProviderBase.GetCommandForSymbol("Not a defined tool path", "TestCertificatesStoreName"));
        }
    }
}
