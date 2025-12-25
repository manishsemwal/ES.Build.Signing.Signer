// <copyright file="CoseSignerBaseTests.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Cose.Tests;

using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using CoseX509;
using ES.Build.Signing.Cose;
using ES.Build.Signing.Cose.Interfaces;

[TestClass]
public abstract class CoseSignerBaseTests
{
    internal static ICoseSigner Instance { get; set; }
    internal static X509Certificate2 TrustRoot { get; set; }
    internal static ConcurrentQueue<string>? LogQueue { get; set; } = null;

    private readonly byte[] Payload = [1, 2, 3, 4];

    [TestMethod]
    public void CoseSignIndirect_WithValidPayload_ShouldReturnSignResult()
    {
        // Act
        SignResult result = Instance.CoseSignIndirect(Payload);

        // Assert
        Assert.IsNotNull(result);
        Assert.IsTrue(result.IsSuccess, result?.Exception?.ToString());
        ValidationResult validateResult = CoseHandler.Validate(result.SignedData.Value.ToArray(), Payload, [TrustRoot]);
        Assert.AreEqual(validateResult.ContentValidationType, ContentValidationType.Indirect);
        Assert.IsTrue(validateResult.Success, validateResult.ToString(true, true));
    }

    [TestMethod]
    public void CoseSignIndirect_WithValidStream_ShouldReturnSignResult()
    {
        // Arrange
        using MemoryStream stream = new(Payload);
        long originalPosition = stream.Position;

        // Act
        var result = Instance.CoseSignIndirect(stream);

        // Assert
        Assert.IsNotNull(result);
        Assert.IsTrue(result.IsSuccess, result?.Exception?.ToString());
        ValidationResult validateResult = CoseHandler.Validate(result.SignedData.Value.ToArray(), Payload, [TrustRoot]);
        Assert.AreEqual(validateResult.ContentValidationType, ContentValidationType.Indirect);
        Assert.IsTrue(validateResult.Success, validateResult.ToString(true, true));
        Assert.AreEqual(originalPosition, stream.Position);
    }

    [TestMethod]
    public void CoseSignIndirect_WithValidFilePath_ShouldReturnSignResult()
    {
        // Arrange
        string filePath = "";
        try
        {
            filePath = Path.GetTempFileName();
            File.WriteAllBytes(filePath, Payload);

            // Act
            SignResult result = Instance.CoseSignIndirect(filePath);

            // Assert
            Assert.IsNotNull(result);
            Assert.IsTrue(result.IsSuccess, result?.Exception?.ToString());
            ValidationResult validateResult = CoseHandler.Validate(result.SignedData.Value.ToArray(), Payload, [TrustRoot]);
            Assert.AreEqual(validateResult.ContentValidationType, ContentValidationType.Indirect);
            Assert.IsTrue(validateResult.Success, validateResult.ToString(true, true));
        }
        finally
        {
            // Cleanup
            File.Delete(filePath);
        }
    }

    [TestMethod]
    public void CoseSignHash_WithValidHash_ShouldReturnSignResult()
    {
        // Arrange
        byte[] hash = SHA256.HashData(Payload);

        // Act
        SignResult result = Instance.CoseSignHash(hash);

        // Assert
        Assert.IsNotNull(result);
        Assert.IsTrue(result.IsSuccess, result?.Exception?.ToString());
        ValidationResult validateResult = CoseHandler.Validate(result.SignedData.Value.ToArray(), Payload, [TrustRoot]);
        Assert.AreEqual(validateResult.ContentValidationType, ContentValidationType.Indirect);
        Assert.IsTrue(validateResult.Success, validateResult.ToString(true, true));
    }

