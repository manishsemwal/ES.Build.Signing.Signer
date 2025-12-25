// <copyright file="GenerateCertRequestsCommandTests.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

// Ignore Spelling: Req Eku Pkita

namespace ES.Build.Certificates.Requester.Tests;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using Azure;
using Azure.Security.KeyVault.Certificates;
using ES.Build.Certificates.Interfaces;
using ES.Build.Certificates.Requester;
using ES.Build.Certificates.Tests;
using ES.Build.Signing.Data;
using ES.Build.Signing.Library;
using Microsoft.Extensions.Logging;
using Moq;
using CertificateInfo = ES.Build.Signing.Data.DataModels.CertificateInfo;
using CertificateOperationType = ES.Build.Certificates.Enums.CertificateOperationType;
using CommandLine = CommandLine;

[TestClass]
public class GenerateCertRequestsCommandTests : CertificateRequestTestBase
{
    internal override int RequestableCertificatesCount { get; } = 66;

    /// <summary>
    /// Gets or sets the test command line args
    /// </summary>
    public Dictionary<string, string> CommandLineArgs { get; set; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        { "FriendlyNameSuffix", TestFriendlySuffix },
        { "CertificateNameFilter", ".*" }
    };

    // A vault specifically set aside for integration testing. Should only be used for local tests sparingly.
    private static readonly Uri TestVault = new("https://certprovidertestvault.vault.azure.net/");

    /// <summary>
    /// Test successful end-to-end execution of the 'GenerateCertRequests' and 'MergeCertificates' commands
    /// with azure key storage. For one-off validation only to avoid multi-writes into our test vault.
    /// FOR ONE-OFF TESTING PURPOSES ONLY.
    /// </summary>
    //[TestMethod]
    public void CertRequestWithAzureStorageEndToEnd_Test()
    {
        string verbose = "true";
        string reqDirPath = Path.Combine(TestContext!.TestRunDirectory, Path.GetRandomFileName());
        DirectoriesToDelete.Add(reqDirPath);

        CommandLineArgs["RequestFolder"] = reqDirPath;
        CommandLineArgs["AzureKeyVault"] = TestVault.ToString();
        CommandLineArgs["CertificateInfoFolderPath"] = "Scenarios.CertificateInfoSha384";
        CommandLineArgs["FriendlyNameSuffix"] = "-UnitTest";
        CommandLineArgs["EmbeddedComments"] = "Arbitrary data protected by certificate signature. This will be viewable from the certificate chain embedded in each signature.";
        CommandLineArgs["ClobberExistingOperation"] = "true";
        CommandLineArgs["Verbose"] = verbose;

        string responseFilePath = WriteCommandLineArgsToVarsFile();

        int result;

        result = CommandLine.Execute(
        [
            "generate",
            $"@{responseFilePath}"
        ]);

        DirectoryInfo reqDirInfo = new(reqDirPath);
        Assert.AreEqual((int)ErrorCodes.None, result);
        Assert.IsTrue(reqDirInfo.Exists);
        Assert.AreEqual(RequestableCertificatesCount, reqDirInfo.GetFiles().Length);

        // Test Merging them after signing public key with a Test CA
        using X509Certificate2? root = CertificateRequestHelper.CreateRsaTestCertificate(UnitTestRootName + "EndToEndTest");

        string pubKeyDirPath = Path.Combine(TestContext!.TestRunDirectory, Path.GetRandomFileName());
        DirectoriesToDelete.Add(pubKeyDirPath);
        Directory.CreateDirectory(pubKeyDirPath);

        foreach (FileInfo reqFile in reqDirInfo.GetFiles())
        {
            // Fulfill CA Request (sign public key and create certificate)
            string req = File.ReadAllText(reqFile.FullName);
            CertificateRequest request = CertificateRequest.LoadSigningRequestPem(
                req,
                HashAlgorithmName.SHA384,
                CertificateRequestLoadOptions.UnsafeLoadCertificateExtensions,
                RSASignaturePadding.Pkcs1);
            using X509Certificate2 newPublicTestCert = request.Create(root, root.NotBefore, root.NotAfter, new byte[] { 1, 2, 3, 4 });
            string cerFile = Path.Combine(pubKeyDirPath, $"{reqFile.Name.Replace(".req", ".cer")}");
            File.WriteAllBytes(cerFile, newPublicTestCert.Export(X509ContentType.Cert));
        }

        CommandLineArgs.Clear();
        CommandLineArgs["PublicKeys"] = pubKeyDirPath;
        CommandLineArgs["AzureKeyVault"] = TestVault.ToString();
        CommandLineArgs["Verbose"] = verbose;

        responseFilePath = WriteCommandLineArgsToVarsFile();

        result = CommandLine.Execute(
        [
            "merge",
            $"@{responseFilePath}"
        ]);

        Assert.AreEqual((int)ErrorCodes.None, result);
    }

