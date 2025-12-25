// <copyright file="TestCertificateDetailsTests.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Signer.Tests;

[TestClass]
public sealed class TestCertificateDetailsTests : TestBase
{
    [TestMethod]
    public void CorrectValuesReturnedForTestCertificateDetailsHardCodes()
    {
        const string ExpectedProviderName = "Microsoft Enhanced Cryptographic Provider v1.0";
        const int ExpectedProviderType = 1;
        TestCertificateDetails testCertificateDetails = new();

        Assert.AreEqual(ExpectedProviderName, testCertificateDetails.ProviderName, "Provider name is not '{0}'.", ExpectedProviderName);
        Assert.AreEqual(ExpectedProviderType, testCertificateDetails.ProviderType, "Provider type is not '{0}'.", ExpectedProviderType);
    }

    [TestMethod]
    public void EqualsReturnsCorrectly()
    {
        TestCertificateDetails testCertificate1 = new()
        {
            GenerateP7 = true, P7co = "Test"
        };

        TestCertificateDetails testCertificate2 = new()
        {
            GenerateP7 = true, P7co = "test"
        };

        Assert.AreEqual(testCertificate1, testCertificate2, "Equals does not return correctly.");
    }
}