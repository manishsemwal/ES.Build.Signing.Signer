// <copyright file="EnhancedKeyUsageTests.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Signer.Tests;

[TestClass]
public sealed class EnhancedKeyUsageTests : TestBase
{
    [TestMethod]
    public void ObjectsAreEqualWhenTypesAreEqualButValuesAreDifferent()
    {
        const string EkuType = "Cs";
        EnhancedKeyUsage eku1 = new()
        {
            Type = EkuType,
            Value = "01234"
        };

        EnhancedKeyUsage eku2 = new()
        {
            Type = EkuType,
            Value = "5678"
        };

        Assert.AreEqual(eku1.Type, eku2.Type, $"Types are not equal even when types are both '{EkuType}'");
    }

    [TestMethod]
    public void ObjectsAreNotEqualWhenTypesAreNotEqualButValuesAreEqual()
    {
        const string Value = "12345";
        EnhancedKeyUsage eku1 = new()
        {
            Type = "Cs",
            Value = Value
        };

        EnhancedKeyUsage eku2 = new()
        {
            Type = "Amppl",
            Value = Value
        };

        Assert.AreNotEqual(eku1, eku2, "Instances are equal as types, even though types are the different.");
    }
}