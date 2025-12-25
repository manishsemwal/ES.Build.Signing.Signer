// <copyright file="DigitalSignatureVerifierTests.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Signer.Tests;

using System.Security.Cryptography.Pkcs;

/// <summary>
/// Tests for DigitalSignatureVerifier.
/// </summary>
[TestClass]
public class DigitalSignatureVerifierTests : TestBase
{
    [TestInitialize]
    public void Initialize()
    {
        base.TestInitialize();
    }

    /// <summary>
    /// Verifies that the ReadScriptSignature method reads a valid signature and correspondingly returns a SignedCms object.
    /// </summary>
    [TestMethod]
    public void ReadValidSignature()
    {
        // Path to the signed script file
        string filePath = Path.Combine($"TestData", "TestScript_Signed.ps1");

        SignedCms signedCms = DigitalSignatureVerifier.ReadScriptSignature(filePath, true);

        Assert.IsNotNull(signedCms, "The signature should be valid.");
    }

    /// <summary>
    /// Verifies that the ReadScriptSignature method throws an exception when an invalid signature is read.
    /// </summary>
    [TestMethod]
    public void ReadInvalidSignature()
    {
        // Path to the unsigned script file
        string filePath = Path.Combine($"TestData", "TestScript.ps1");

        Assert.ThrowsException<SignatureVerificationFailedException>(() => DigitalSignatureVerifier.ReadScriptSignature(filePath, true));
    }

    /// <summary>
    /// Checks if the ExtractAuthenticatedAttributes method reads the decoded signature block i.e. SignedCms object correctly.
    /// </summary>
    [TestMethod]
    public void ReadValidAuthenticatedAttributes()
    {
        string filePath = Path.Combine($"TestData", "TestScript_Signed.ps1");

        SignedCms signedCms = DigitalSignatureVerifier.ReadScriptSignature(filePath, true);
        Dictionary<string, string> attributes = DigitalSignatureVerifier.ExtractAuthenticatedAttributes(signedCms);

        Assert.IsNotNull(attributes);
        Assert.IsTrue(attributes.ContainsKey("1.3.6.1.4.1.311.2.7.1"));
    }

    /// <summary>
    /// Checks if the ExtractAuthenticatedAttributes method throws an exception when the SignedCms object is null.
    /// </summary>
    [TestMethod]
    public void ExtractedAuthenticatedAttributes_ThrowsExceptionOnNull()
    {
        Assert.ThrowsException<ArgumentNullException>(() => DigitalSignatureVerifier.ExtractAuthenticatedAttributes(null));
    }

    /// <summary>
    /// Verifies that the ReadScriptSignature method throws a FileNotFoundException when the file does not exist.
    /// </summary>
    [TestMethod]
    public void ReadScriptSignature_ThrowsFileNotFoundException()
    {
        string scriptFilePath = "path/to/nonexistent/file.ps1";

        Assert.ThrowsException<FileNotFoundException>(() => DigitalSignatureVerifier.ReadScriptSignature(scriptFilePath, true));
    }
}