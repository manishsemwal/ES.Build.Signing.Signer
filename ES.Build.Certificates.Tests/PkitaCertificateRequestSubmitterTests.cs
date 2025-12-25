// <copyright file="PkitaCertificateRequestSubmitterTests.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

// Ignore Spelling: Pkita

namespace ES.Build.Certificates.Tests;

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using ES.Build.Certificates.Enums;
using ES.Build.Certificates.Interfaces;
using ES.Build.Signing.Data;
using ES.Build.Signing.Data.Enums;
using Moq;
using Pkita.Gateway.Client;
using Pkita.Gateway.Client.Model;
using Pkita.Gateway.Client.Model.Certificate;

using CertificateInfo = ES.Build.Signing.Data.DataModels.CertificateInfo;

[TestClass]
public class PkitaCertificateRequestSubmitterTests
{
    private const string TestIssuer = "Microsoft Testing PCA 2010";
    private const string TestBatchId = "test-batch-123";

    /// <summary>
    /// Creates test certificate info with the specified parameters.
    /// </summary>
    private static CertificateInfo CreateTestCertInfo(
        string name,
        AlgorithmType algorithmType = AlgorithmType.RSA,
        HashAlgorithm hashAlgorithm = HashAlgorithm.Sha256,
        string issuer = TestIssuer)
    {
        return new CertificateInfo
        {
            FilePath = $"{name}.xml",
            AlgorithmType = algorithmType,
            HashAlgorithm = hashAlgorithm,
            IssuerSubjectName = issuer
        };
    }

    /// <summary>
    /// Creates a mock PkitaGatewayClient with configurable response.
    /// </summary>
    private static Mock<PkitaGatewayClient> CreateMockPkitaClient(
        bool successResponse = true,
        Guid? operationId = null)
    {
        Mock<PkitaGatewayClient> mockClient = new();

        OperationResponse response = successResponse
            ? new OperationResponse
            {
                OperationId = operationId ?? Guid.NewGuid(),
                StatusLocation = new Uri("https://pkita.test/status/123")
            }
            : new OperationResponse
            {
                OperationId = Guid.Empty,
                StatusLocation = null
            };

        mockClient
            .Setup(c => c.PostRequestAsync(
                It.IsAny<string>(),
                It.IsAny<PkitaCertificateRequestMessage>(),
                default))
            .ReturnsAsync(response);

        return mockClient;
    }

    [TestMethod]
    public async Task SubmitCertificateRequestsAsync_WithValidRequests_ReturnsSuccessfulResults()
    {
        // Arrange
        Mock<PkitaGatewayClient> mockClient = CreateMockPkitaClient(successResponse: true);
        PkitaCertificateRequestSubmitter submitter = new(mockClient.Object);

        Dictionary<string, CertificateInfo> requests = new()
        {
            { "-----BEGIN CERTIFICATE REQUEST-----\nCSR1\n-----END CERTIFICATE REQUEST-----", CreateTestCertInfo("TestCert1") },
            { "-----BEGIN CERTIFICATE REQUEST-----\nCSR2\n-----END CERTIFICATE REQUEST-----", CreateTestCertInfo("TestCert2") }
        };

        // Act
        List<ICertificateOperationResult> results = await submitter.SubmitCertificateRequestsAsync(requests, TestBatchId).ConfigureAwait(false);

        // Assert
        Assert.AreEqual(1, results.Count, "Should create one result for grouped certificates");

        ICertificateOperationResult result = results[0];
        Assert.IsTrue(result.Success, "Operation should succeed");
        Assert.AreEqual(CertificateOperationType.PkitaSubmit, result.OperationName);
        Assert.IsNull(result.Exception);

        mockClient.Verify(
            c => c.PostRequestAsync(
                "certificate",
                It.Is<PkitaCertificateRequestMessage>(m => m.CsrFiles.Count == 2),
                default),
            Times.Once);
    }