    [TestMethod]
    public void CoseSignHash_WithValidStream_ShouldReturnSignResult()
    {
        // Arrange
        using MemoryStream stream = new(SHA256.HashData(Payload));
        long originalPosition = stream.Position;

        // Act
        SignResult result = Instance.CoseSignHash(stream);

        // Assert
        Assert.IsNotNull(result);
        Assert.IsTrue(result.IsSuccess, result?.Exception?.ToString());
        ValidationResult validateResult = CoseHandler.Validate(result.SignedData.Value.ToArray(), Payload, [TrustRoot]);
        Assert.AreEqual(validateResult.ContentValidationType, ContentValidationType.Indirect);
        Assert.IsTrue(validateResult.Success, validateResult.ToString(true, true));
        Assert.AreEqual(originalPosition, stream.Position);
    }

    [TestMethod]
    public void CoseSignDetached_WithValidPayload_ShouldReturnSignResult()
    {
        // Act
        SignResult result = Instance.CoseSignDetached(Payload);

        // Assert
        Assert.IsNotNull(result);
        Assert.IsTrue(result.IsSuccess, result?.Exception?.ToString());
        ValidationResult validateResult = CoseHandler.Validate(result.SignedData.Value.ToArray(), Payload, [TrustRoot]);
        Assert.AreEqual(validateResult.ContentValidationType, ContentValidationType.Detached);
        Assert.IsTrue(validateResult.Success, validateResult.ToString(true, true));
    }

    [TestMethod]
    public void CoseSignDetached_WithValidStream_ShouldReturnSignResult()
    {
        // Arrange
        using MemoryStream stream = new(Payload);
        long originalPosition = stream.Position;

        // Act
        var result = Instance.CoseSignDetached(stream);

        // Assert
        Assert.IsNotNull(result);
        Assert.IsTrue(result.IsSuccess, result?.Exception?.ToString());
        ValidationResult validateResult = CoseHandler.Validate(result.SignedData.Value.ToArray(), Payload, [TrustRoot]);
        Assert.AreEqual(validateResult.ContentValidationType, ContentValidationType.Detached);
        Assert.IsTrue(validateResult.Success, validateResult.ToString(true, true));
        Assert.AreEqual(originalPosition, stream.Position);
    }

    [TestMethod]
    public void CoseSignDetached_WithValidFilePath_ShouldReturnSignResult()
    {
        // Arrange
        string filePath = "";

        try
        {
            filePath = Path.GetTempFileName();
            File.WriteAllBytes(filePath, Payload);

            // Act
            SignResult result = Instance.CoseSignDetached(filePath);

            // Assert
            Assert.IsNotNull(result);

            string msg = "";

            // Append logs to the error message
            var sb = new StringBuilder(msg);
            foreach (var log in LogQueue?.AsEnumerable() ?? [])
            {
                sb.AppendLine(log);
            }
            Assert.IsTrue(result.IsSuccess, result?.Exception?.ToString() + sb.ToString());
            ValidationResult validateResult = CoseHandler.Validate(result.SignedData.Value.ToArray(), Payload, [TrustRoot]);
            Assert.AreEqual(validateResult.ContentValidationType, ContentValidationType.Detached);
            Assert.IsTrue(validateResult.Success, validateResult.ToString(true, true));
        }
        finally
        {
            // Cleanup
            File.Delete(filePath);
        }
    }
    
    [TestMethod]
    public void CoseSignIndirect_WithNullOrEmptyFilePath_ShouldReturnFailure()
    {
        // Arrange
        string? nullPath = null;
        string emptyPath = string.Empty;

        // Act
        var resultNull = Instance.CoseSignIndirect(nullPath);
        var resultEmpty = Instance.CoseSignIndirect(emptyPath);

        // Assert
        Assert.IsNotNull(resultNull);
        Assert.IsFalse(resultNull.IsSuccess);
        Assert.IsInstanceOfType(resultNull.Exception, typeof(ArgumentNullException));

        Assert.IsNotNull(resultEmpty);
        Assert.IsFalse(resultEmpty.IsSuccess);
        Assert.IsInstanceOfType(resultEmpty.Exception, typeof(ArgumentNullException));
    }
}
