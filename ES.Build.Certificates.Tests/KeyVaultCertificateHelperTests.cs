// <copyright file="KeyVaultCertificateHelperTests.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Certificates.Tests;
using System.Collections.Generic;
using Azure;
using Azure.Security.KeyVault.Certificates;
using Moq;

[TestClass]
public class KeyVaultCertificateHelperTests
{
    private Mock<CertificateClient>? MockCertificateClient;

    // Name of test certificate that actually exists in AKV
    private static readonly string TestCertificateName = "UnitTestCert";
    private static readonly string TestCertificateTagLabel = "TestTagLabel";
    private static readonly string TestCertificateTagValue = "TestTagValue";

    private readonly CertificateProperties TestCertProperties1 = new(TestCertificateName);
    private readonly CertificateProperties TestCertProperties2 = new("AnyFeebleBranchToPutMyWeightUpon");
    private readonly CertificateProperties DisabledTestCertProperties = new("StopMakingThatBigFace");
    private readonly List<CertificateProperties> MockAkvCertProperties = [];

    [TestInitialize]
    public void Initialize()
    {
        // Initialize the CertificateClient and AzureKeyVaultHelper instances
        MockCertificateClient = new Mock<CertificateClient>();

        // Add default tags to the test certificate properties
        TestCertProperties1.Tags.Add(TestCertificateTagLabel, TestCertificateTagValue);
        TestCertProperties2.Tags.Add(TestCertificateTagLabel, TestCertificateTagValue);

        // Enable the test certificate properties
        TestCertProperties1.Enabled = true;
        TestCertProperties2.Enabled = true;

        // Add test certificate properties to the list representing the AKV.
        MockAkvCertProperties.Add(TestCertProperties1);
        MockAkvCertProperties.Add(TestCertProperties2);
    }

    [TestMethod]
    public async Task GetCertificateProperties_ReturnsNonNullProperties()
    {
        // Setup the GetPropertiesOfCertificates method to return a response
        MockCertificateClient
            .Setup(c => c.GetPropertiesOfCertificatesAsync(false, default))
            .Returns(AsyncPageable<CertificateProperties>.FromPages([
                Page<CertificateProperties>.FromValues(
                    MockAkvCertProperties,
                    null,
                    new Mock<Response>().Object)]))
            .Verifiable();

        // Calling GetCertificateProperties() should make a service call the first time it is called.
        var certificateProperties = await KeyVaultCertificateHelper.GetCertificatePropertiesAsync(MockCertificateClient.Object);

        Assert.IsNotNull(certificateProperties);
        Assert.AreEqual(2, certificateProperties.Count);

        MockCertificateClient?.Verify(c => c.GetPropertiesOfCertificatesAsync(false, default), Times.Once);
        MockCertificateClient?.Verify();
    }

    [TestMethod]
    public void MergeTags_AddsTagsToOptions()
    {
        ImportCertificateOptions importOptions = new(TestCertificateName, []);

        // The new tag does not exist, so it should be added without modifying any existing tags
        KVP newTag = new("GoodToSea", "07-07-2016");
        importOptions.Tags.Add(newTag);
        KeyVaultCertificateHelper.MergeTags(TestCertificateName, importOptions.Tags, TestCertProperties1);
        Assert.AreEqual(2, importOptions.Tags.Count);
        Assert.AreEqual(newTag.Value, importOptions.Tags[newTag.Key]);
        Assert.AreEqual(TestCertificateTagValue, importOptions.Tags[TestCertificateTagLabel]);

        // Clear tags for overwrite test.
        importOptions.Tags.Clear();

        // The new tag should overwrite the existing tag from AKV
        KVP existingTagModified = new(TestCertificateTagLabel, "TemporaryLossOfInformation");
        importOptions.Tags.Add(existingTagModified);
        KeyVaultCertificateHelper.MergeTags(TestCertificateName, importOptions.Tags, TestCertProperties1);
        Assert.AreEqual(1, importOptions.Tags.Count);
        Assert.AreEqual(existingTagModified.Value, importOptions.Tags[existingTagModified.Key]);
    }
}