    [TestMethod]
    public async Task SubmitCertificateRequestsAsync_WithMultipleGroups_ReturnsResultPerGroup()
    {
        // Arrange
        Mock<PkitaGatewayClient> mockClient = CreateMockPkitaClient(successResponse: true);
        PkitaCertificateRequestSubmitter submitter = new(mockClient.Object);

        // Add a second issuer to the submitter's certificate authorities
        submitter.CertificateAuthorities.Add(new PkitaCertificateAuthority
        {
            CertificateAuthorityName = "Microsoft Testing PCA 2024",
            CertificateAuthorityGroupId = "test-group-2024"
        });

        Dictionary<string, CertificateInfo> requests = new()
        {
            { "CSR1", CreateTestCertInfo("Cert1", issuer: TestIssuer) },
            { "CSR2", CreateTestCertInfo("Cert2", issuer: "Microsoft Testing PCA 2024") }
        };

        // Act
        List<ICertificateOperationResult> results = await submitter.SubmitCertificateRequestsAsync(requests, TestBatchId).ConfigureAwait(false);

        // Assert
        Assert.AreEqual(2, results.Count, "Should create separate results for different issuers");

        foreach (ICertificateOperationResult result in results)
        {
            Assert.IsTrue(result.Success);
        }

        mockClient.Verify(
            c => c.PostRequestAsync(
                "certificate",
                It.IsAny<PkitaCertificateRequestMessage>(),
                default),
            Times.Exactly(2));
    }

    [TestMethod]
    public async Task SubmitCertificateRequestsAsync_WithFailedResponse_ReturnsFailedResult()
    {
        // Arrange
        Mock<PkitaGatewayClient> mockClient = CreateMockPkitaClient(successResponse: false);
        PkitaCertificateRequestSubmitter submitter = new(mockClient.Object);

        Dictionary<string, CertificateInfo> requests = new()
        {
            { "CSR1", CreateTestCertInfo("TestCert") }
        };

        // Act
        List<ICertificateOperationResult> results = await submitter.SubmitCertificateRequestsAsync(requests, TestBatchId).ConfigureAwait(false);

        // Assert
        ICertificateOperationResult result = results[0];
        Assert.IsFalse(result.Success, "Operation should fail when response is invalid");
        Assert.IsNotNull(result.Exception);
        Assert.AreEqual(CertificateOperationType.PkitaSubmit, result.OperationName);
    }

    [TestMethod]
    public async Task SubmitCertificateRequestsAsync_WithNullRequests_ReturnsFailedResult()
    {
        // Arrange
        Mock<PkitaGatewayClient> mockClient = CreateMockPkitaClient();
        PkitaCertificateRequestSubmitter submitter = new(mockClient.Object);

        // Act
        List<ICertificateOperationResult> results = await submitter.SubmitCertificateRequestsAsync(null!, TestBatchId).ConfigureAwait(false);

        // Assert
        Assert.AreEqual(1, results.Count, "Should return one failed result");

        ICertificateOperationResult result = results[0];
        Assert.IsFalse(result.Success);
        Assert.IsInstanceOfType(result.Exception, typeof(ArgumentException));
        Assert.AreEqual("PKITA-Initialization", result.CertificateName);
    }

    [TestMethod]
    public async Task SubmitCertificateRequestsAsync_WithEmptyRequests_ReturnsFailedResult()
    {
        // Arrange
        Mock<PkitaGatewayClient> mockClient = CreateMockPkitaClient();
        PkitaCertificateRequestSubmitter submitter = new(mockClient.Object);

        // Act
        List<ICertificateOperationResult> results = await submitter.SubmitCertificateRequestsAsync(
            new Dictionary<string, CertificateInfo>(),
            TestBatchId).ConfigureAwait(false);

        // Assert
        Assert.AreEqual(1, results.Count);

        ICertificateOperationResult result = results[0];
        Assert.IsFalse(result.Success);
        Assert.IsInstanceOfType(result.Exception, typeof(ArgumentException));
    }

    [TestMethod]
    public async Task SubmitCertificateRequestsAsync_WithUnknownIssuer_ReturnsFailedResult()
    {
        // Arrange
        Mock<PkitaGatewayClient> mockClient = CreateMockPkitaClient();
        PkitaCertificateRequestSubmitter submitter = new(mockClient.Object);

        Dictionary<string, CertificateInfo> requests = new()
        {
            { "CSR1", CreateTestCertInfo("TestCert", issuer: "Unknown CA") }
        };

        // Act
        List<ICertificateOperationResult> results = await submitter.SubmitCertificateRequestsAsync(requests, TestBatchId).ConfigureAwait(false);

        // Assert
        ICertificateOperationResult result = results[0];
        Assert.IsFalse(result.Success);
        Assert.IsInstanceOfType(result.Exception, typeof(ArgumentException));
        Assert.IsTrue(result.Exception!.Message.Contains("Unknown CA"));
    }