    [TestMethod]
    public async Task CertRequestsWithMockAzureStorage_Test()
    {
        // Initialize the CertificateClient instance
        Mock<CertificateClient> mockCertificateClient = new();
        Mock<Response<KeyVaultCertificateWithPolicy>> mockCertificateResponse = new();
        Mock<Response> mockResponse = new();
        Mock<CertificateOperation> mockOperation = new();
        List<Mock> mocks = [mockCertificateClient, mockCertificateResponse, mockResponse, mockOperation];
        mockResponse.Setup(r => r.IsError).Returns(false).Verifiable();
        mockResponse.Setup(r => r.ToString()).Returns("200 OK").Verifiable();
        mockOperation.Setup(o => o.UpdateStatusAsync(default)).Verifiable();
        mockOperation.Setup(o => o.GetRawResponse()).Returns(mockResponse.Object).Verifiable();
        mockCertificateResponse.Setup(r => r.GetRawResponse()).Returns(mockResponse.Object).Verifiable();

        // Setup needed methods to return a response
        mockCertificateClient?
            .Setup(c => c.GetPropertiesOfCertificatesAsync(false, default))
            .Returns(AsyncPageable<CertificateProperties>.FromPages([
                Page<CertificateProperties>.FromValues(
                    [],
                    null,
                    mockResponse.Object)]))
            .Verifiable();
        mockCertificateClient?
            .Setup(c => c.ImportCertificateAsync(It.IsAny<ImportCertificateOptions>(), default))
            .ReturnsAsync(mockCertificateResponse.Object).Verifiable();
        mockCertificateClient?
            .Setup(c => c.StartCreateCertificateAsync(
                It.IsAny<string>(),
                It.IsAny<CertificatePolicy>(),
                true,
                It.IsAny<Dictionary<string, string>>(),
                null,
                default))
            .ReturnsAsync(mockOperation.Object);
        mockCertificateClient?
            .Setup(c => c.VaultUri)
            .Returns(TestVault);

        string reqDirPath = Path.Combine(TestContext!.TestRunDirectory, Path.GetRandomFileName());
        DirectoriesToDelete.Add(reqDirPath);

        GenerateCertRequestsCommand cmd = new(mockCertificateClient.Object)
        {
            AzureKeyVault = TestVault,
            RequestFolder = reqDirPath,
            EkuValuesFilePath = ResourceConstants.EkuValuesFilePath,
            CertificateInfoFolderPath = ResourceConstants.CertificateInfoFolderPath,
            ClobberExistingOperation = true,
            CertificateNameFilter = ".*",
            Verbose = true
        };

        int result = await cmd.RunAsync().ConfigureAwait(false);

        DirectoryInfo reqDirInfo = new(reqDirPath);
        Assert.AreEqual((int)ErrorCodes.None, result);
        Assert.IsTrue(reqDirInfo.Exists);
        Assert.AreEqual(RequestableCertificatesCount, reqDirInfo.GetFiles("*", SearchOption.AllDirectories).Length);

        mockCertificateClient.Verify(c => c.GetPropertiesOfCertificatesAsync(false, default), Times.Once);
        mockCertificateClient.Verify(c => c.ImportCertificateAsync(It.IsAny<ImportCertificateOptions>(), default), Times.Exactly(RequestableCertificatesCount));
        mockCertificateClient.Verify(c => c.StartCreateCertificateAsync(
            It.IsAny<string>(),
            It.IsAny<CertificatePolicy>(),
            true,
            It.IsAny<Dictionary<string, string>>(),
            null,
            default), Times.Exactly(RequestableCertificatesCount));

        mockCertificateResponse.Verify(r => r.GetRawResponse(), Times.Exactly(RequestableCertificatesCount));
        mockOperation.Verify(o => o.UpdateStatusAsync(default), Times.Exactly(RequestableCertificatesCount));
        mockOperation.Verify(o => o.GetRawResponse(), Times.Exactly(RequestableCertificatesCount));
        mocks.ForEach(m => m.Verify());
    }

