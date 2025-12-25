// <copyright file="CertInfoTests.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.SignCertInstaller.Tests;

using System;
using System.Collections.Generic;
using ES.Build.Signing.SignCertInstaller.Library.Types;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Newtonsoft.Json;

/// <summary>
/// Test class used to validate CertInfo
/// </summary>
[TestClass]
public sealed class CertInfoTests
{
    /// <summary>
    /// Test used to write and read CertInfo
    /// </summary>
    [TestMethod]
    public void TestCertInfoSerialization()
    {
        // Arrange
        string expectedAlgorithm = "sha256RSA";
        string expectedIssuer = "CN=Microsoft";
        string expectedSerialNumber = "1MBTCMOON";
        string expectedSubject = "CN=Test Subject";
        Dictionary<string, string> expectedTags = new()
        {
            { "Key", "Value" }
        };
        string expectedThumbprint = "425000";
        DateTime expectedUpdatedOn = DateTime.Now;
        DateTime expectedValidFrom = DateTime.Now.AddDays(-1);
        DateTime expectedValidTo = DateTime.Now.AddDays(1);
        Uri expectedVaultUri = new("http://test.vault.uri/");

        using CertData certInfo = new()
        {
            Algorithm = expectedAlgorithm,
            Issuer = expectedIssuer,
            SerialNumber = expectedSerialNumber,
            Subject = expectedSubject,
            Tags = expectedTags,
            Thumbprint = expectedThumbprint,
            UpdatedOn = expectedUpdatedOn,
            ValidFrom = expectedValidFrom,
            ValidTo = expectedValidTo,
            VaultUri = expectedVaultUri
        };

        string filePath = Path.Combine(Path.GetTempPath(), "testCertInfo.json");

        File.WriteAllText(filePath, JsonConvert.SerializeObject(certInfo));
        CertData deserializedCertInfo = JsonConvert.DeserializeObject<CertData>(File.ReadAllText(filePath));

        // Assert
        Assert.AreEqual(expectedAlgorithm, deserializedCertInfo.Algorithm);
        Assert.AreEqual(expectedIssuer, deserializedCertInfo.Issuer);
        Assert.AreEqual(expectedSerialNumber, deserializedCertInfo.SerialNumber);
        Assert.AreEqual(expectedSubject, deserializedCertInfo.Subject);
        foreach (var kvp in expectedTags)
        {
            Assert.IsTrue(deserializedCertInfo.Tags.ContainsKey(kvp.Key), $"Missing key: {kvp.Key}");
            Assert.AreEqual(kvp.Value, deserializedCertInfo.Tags[kvp.Key], $"Value mismatch for key: {kvp.Key}");
        }
        Assert.AreEqual(expectedThumbprint, deserializedCertInfo.Thumbprint);
        Assert.AreEqual(expectedUpdatedOn, deserializedCertInfo.UpdatedOn);
        Assert.AreEqual(expectedValidFrom, deserializedCertInfo.ValidFrom);
        Assert.AreEqual(expectedValidTo, deserializedCertInfo.ValidTo);
        Assert.AreEqual(expectedVaultUri.OriginalString, deserializedCertInfo.VaultUri.OriginalString);

        // Clean up
        File.Delete(filePath);
    }
}