    [TestMethod]
    public async Task SubmitCertificateRequestsAsync_WithClientException_ReturnsFailedResult()
    {
        // Arrange
        Mock<PkitaGatewayClient> mockClient = new();
        mockClient
            .Setup(c => c.PostRequestAsync(
                It.IsAny<string>(),
                It.IsAny<PkitaCertificateRequestMessage>(),
                default))
            .ThrowsAsync(new InvalidOperationException("Network error"));

        PkitaCertificateRequestSubmitter submitter = new(mockClient.Object);

        Dictionary<string, CertificateInfo> requests = new()
        {
            { "CSR1", CreateTestCertInfo("TestCert") }
        };

        // Act
        List<ICertificateOperationResult> results = await submitter.SubmitCertificateRequestsAsync(requests, TestBatchId).ConfigureAwait(false);

        // Assert
        ICertificateOperationResult result = results[0];
        Assert.IsFalse(result.Success);
        Assert.IsInstanceOfType(result.Exception, typeof(InvalidOperationException));
    }

    [TestMethod]
    public async Task SubmitCertificateRequestsAsync_SetsCorrectRequestProperties()
    {
        // Arrange
        Mock<PkitaGatewayClient> mockClient = CreateMockPkitaClient();
        PkitaCertificateRequestSubmitter submitter = new(mockClient.Object);

        string csrContent = "-----BEGIN CERTIFICATE REQUEST-----\nTEST\n-----END CERTIFICATE REQUEST-----";
        CertificateInfo certInfo = CreateTestCertInfo("TestCert");

        Dictionary<string, CertificateInfo> requests = new()
        {
            { csrContent, certInfo }
        };

        PkitaCertificateRequestMessage? capturedRequest = null;
        mockClient
            .Setup(c => c.PostRequestAsync(
                It.IsAny<string>(),
                It.IsAny<PkitaCertificateRequestMessage>(),
                default))
            .Callback<string, PkitaCertificateRequestMessage, CancellationToken>((_, req, _) => capturedRequest = req)
            .ReturnsAsync(new OperationResponse
            {
                OperationId = Guid.NewGuid(),
                StatusLocation = new Uri("https://pkita.test/status")
            });

        // Act
        await submitter.SubmitCertificateRequestsAsync(requests, TestBatchId).ConfigureAwait(false);

        // Assert
        Assert.IsNotNull(capturedRequest);
        Assert.AreEqual("Custom", capturedRequest.CertificateTemplateId);
        Assert.AreEqual(".cer", capturedRequest.CertificateFileType);
        Assert.AreEqual("523", capturedRequest.CertificateAuthorityGroupId);
        Assert.AreEqual(1, capturedRequest.CsrFiles.Count);
        Assert.AreEqual("TestCert", capturedRequest.CsrFiles[0].CsrId);
        Assert.AreEqual(csrContent, capturedRequest.CsrFiles[0].Content);
        Assert.IsTrue(capturedRequest.Description!.Contains(TestBatchId));
    }

    [TestMethod]
    public void CertificateAuthorities_ContainsExpectedDefaults()
    {
        // Arrange
        Mock<PkitaGatewayClient> mockClient = CreateMockPkitaClient();
        PkitaCertificateRequestSubmitter submitter = new(mockClient.Object);

        // Assert
        Assert.AreEqual(2, submitter.CertificateAuthorities.Count);
        Assert.IsTrue(submitter.CertificateAuthorities.Any(ca => ca.CertificateAuthorityName == "Microsoft Testing PCA 2010"));
        Assert.IsTrue(submitter.CertificateAuthorities.Any(ca => ca.CertificateAuthorityName == "Microsoft Testing PCA 2024"));
    }