    [TestMethod]
    public async Task FilteredCertRequestsWithMockAzureStorage_Test()
    {
        // Initialize the CertificateClient instance
        Mock<CertificateClient> mockCertificateClient = new();
        Mock<Response<KeyVaultCertificateWithPolicy>> mockCertificateResponse = new();
        Mock<Response> mockResponse = new();
        Mock<CertificateOperation> mockOperation = new();
        List<Mock> mocks = [mockCertificateClient, mockCertificateResponse, mockResponse, mockOperation];
        mockResponse.Setup(r => r.IsError).Returns(false).Verifiable();
        mockResponse.Setup(r => r.ToString()).Returns("200 OK").Verifiable();
        mockOperation.Setup(o => o.UpdateStatusAsync(default)).Verifiable();
        mockOperation.Setup(o => o.GetRawResponse()).Returns(mockResponse.Object).Verifiable();
        mockCertificateResponse.Setup(r => r.GetRawResponse()).Returns(mockResponse.Object).Verifiable();

        // Setup needed methods to return a response
        mockCertificateClient?
            .Setup(c => c.GetPropertiesOfCertificatesAsync(false, default))
            .Returns(AsyncPageable<CertificateProperties>.FromPages([
                Page<CertificateProperties>.FromValues(
                    [],
                    null,
                    mockResponse.Object)]))
            .Verifiable();
        mockCertificateClient?
            .Setup(c => c.ImportCertificateAsync(It.IsAny<ImportCertificateOptions>(), default))
            .ReturnsAsync(mockCertificateResponse.Object).Verifiable();
        mockCertificateClient?
            .Setup(c => c.StartCreateCertificateAsync(
                It.IsAny<string>(),
                It.IsAny<CertificatePolicy>(),
                true,
                It.IsAny<Dictionary<string, string>>(),
                null,
                default))
            .ReturnsAsync(mockOperation.Object);
        mockCertificateClient?
            .Setup(c => c.VaultUri)
            .Returns(TestVault);

        string reqDirPath = Path.Combine(TestContext!.TestRunDirectory, Path.GetRandomFileName());
        DirectoriesToDelete.Add(reqDirPath);

        GenerateCertRequestsCommand cmd = new(mockCertificateClient.Object)
        {
            AzureKeyVault = TestVault,
            RequestFolder = reqDirPath,
            EkuValuesFilePath = ResourceConstants.EkuValuesFilePath,
            CertificateInfoFolderPath = ResourceConstants.CertificateInfoFolderPath,
            ClobberExistingOperation = true,
            Verbose = true,
            CertificateNameFilter = "SBOMSha2|TcbppSha2" // should match SBOMSha2, TcbppSha2, and IumTcbppSha2
        };

        int result = await cmd.RunAsync().ConfigureAwait(false);

        int expectedReqCount = 3;
        DirectoryInfo reqDirInfo = new(reqDirPath);
        Assert.AreEqual((int)ErrorCodes.None, result);
        Assert.IsTrue(reqDirInfo.Exists);
        Assert.AreEqual(expectedReqCount, reqDirInfo.GetFiles("*", SearchOption.AllDirectories).Length);

        mockCertificateClient.Verify(c => c.GetPropertiesOfCertificatesAsync(false, default), Times.Once);
        mockCertificateClient.Verify(c => c.ImportCertificateAsync(It.IsAny<ImportCertificateOptions>(), default), Times.Exactly(expectedReqCount));
        mockCertificateClient.Verify(c => c.StartCreateCertificateAsync(
            It.IsAny<string>(),
            It.IsAny<CertificatePolicy>(),
            true,
            It.IsAny<Dictionary<string, string>>(),
            null,
            default), Times.Exactly(expectedReqCount));

        mockCertificateResponse.Verify(r => r.GetRawResponse(), Times.Exactly(expectedReqCount));
        mockOperation.Verify(o => o.UpdateStatusAsync(default), Times.Exactly(expectedReqCount));
        mockOperation.Verify(o => o.GetRawResponse(), Times.Exactly(expectedReqCount));
        mocks.ForEach(m => m.Verify());
    }

