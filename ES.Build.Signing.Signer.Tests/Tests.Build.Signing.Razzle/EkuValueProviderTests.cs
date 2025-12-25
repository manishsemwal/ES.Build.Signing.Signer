// <copyright file="EkuValueProviderTests.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Signer.Tests;

using ES.Build.Signing.Data;

[TestClass]
public sealed class EkuValueProviderTests : TestBase
{
    private const string TestEkuValues = "TestData\\TestEkuValues.xml";
    private EkuValueProvider TestProvider;

    [TestInitialize]
    public override void TestInitialize()
    {
        base.TestInitialize();
        TestProvider = new EkuValueProvider(TestEkuValues);
    }

    [TestMethod]
    public void ConstructorUsesDefaultPathForNull()
    {
        EkuValueProvider testProvider = new(null);

        Assert.AreEqual(ResourceConstants.EkuValuesFilePath, testProvider.EkuValuesFilePath);
    }

    [TestMethod]
    public void GetEkuReturnsCorrectly()
    {
        EnhancedKeyUsage expectedEku = new()
        {
            Type = "Cs",
            Value = "1.3.6.1.5.5.7.3.3"
        };

        EnhancedKeyUsage actualEku = TestProvider.GetEku(expectedEku.Type);

        Assert.AreEqual(expectedEku.Type, actualEku.Type, true, "EKU type is not '{0}'.", expectedEku.Type);
        Assert.AreEqual(expectedEku.Value, actualEku.Value, true, "EKU value is not '{0}'.", expectedEku.Value);
    }

    [TestMethod]
    [ExpectedException(typeof(ArgumentException))]
    public void GetEkuThrowsWhenTypeNotFound()
    {
        TestProvider.GetEku("foo");
    }

    [TestMethod]
    public void PopulateEkuValuePopulatesCorrectly()
    {
        const string ExpectedValue = "1.3.6.1.5.5.7.3.3";

        EnhancedKeyUsage eku = new() { Type = "Cs" };
        TestProvider.PopulateEkuValue(eku);

        Assert.AreEqual(ExpectedValue, eku.Value, true, "EKU value is not '{0}'.", ExpectedValue);
    }

    [TestMethod]
    [ExpectedException(typeof(ArgumentNullException))]
    public void PopulateEkuValueThrowsWhenEkuNull()
    {
        TestProvider.PopulateEkuValue(null);
    }

    [TestMethod]
    [ExpectedException(typeof(ArgumentException))]
    public void PopulateEkuValueThrowsWhenTypeNotFound()
    {
        EnhancedKeyUsage eku = new() { Type = "foo" };
        TestProvider.PopulateEkuValue(eku);
    }

    [TestMethod]
    public void GetEkuValuesThrowsOnEmptyXml()
    {
        EkuValueProvider testProvider = new(@"TestData\Empty.xml");
        Assert.ThrowsException<InvalidDataException>(() => testProvider.GetEkuValues());
    }
}