    [TestMethod]
    public async Task SubmitCertificateRequestsAsync_GroupsByAlgorithmAndHashAndIssuer()
    {
        // Arrange
        Mock<PkitaGatewayClient> mockClient = CreateMockPkitaClient();
        PkitaCertificateRequestSubmitter submitter = new(mockClient.Object);

        Dictionary<string, CertificateInfo> requests = new()
        {
            // Group 1: RSA, Sha256, TestIssuer
            { "CSR1", CreateTestCertInfo("Cert1", AlgorithmType.RSA, HashAlgorithm.Sha256) },
            { "CSR2", CreateTestCertInfo("Cert2", AlgorithmType.RSA, HashAlgorithm.Sha256) },
            // Group 2: RSA, Sha384, TestIssuer
            { "CSR3", CreateTestCertInfo("Cert3", AlgorithmType.RSA, HashAlgorithm.Sha384) }
        };

        // Act
        List<ICertificateOperationResult> results = await submitter.SubmitCertificateRequestsAsync(requests, TestBatchId).ConfigureAwait(false);

        // Assert - should create 2 groups
        Assert.AreEqual(2, results.Count);

        mockClient.Verify(
            c => c.PostRequestAsync(
                "certificate",
                It.IsAny<PkitaCertificateRequestMessage>(),
                default),
            Times.Exactly(2));
    }

    [TestMethod]
    public async Task SubmitCertificateRequestsAsync_ReturnsCorrectPkitaOperationResultType()
    {
        // Arrange
        Guid expectedOperationId = Guid.NewGuid();
        Mock<PkitaGatewayClient> mockClient = CreateMockPkitaClient(successResponse: true, operationId: expectedOperationId);
        PkitaCertificateRequestSubmitter submitter = new(mockClient.Object);

        Dictionary<string, CertificateInfo> requests = new()
        {
            { "CSR1", CreateTestCertInfo("TestCert") }
        };

        // Act
        List<ICertificateOperationResult> results = await submitter.SubmitCertificateRequestsAsync(requests, TestBatchId).ConfigureAwait(false);

        // Assert
        ICertificateOperationResult result = results[0];
        Assert.IsInstanceOfType(result, typeof(PkitaCertificateOperationResult));

        PkitaCertificateOperationResult pkitaResult = (PkitaCertificateOperationResult)result;
        Assert.IsNotNull(pkitaResult.PkitaOperationResponse);
        Assert.AreEqual(expectedOperationId, pkitaResult.PkitaOperationResponse.OperationId);
        Assert.AreEqual(TestIssuer, pkitaResult.CertificateAuthorityName);
        Assert.AreEqual(AlgorithmType.RSA, pkitaResult.CertificateAlgorithm);
        Assert.AreEqual(HashAlgorithm.Sha256, pkitaResult.HashAlgorithm);
    }

    /// <summary>
    /// Tests that the submitter creates the correct number of request batches based on certificate info groupings.
    /// Excludes MLDsa certificate info paths as they are not supported for PKITA submission.
    /// </summary>
    [TestMethod]
    [DataRow(ResourceConstants.CertificateInfoFolderPath, 4)]
    [DataRow(ResourceConstants.Sha384CertificateInfoFolderPath, 5)]
    public async Task SubmitCertificateRequestsAsync_WithCertificateInfos_CreatesExpectedBatchCount(
        string certInfoPath,
        int expectedResponseCount)
    {
        // Arrange
        Mock<PkitaGatewayClient> mockClient = CreateMockPkitaClient(successResponse: true);
        PkitaCertificateRequestSubmitter submitter = new(mockClient.Object);

        // Load certificate infos from the specified path
        EkuValueProvider ekuProvider = new(ResourceConstants.EkuValuesFilePath);
        CertificateInfoProvider certInfoProvider = new(ekuProvider, certInfoPath);
        List<CertificateInfo> certInfos = certInfoProvider.GetAllCertificateInfos();

        // Build mock CSR requests - use unique GUIDs as CSR content for each certificate
        Dictionary<string, CertificateInfo> requests = [];
        foreach (CertificateInfo certInfo in certInfos)
        {
            string csrContent = $"-----BEGIN CERTIFICATE REQUEST-----\n{Guid.NewGuid()}\n-----END CERTIFICATE REQUEST-----";
            requests[csrContent] = certInfo;
        }

        // Act
        List<ICertificateOperationResult> results = await submitter.SubmitCertificateRequestsAsync(requests, TestBatchId).ConfigureAwait(false);

        // Assert
        Assert.AreEqual(expectedResponseCount, results.Count,
            $"Expected {expectedResponseCount} responses for {certInfoPath}, but got {results.Count}:{Environment.NewLine}" +
            string.Join(Environment.NewLine, results.Select(r => r.ToString(true))));

        // Verify the mock was called the expected number of times
        mockClient.Verify(
            c => c.PostRequestAsync(
                "certificate",
                It.IsAny<PkitaCertificateRequestMessage>(),
                default),
            Times.Exactly(3));
    }
}