    /// <summary>
    /// Test successful execution of the CertificateRequest command with local key storage.
    /// </summary>
    [TestMethod]
    public void CertRequestWithLocalKeyStorage_Test()
    {
        string certName = "SBOMSha2";
        string certInfoFile = "SBOMSha2" + CertInfoExtension;
        string reqDirPath = Path.Combine(TestContext!.TestRunDirectory, Path.GetRandomFileName());
        DirectoriesToDelete.Add(reqDirPath);
        DirectoryInfo testCertInfoDir = new(Path.Combine(TestContext!.TestRunDirectory, Path.GetRandomFileName()));
        DirectoriesToDelete.Add(testCertInfoDir.FullName);
        testCertInfoDir.Create();

        CommandLineArgs["RequestFolder"] = reqDirPath;
        CommandLineArgs["InstallToRequestStore"] = "true";
        CommandLineArgs["CertificateInfoFolderPath"] = testCertInfoDir.FullName;

        string responseFilePath = WriteCommandLineArgsToVarsFile();

        string resourceCertInfoContents = ResourceHelper.ReadAllText(ResourceConstants.CertificateInfoFolderPath + "." + certInfoFile);
        File.WriteAllText(Path.Combine(testCertInfoDir.FullName, certInfoFile), resourceCertInfoContents);

        RemoveTestCertificates([CertEnrollReqStore]);

        // List for requested certs
        X509Certificate2Collection certs;
        int result = 1;
        try
        {
            result = CommandLine.Execute(
            [
                "generate",
                $"@{responseFilePath}"
            ]);

            CertificateFileAndStoreWrapper storeWrapper = new();
            certs = storeWrapper.GetCertificateCollectionFromStore(CertEnrollReqStore, StoreLocation.CurrentUser);
            certs = new(certs.Where(cert =>
            {
                return cert.FriendlyName == certName + "-" + TestFriendlySuffix;
            }).ToArray());
        }
        catch { throw; }
        finally
        {
            // Ensure we don't leave any test certs behind
            RemoveTestCertificates([CertEnrollReqStore]);
        }

        DirectoryInfo reqDirInfo = new(reqDirPath);
        Assert.AreEqual((int)ErrorCodes.None, result);
        Assert.IsTrue(reqDirInfo.Exists);
        Assert.AreEqual(1, certs.Count);
        Assert.AreEqual(1, reqDirInfo.GetFiles("*", SearchOption.AllDirectories).Length);
    }

    /// <summary>
    /// Test failure case when no request directory is provided.
    /// </summary>
    [TestMethod]
    public void CertReqFailsNoReqDir_Test()
    {
        string reqDirPath = Path.Combine(TestContext!.TestRunDirectory, Path.GetRandomFileName());
        DirectoriesToDelete.Add(reqDirPath);

        string responseFilePath = WriteCommandLineArgsToVarsFile();

        int result = CommandLine.Execute(
        [
            "generate",
            $"@{responseFilePath}"
        ]);

        Assert.AreEqual(1007, result);
        Assert.IsFalse(File.Exists(reqDirPath));
    }

    /// <summary>
    /// Test failure case when no request directory is provided.
    /// </summary>
    [TestMethod]
    public void CertReqCertInfoNotFound_Test()
    {
        string reqDirPath = Path.Combine(TestContext!.TestRunDirectory, Path.GetRandomFileName());
        DirectoriesToDelete.Add(reqDirPath);
        CommandLineArgs["RequestFolder"] = reqDirPath;
        CommandLineArgs["CertificateInfoFolderPath"] = "";

        string responseFilePath = WriteCommandLineArgsToVarsFile();

        int result = CommandLine.Execute(
        [
            "generate",
            $"@{responseFilePath}"
        ]);

        Assert.AreEqual((int)ErrorCodes.BadArguments, result);
        Assert.IsFalse(File.Exists(reqDirPath));
    }

    /// <summary>
    /// Test failure case when provided eku file does not exist.
    /// </summary>
    [TestMethod]
    public void CertReqEkuFileNotFound_Test()
    {
        string reqDirPath = Path.Combine(TestContext!.TestRunDirectory, Path.GetRandomFileName());
        DirectoriesToDelete.Add(reqDirPath);
        CommandLineArgs["RequestFolder"] = reqDirPath;
        CommandLineArgs["EkuValuesFilePath"] = "asdf";

        string responseFilePath = WriteCommandLineArgsToVarsFile();

        int result = CommandLine.Execute(
        [
            "generate",
            $"@{responseFilePath}"
        ]);

        Assert.AreEqual((int)ErrorCodes.FileNotFound, result);
        Assert.IsFalse(File.Exists(reqDirPath));
    }

