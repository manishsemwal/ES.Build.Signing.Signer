// ----------------------------------------------------------------------------------------
// <copyright file="EnhancedKeyUsageTests.cs" company="Microsoft">
//      Copyright (c) Microsoft. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Internal.Windows.Tools.Signing.Tests
{
    using Microsoft.Build.Signing;
    using VisualStudio.TestTools.UnitTesting;

    [TestClass]
    public sealed class EnhancedKeyUsageTests
    {
        [TestMethod]
        public void ObjectsAreEqualWhenTypesAreEqualButValuesAreDifferent()
        {
            const string EkuType = "Cs";
            EnhancedKeyUsage eku1 = new EnhancedKeyUsage(EkuType)
            {
                Value = "01234"
            };

            EnhancedKeyUsage eku2 = new EnhancedKeyUsage(EkuType)
            {
                Value = "5678"
            };

            Assert.AreEqual(eku1, eku2, "Instances are not equal even when types are both '{0}'.", EkuType);
        }

        [TestMethod]
        public void ObjectsAreNotEqualWhenTypesAreNotEqualButValuesAreEqual()
        {
            const string Value = "12345";
            EnhancedKeyUsage eku1 = new EnhancedKeyUsage("Cs")
            {
                Value = Value
            };

            EnhancedKeyUsage eku2 = new EnhancedKeyUsage("Amppl")
            {
                Value = Value
            };

            Assert.AreNotEqual(eku1, eku2, "Instances are equal as types, even though types are the different.");
        }
    }
}
