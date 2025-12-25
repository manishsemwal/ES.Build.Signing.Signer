// ----------------------------------------------------------------------------------------
// <copyright file="EkuValueProviderTests.cs" company="Microsoft">
//      Copyright (c) Microsoft. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Internal.Windows.Tools.Signing.Razzle.Tests
{
    using System;
    using Microsoft.Build.Signing;
    using VisualStudio.TestTools.UnitTesting;
    using EkuValueProvider = Microsoft.Build.Signing.Razzle.EkuValueProvider;

    [TestClass]
    [DeploymentItem("TestData\\TestEkuValues.xml")]
    public sealed class EkuValueProviderTests
    {
        private const string TestEkuValues = "TestEkuValues.xml";
        private EkuValueProvider testProvider;

        [TestInitialize]
        public void TestInitialize()
        {
            this.testProvider = new EkuValueProvider(TestEkuValues);
        }

        [TestMethod]
        [ExpectedException(typeof(ArgumentException))]
        public void ConstructorThrowsWhenEkuValuesPathNull()
        {
            this.testProvider = new EkuValueProvider(null);
        }

        [TestMethod]
        public void GetEkuReturnsCorrectly()
        {
            EnhancedKeyUsage expectedEku = new EnhancedKeyUsage("Cs")
            {
                Value = "1.3.6.1.5.5.7.3.3"
            };

            EnhancedKeyUsage actualEku = this.testProvider.GetEku(expectedEku.EKUType);

            Assert.AreEqual(expectedEku.EKUType, actualEku.EKUType, true, "EKU type is not '{0}'.", expectedEku.EKUType);
            Assert.AreEqual(expectedEku.Value, actualEku.Value, true, "EKU value is not '{0}'.", expectedEku.Value);
        }

        [TestMethod]
        [ExpectedException(typeof(ArgumentException))]
        public void GetEkuThrowsWhenTypeNotFound()
        {
            this.testProvider.GetEku("foo");
        }

        [TestMethod]
        public void PopulateEkuValuePopulatesCorrectly()
        {
            const string ExpectedValue = "1.3.6.1.5.5.7.3.3";

            EnhancedKeyUsage eku = new EnhancedKeyUsage("Cs");
            this.testProvider.PopulateEkuValue(eku);

            Assert.AreEqual(ExpectedValue, eku.Value, true, "EKU value is not '{0}'.", ExpectedValue);
        }

        [TestMethod]
        [ExpectedException(typeof(ArgumentNullException))]
        public void PopulateEkuValueThrowsWhenEkuNull()
        {
            this.testProvider.PopulateEkuValue(null);
        }

        [TestMethod]
        [ExpectedException(typeof(ArgumentException))]
        public void PopulateEkuValueThrowsWhenTypeNotFound()
        {
            EnhancedKeyUsage eku = new EnhancedKeyUsage("foo");
            this.testProvider.PopulateEkuValue(eku);
        }
    }
}