    /// <summary>
    /// Test that the command invokes the certificate request submitter when configured.
    /// </summary>
    [TestMethod]
    public async Task CertRequestsWithMockCertificateRequestSubmitter_Test()
    {
        // Arrange - Create mock certificate request submitter
        Mock<ICertificateRequestSubmitter> mockSubmitter = new();
        CertificateOperationResult successResult = new(CertificateOperationType.PkitaSubmit, "TestGroup")
        {
            Success = true
        };

        mockSubmitter
            .Setup(s => s.SubmitCertificateRequestsAsync(
                It.IsAny<IDictionary<string, CertificateInfo>>(),
                It.IsAny<string>(),
                It.IsAny<ILogger>()))
            .ReturnsAsync([successResult]);

        string reqDirPath = Path.Combine(TestContext!.TestRunDirectory, Path.GetRandomFileName());
        DirectoriesToDelete.Add(reqDirPath);

        // Create command with mock submitter (no Azure Key Vault)
        GenerateCertRequestsCommand cmd = new(
            client: null,
            storeWrapper: null,
            certificateRequestSubmitter: mockSubmitter.Object)
        {
            RequestFolder = reqDirPath,
            EkuValuesFilePath = ResourceConstants.EkuValuesFilePath,
            CertificateInfoFolderPath = ResourceConstants.CertificateInfoFolderPath,
            CertificateNameFilter = "SBOMSha2", // Single certificate for simplicity
            SubmitToCA = true,
            Verbose = true
        };

        // Act
        int result = await cmd.RunAsync().ConfigureAwait(false);

        // Assert
        Assert.AreEqual((int)ErrorCodes.None, result);

        // Verify the submitter was called once with the generated CSRs
        mockSubmitter.Verify(
            s => s.SubmitCertificateRequestsAsync(
                It.Is<IDictionary<string, CertificateInfo>>(d => d.Count == 1),
                It.IsAny<string>(),
                It.IsAny<ILogger>()),
            Times.Once);
    }

    /// <summary>
    /// Test that submitter failures are reported but don't crash the command.
    /// </summary>
    [TestMethod]
    public async Task CertRequestsWithFailingSubmitter_ReportsFailure_Test()
    {
        // Arrange - Create mock certificate request submitter that returns a failure
        Mock<ICertificateRequestSubmitter> mockSubmitter = new();
        CertificateOperationResult failedResult = new(CertificateOperationType.PkitaSubmit, "TestGroup")
        {
            Success = false,
            Exception = new InvalidOperationException("Simulated CA failure")
        };

        mockSubmitter
            .Setup(s => s.SubmitCertificateRequestsAsync(
                It.IsAny<IDictionary<string, CertificateInfo>>(),
                It.IsAny<string>(),
                It.IsAny<ILogger>()))
            .ReturnsAsync([failedResult]);

        string reqDirPath = Path.Combine(TestContext!.TestRunDirectory, Path.GetRandomFileName());
        DirectoriesToDelete.Add(reqDirPath);

        GenerateCertRequestsCommand cmd = new(
            client: null,
            storeWrapper: null,
            certificateRequestSubmitter: mockSubmitter.Object)
        {
            RequestFolder = reqDirPath,
            EkuValuesFilePath = ResourceConstants.EkuValuesFilePath,
            CertificateInfoFolderPath = ResourceConstants.CertificateInfoFolderPath,
            CertificateNameFilter = "SBOMSha2",
            SubmitToCA = true,
            Verbose = true
        };

        // Act
        int result = await cmd.RunAsync().ConfigureAwait(false);

        // Assert - Command should report failure but not crash
        Assert.AreEqual((int)ErrorCodes.OneOrMoreCertificateOperationsFailed, result);
    }

    /// <summary>
    /// Writes the command line args to a vars file
    /// </summary>
    /// <returns>The file path</returns>
    public string WriteCommandLineArgsToVarsFile()
    {
        StringBuilder builder = new();
        foreach (KVP arg in CommandLineArgs)
        {
            if (arg.Value is null)
            {
                builder.AppendLine($"/{arg.Key}");
            }
            else
            {
                builder.AppendLine($"/{arg.Key}:{arg.Value}");
            }
        }

        string path = Path.Combine(TestContext!.TestRunDirectory, "CommandLineArgs.vars");
        File.WriteAllText(path, builder.ToString());
        VerifyFileExists(path);
        return path;
    }
}
