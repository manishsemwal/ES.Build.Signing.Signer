// <copyright file="MergeCertRequestsCommandTests.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

// Ignore Spelling: Req Eku

namespace ES.Build.Certificates.Requester.Tests;
using System;
using System.Collections.Generic;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using Azure;
using Azure.Core;
using Azure.Identity;
using Azure.Security.KeyVault.Certificates;
using ES.Build.Certificates.Interfaces;
using ES.Build.Signing.Data.DataModels;
using ES.Build.Signing.Library;
using ES.Build.Signing.Signer.Tests;
using CommandLine = CommandLine;
using Moq;
using ES.Build.Signing.Data.Enums;

[TestClass]
public class MergeCertRequestsCommandTests : TestBase
{

    /// <summary>
    /// Gets or sets the tests command line args
    /// </summary>
    public Dictionary<string, string> CommandLineArgs { get; set; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        { "FriendlyNameSuffix", TestFriendlySuffix }
    };

    // A vault specifically set aside for integration testing. Should only be used for local tests sparingly.
    private static readonly Uri TestVault = new("https://certprovidertestvault.vault.azure.net/");

    /// <summary>
    /// Test successful merge of CALM signed public keys with pending certificates in AKV.
    /// To set up the test, certificates that were previously signed via CALM are downloaded,
    /// stripped of their public key signature, and then uploaded to AKV, and staged for merging.
    /// The signed public key from CALM is then processed by the 'MergeCertificates' command and
    /// sent up to the test AKV where a fully functional Windows test certificate is created.
    /// FOR ONE-OFF TESTING PURPOSES ONLY.
    /// </summary
    // [TestMethod]
    public async Task EndToEndWithCalmCerts_Test()
    {
        SignCertificateFileAndStoreWrapper storeWrapper = new();
        CertificateInfoProvider certInfoProvider = new(new EkuValueProvider(ResourceConstants.EkuValuesFilePath), ResourceConstants.CertificateInfoFolderPath);
        CertificateInfo[] certInfos = [.. certInfoProvider.GetAllCertificateInfos()];

        // Set retry based on official throttling guidance:
        // https://learn.microsoft.com/en-us/azure/key-vault/general/overview-throttling#how-to-throttle-your-app-in-response-to-service-limits
        CertificateClientOptions clientOptions = new()
        {
            Retry =
            {
                Delay= TimeSpan.FromSeconds(2),
                MaxDelay = TimeSpan.FromSeconds(16),
                MaxRetries = 5,
                Mode = RetryMode.Exponential
            }
        };

        // Initialize the CertificateClient instance. This is the key vault that will be modified for the test.
        CertificateClient client = new(TestVault, new DefaultAzureCredential(), clientOptions);

        // Initialize the CertificateClient instance. This is the key vault that contains the already signed test certificates.
        CertificateClient sourceClient = new(new Uri("insert-uri-to-completed-cert-vault"), new DefaultAzureCredential(), clientOptions);

        // Get the properties of the certificates in the test AKV. This is used later to merge tags successfully.
        Task<List<CertificateProperties>> certProps = KeyVaultCertificateHelper.GetCertificatePropertiesAsync(client);

        // Get the properties of the certificates in the source AKV. This is used to download the private certificates to re-sign.
        List<CertificateProperties> certPropsSource = await KeyVaultCertificateHelper.GetCertificatePropertiesAsync(sourceClient).ConfigureAwait(false);

        List<Task<KeyVaultCertificateOperationResult>> ops = [];
        foreach (CertificateProperties prop in certPropsSource)
        {
            // Download a fully functional Windows test certificate signed by CALM
            DownloadCertificateOptions options = new(prop.Name)
            {
                KeyStorageFlags = X509KeyStorageFlags.Exportable | X509KeyStorageFlags.PersistKeySet
            };
            X509Certificate2 cert = await sourceClient.DownloadCertificateAsync(options).ConfigureAwait(false);

            // Queue up the operation to re-sign and upload the certificate to the test AKV
            ops.Add(
                KeyVaultCertificateHelper.ReSignAndUploadCertAsync(
                    cert,
                    certInfos.FirstOrDefault(
                        (info) => info.Name.Equals(prop.Name,
                            StringComparison.InvariantCultureIgnoreCase)),
                    client,
                    certProps));
        }

        //Wait for all tasks to finish
        await Task.WhenAll(ops).ConfigureAwait(false);

        // Process the results
        foreach (Task<KeyVaultCertificateOperationResult> op in ops)
        {
            KeyVaultCertificateOperationResult result = await op.ConfigureAwait(false);
            Console.Error.WriteLine(result.ToString(true));
            Assert.IsTrue(result.Success);
        }

        // Merge the certificates
        CommandLineArgs["PublicKeys"] = "path/to/calm/cer/files";
        CommandLineArgs["AzureKeyVault"] = TestVault.ToString();
        CommandLineArgs["Verbose"] = "true";

        string responseFilePath = WriteCommandLineArgsToVarsFile();

        int exitCode = CommandLine.Execute(
        [
            "merge",
            $"@{responseFilePath}"
        ]);

        Assert.AreEqual((int)ErrorCodes.None, exitCode);
    }

    /// <summary>
    /// Test unsuccessful execution of the MergeCertificates when invalid AKVs are provided.
    /// </summary>
    [TestMethod]
    public void NoMergeDestinationFailure_Test()
    {
        string pubKeyDirPath = Path.Combine(TestContext!.TestRunDirectory, Path.GetRandomFileName());
        Directory.CreateDirectory(pubKeyDirPath);
        DirectoriesToDelete.Add(pubKeyDirPath);
        File.WriteAllText(Path.Combine(pubKeyDirPath, "TestLeaf1.cer"), "TestLeaf1");
        CommandLineArgs["PublicKeys"] = pubKeyDirPath;

        // Test no merge destination provided
        string responseFilePath = WriteCommandLineArgsToVarsFile();
        int result = CommandLine.Execute(
        [
            "merge",
            $"@{responseFilePath}"
        ]);

        Assert.AreEqual((int)ErrorCodes.BadArguments, result);

        // Test invalid merge destination provided
        CommandLineArgs["AzureKeyVault"] = "DollaDollaBills";
        responseFilePath = WriteCommandLineArgsToVarsFile();
        result = CommandLine.Execute(
        [
            "merge",
            $"@{responseFilePath}"
        ]);

        Assert.AreEqual(1004, result);
    }

    /// <summary>
    /// Test successful execution of MergeCertificates.
    /// </summary>
    [TestMethod]
    public async Task CertMergeSuccess_Test()
    {
        // Initialize the CertificateClient and AzureKeyVaultHelper instances
        Mock<CertificateClient> mockCertificateClient = new();
        Mock<Response<KeyVaultCertificateWithPolicy>> mockCertificateResponse = new();
        Mock<Response> mockResponse = new();
        List<Mock> mocks = [mockCertificateClient, mockCertificateResponse, mockResponse];
        mockResponse.Setup(r => r.IsError).Returns(false).Verifiable();
        mockResponse.Setup(r => r.ToString()).Returns("200 OK").Verifiable();
        mockCertificateResponse.Setup(r => r.GetRawResponse()).Returns(mockResponse.Object).Verifiable();
        mockCertificateClient
            .Setup(c => c.MergeCertificateAsync(It.IsAny<MergeCertificateOptions>(), default))
            .ReturnsAsync(mockCertificateResponse.Object).Verifiable();
        mockCertificateClient
            .Setup(c => c.VaultUri)
            .Returns(TestVault);

        // Setup Public Test Certificates
        X509Certificate2 root = CertificateRequestHelper.CreateRsaTestCertificate("CN=TestRoot")!;
        X509Certificate2 leaf1 = CertificateRequestHelper.CreateRsaTestCertificate("CN=LeafToBeSigned1", root)!;
        X509Certificate2 leaf2 = CertificateRequestHelper.CreateRsaTestCertificate("CN=LeafToBeSigned2", root)!;

        string pubKeyDirPath = Path.Combine(TestContext!.TestRunDirectory, Path.GetRandomFileName());
        Directory.CreateDirectory(pubKeyDirPath);
        DirectoriesToDelete.Add(pubKeyDirPath);

        File.WriteAllBytes(Path.Combine(pubKeyDirPath, "TestLeaf1.cer"), leaf1.Export(X509ContentType.Cert));
        File.WriteAllBytes(Path.Combine(pubKeyDirPath, "TestLeaf2.cer"), leaf2.Export(X509ContentType.Cert));

        MergeCertRequestsCommand mergeCertRequestsCommand = new(mockCertificateClient.Object)
        {
            AzureKeyVault = TestVault,
            PublicKeys = pubKeyDirPath,
            Verbose = true
        };

        int result = await mergeCertRequestsCommand.RunAsync();
        Assert.AreEqual((int)ErrorCodes.None, result);

        mockCertificateClient.Verify(c => c.MergeCertificateAsync(It.IsAny<MergeCertificateOptions>(), default), Times.Exactly(2));
        mockCertificateResponse.Verify(r => r.GetRawResponse(), Times.Exactly(2));
        mockResponse.Verify(r => r.IsError, Times.Exactly(2));
        mocks.ForEach(m => m.Verify());
    }

    /// <summary>
    /// Test unsuccessful execution of the merge command.
    /// </summary>
    [TestMethod]
    public async Task CertMergeFailure_Test()
    {
        // Initialize the CertificateClient and AzureKeyVaultHelper instances
        Mock<CertificateClient> mockCertificateClient = new();
        Mock<Response<KeyVaultCertificateWithPolicy>> mockCertificateResponse = new();
        Mock<Response> mockResponse = new();
        List<Mock> mocks = [mockCertificateClient, mockCertificateResponse, mockResponse];
        mockResponse.Setup(r => r.IsError).Returns(true).Verifiable();
        mockResponse.Setup(r => r.ToString()).Returns("500 Internal Server Error").Verifiable();
        mockCertificateResponse.Setup(r => r.GetRawResponse()).Returns(mockResponse.Object).Verifiable();
        mockCertificateClient
            .Setup(c => c.MergeCertificateAsync(It.IsAny<MergeCertificateOptions>(), default))
            .ReturnsAsync(mockCertificateResponse.Object).Verifiable();
        mockCertificateClient
            .Setup(c => c.VaultUri)
            .Returns(TestVault);

        // Setup Public Test Certificates
        X509Certificate2 root = CertificateRequestHelper.CreateRsaTestCertificate("CN=TestRoot");
        X509Certificate2 leaf1 = CertificateRequestHelper.CreateRsaTestCertificate("CN=LeafToBeSigned1", root);
        X509Certificate2 leaf2 = CertificateRequestHelper.CreateRsaTestCertificate("CN=LeafToBeSigned2", root);

        string pubKeyDirPath = Path.Combine(TestContext!.TestRunDirectory, Path.GetRandomFileName());
        Directory.CreateDirectory(pubKeyDirPath);
        DirectoriesToDelete.Add(pubKeyDirPath);

        File.WriteAllBytes(Path.Combine(pubKeyDirPath, "TestLeaf1.cer"), leaf1.Export(X509ContentType.Cert));
        File.WriteAllBytes(Path.Combine(pubKeyDirPath, "TestLeaf2.cer"), leaf2.Export(X509ContentType.Cert));

        MergeCertRequestsCommand mergeCertRequestsCommand = new(mockCertificateClient.Object)
        {
            AzureKeyVault = TestVault,
            PublicKeys = pubKeyDirPath,
            Verbose = true
        };

        int result = await mergeCertRequestsCommand.RunAsync();
        Assert.AreEqual((int)ErrorCodes.OneOrMoreCertificateOperationsFailed, result);

        mockCertificateClient.Verify(c => c.MergeCertificateAsync(It.IsAny<MergeCertificateOptions>(), default), Times.Exactly(2));
        mockCertificateResponse.Verify(r => r.GetRawResponse(), Times.Exactly(2));
        mockResponse.Verify(r => r.IsError, Times.Exactly(2));
        mocks.ForEach(m => m.Verify());
    }

    /// <summary>
    /// Test failure case when no request directory is provided.
    /// </summary>
    [TestMethod]
    public void CertMergeNoPublicKeysFailure_Test()
    {
        // Test no public key directory provided
        int result = CommandLine.Execute(
        [
            "merge"
        ]);

        Assert.AreEqual(1007, result);

        // Test when public key directory does not exist
        CommandLineArgs["PublicKeys"] = "SoDidTheDivineRightOfKings";
        string responseFilePath = WriteCommandLineArgsToVarsFile();

        result = CommandLine.Execute(
        [
            "merge",
            $"@{responseFilePath}"
        ]);

        Assert.AreEqual((int)ErrorCodes.FileNotFound, result);

        // Test public key directory is empty
        string pubKeyDirPath = Path.Combine(TestContext!.TestRunDirectory, Path.GetRandomFileName());
        Directory.CreateDirectory(pubKeyDirPath);
        DirectoriesToDelete.Add(pubKeyDirPath);

        CommandLineArgs["PublicKeys"] = pubKeyDirPath;
        responseFilePath = WriteCommandLineArgsToVarsFile();

        result = CommandLine.Execute(
        [
            "merge",
            $"@{responseFilePath}"
        ]);

        Assert.AreEqual((int)ErrorCodes.FileNotFound, result);
    }

    /// <summary>
    /// Test successful local merge with RSA certificates
    /// </summary>
    [TestMethod]
    public async Task LocalMergeRsaSuccess_Test()
    {
        // Arrange - Create test certificates
        X509Certificate2 root = CertificateRequestHelper.CreateRsaTestCertificate("CN=TestRoot");
        X509Certificate2 privateLeaf1 = CertificateRequestHelper.CreateRsaTestCertificate("CN=LocalLeaf1", root);
        X509Certificate2 privateLeaf2 = CertificateRequestHelper.CreateRsaTestCertificate("CN=LocalLeaf2", root);

        // Export public keys (signed certificates)
        X509Certificate2 signedPub1 = X509CertificateLoader.LoadCertificate(privateLeaf1.Export(X509ContentType.Cert));
        X509Certificate2 signedPub2 = X509CertificateLoader.LoadCertificate(privateLeaf2.Export(X509ContentType.Cert));

        // Setup directory with signed public keys
        string pubKeyDirPath = Path.Combine(TestContext!.TestRunDirectory, Path.GetRandomFileName());
        Directory.CreateDirectory(pubKeyDirPath);
        DirectoriesToDelete.Add(pubKeyDirPath);
        File.WriteAllBytes(Path.Combine(pubKeyDirPath, "LocalLeaf1.cer"), signedPub1.Export(X509ContentType.Cert));
        File.WriteAllBytes(Path.Combine(pubKeyDirPath, "LocalLeaf2.cer"), signedPub2.Export(X509ContentType.Cert));

        // Mock certificate store with private keys
        X509Certificate2Collection privateKeyStore = [privateLeaf1, privateLeaf2];
        Mock<ICertificateFileAndStoreWrapper> mockStoreWrapper = new();
        mockStoreWrapper.Setup(w => w.GetCertificateCollectionFromStore(It.IsAny<string>(), It.IsAny<StoreLocation>()))
            .Returns(privateKeyStore);
        mockStoreWrapper.Setup(w => w.InstallCertificates(It.IsAny<X509Certificate2Collection>(), It.IsAny<string>(), It.IsAny<StoreLocation>()));

        // Setup command
        MergeCertRequestsCommand command = new()
        {
            PublicKeys = pubKeyDirPath,
            LocalKeys = true,
            SourceStoreName = "REQUEST",
            SourceStoreLocation = StoreLocation.CurrentUser,
            DestinationStoreName = "FulfilledCertificates",
            X509StoreWrapper = mockStoreWrapper.Object,
            Verbose = true
        };

        // Act
        int result = await command.RunAsync().ConfigureAwait(false);

        // Assert
        Assert.AreEqual((int)ErrorCodes.None, result);
        mockStoreWrapper.Verify(w => w.GetCertificateCollectionFromStore("REQUEST", StoreLocation.CurrentUser), Times.Once);
        mockStoreWrapper.Verify(w => w.InstallCertificates(It.IsAny<X509Certificate2Collection>(), "FulfilledCertificates", StoreLocation.CurrentUser), Times.Exactly(2));
    }

    /// <summary>
    /// Test successful local merge with ECC certificates
    /// </summary>
    [TestMethod]
    public async Task LocalMergeEccSuccess_Test()
    {
        // Arrange - Create test certificates
        X509Certificate2 root = CertificateRequestHelper.CreateECDsaTestCertificate("CN=TestRoot");
        X509Certificate2 privateLeaf1 = CertificateRequestHelper.CreateECDsaTestCertificate("CN=LocalEccLeaf1", root);

        // Export public key (signed certificate)
        X509Certificate2 signedPub1 = X509CertificateLoader.LoadCertificate(privateLeaf1.Export(X509ContentType.Cert));

        // Setup directory with signed public keys
        string pubKeyDirPath = Path.Combine(TestContext!.TestRunDirectory, Path.GetRandomFileName());
        Directory.CreateDirectory(pubKeyDirPath);
        DirectoriesToDelete.Add(pubKeyDirPath);
        File.WriteAllBytes(Path.Combine(pubKeyDirPath, "LocalEccLeaf1.cer"), signedPub1.Export(X509ContentType.Cert));

        // Mock certificate store with private keys
        X509Certificate2Collection privateKeyStore = [privateLeaf1];
        Mock<ICertificateFileAndStoreWrapper> mockStoreWrapper = new();
        mockStoreWrapper.Setup(w => w.GetCertificateCollectionFromStore(It.IsAny<string>(), It.IsAny<StoreLocation>()))
            .Returns(privateKeyStore);
        mockStoreWrapper.Setup(w => w.InstallCertificates(It.IsAny<X509Certificate2Collection>(), It.IsAny<string>(), It.IsAny<StoreLocation>()));

        // Setup command
        MergeCertRequestsCommand command = new()
        {
            PublicKeys = pubKeyDirPath,
            LocalKeys = true,
            SourceStoreName = "REQUEST",
            SourceStoreLocation = StoreLocation.CurrentUser,
            DestinationStoreName = "FulfilledCertificates",
            X509StoreWrapper = mockStoreWrapper.Object,
            Verbose = true
        };

        // Act
        int result = await command.RunAsync().ConfigureAwait(false);

        // Assert
        Assert.AreEqual((int)ErrorCodes.None, result);
        mockStoreWrapper.Verify(w => w.InstallCertificates(It.IsAny<X509Certificate2Collection>(), "FulfilledCertificates", StoreLocation.CurrentUser), Times.Once);
    }

    /// <summary>
    /// Test failure when matching private key not found
    /// </summary>
    [TestMethod]
    public async Task LocalMergePrivateKeyNotFound_Test()
    {
        // Arrange - Create certificates with different keys
        X509Certificate2 root = CertificateRequestHelper.CreateRsaTestCertificate("CN=TestRoot");
        X509Certificate2 signedPub = CertificateRequestHelper.CreateRsaTestCertificate("CN=LocalLeaf1", root);
        X509Certificate2 differentPrivate = CertificateRequestHelper.CreateRsaTestCertificate("CN=DifferentLeaf", root);

        // Setup directory with signed public keys
        string pubKeyDirPath = Path.Combine(TestContext!.TestRunDirectory, Path.GetRandomFileName());
        Directory.CreateDirectory(pubKeyDirPath);
        DirectoriesToDelete.Add(pubKeyDirPath);
        File.WriteAllBytes(Path.Combine(pubKeyDirPath, "LocalLeaf1.cer"), X509CertificateLoader.LoadCertificate(signedPub.Export(X509ContentType.Cert)).Export(X509ContentType.Cert));

        // Mock certificate store with non-matching private key
        X509Certificate2Collection privateKeyStore = [differentPrivate];
        Mock<ICertificateFileAndStoreWrapper> mockStoreWrapper = new();
        mockStoreWrapper.Setup(w => w.GetCertificateCollectionFromStore(It.IsAny<string>(), It.IsAny<StoreLocation>()))
            .Returns(privateKeyStore);

        // Setup command
        MergeCertRequestsCommand command = new()
        {
            PublicKeys = pubKeyDirPath,
            LocalKeys = true,
            SourceStoreName = "REQUEST",
            SourceStoreLocation = StoreLocation.CurrentUser,
            DestinationStoreName = "FulfilledCertificates",
            X509StoreWrapper = mockStoreWrapper.Object,
            Verbose = true
        };

        // Act
        int result = await command.RunAsync().ConfigureAwait(false);

        // Assert
        Assert.AreEqual((int)ErrorCodes.OneOrMoreCertificateOperationsFailed, result);
    }

    /// <summary>
    /// Test local merge with destination folder specified
    /// </summary>
    [TestMethod]
    public async Task LocalMergeWithDestinationFolder_Test()
    {
        // Arrange
        X509Certificate2 root = CertificateRequestHelper.CreateRsaTestCertificate("CN=TestRoot");
        X509Certificate2 privateLeaf = CertificateRequestHelper.CreateRsaTestCertificate("CN=LocalLeafPfx", root);
        X509Certificate2 signedPub = X509CertificateLoader.LoadCertificate(privateLeaf.Export(X509ContentType.Cert));

        // Setup directories
        string pubKeyDirPath = Path.Combine(TestContext!.TestRunDirectory, Path.GetRandomFileName());
        string destFolderPath = Path.Combine(TestContext.TestRunDirectory, Path.GetRandomFileName());
        Directory.CreateDirectory(pubKeyDirPath);
        DirectoriesToDelete.Add(pubKeyDirPath);
        DirectoriesToDelete.Add(destFolderPath);
        File.WriteAllBytes(Path.Combine(pubKeyDirPath, "LocalLeafPfx.cer"), signedPub.Export(X509ContentType.Cert));

        // Mock certificate store
        X509Certificate2Collection privateKeyStore = [privateLeaf];
        Mock<ICertificateFileAndStoreWrapper> mockStoreWrapper = new();
        mockStoreWrapper.Setup(w => w.GetCertificateCollectionFromStore(It.IsAny<string>(), It.IsAny<StoreLocation>()))
            .Returns(privateKeyStore);
        mockStoreWrapper.Setup(w => w.InstallCertificates(It.IsAny<X509Certificate2Collection>(), It.IsAny<string>(), It.IsAny<StoreLocation>()));

        // Setup command with destination folder
        MergeCertRequestsCommand command = new()
        {
            PublicKeys = pubKeyDirPath,
            LocalKeys = true,
            SourceStoreName = "REQUEST",
            SourceStoreLocation = StoreLocation.CurrentUser,
            DestinationStoreName = "FulfilledCertificates",
            DestinationFolder = destFolderPath, // Specify destination folder for PFX files
            X509StoreWrapper = mockStoreWrapper.Object,
            Verbose = true
        };

        // Act
        int result = await command.RunAsync().ConfigureAwait(false);

        // Assert
        Assert.AreEqual((int)ErrorCodes.None, result);
        mockStoreWrapper.Verify(w => w.InstallCertificates(It.IsAny<X509Certificate2Collection>(), "FulfilledCertificates", StoreLocation.CurrentUser), Times.Once);
        
        // Verify PFX file was created in destination folder
        string expectedPfxPath = Path.Combine(destFolderPath, "LocalLeafPfx.pfx");
        Assert.IsTrue(File.Exists(expectedPfxPath), $"Expected PFX file not found at {expectedPfxPath}");
    }

    /// <summary>
    /// Test successful local merge with MLDsa44 certificates
    /// </summary>
    [TestMethod]
    [DataRow(AlgorithmType.MLDsa44)]
    [DataRow(AlgorithmType.MLDsa65)]
    [DataRow(AlgorithmType.MLDsa87)]
    public async Task LocalMergeMLDsa44Success_Test(AlgorithmType algorithm)
    {
        if (!MLDsa.IsSupported)
        {
            Assert.Inconclusive("MLDsa is not supported on this platform, skipping test.");
        }

        MLDsaAlgorithm mldsaType = CertificateRequestHelper.AlgorithmTypeToMLDsaType[algorithm];

        // Arrange - Create test certificates
        X509Certificate2 root = CertificateRequestHelper.CreateMLDsaTestCertificate("CN=TestRoot", algo: mldsaType);
        X509Certificate2 privateLeaf1 = CertificateRequestHelper.CreateMLDsaTestCertificate("CN=LocalMLDsaLeaf1", root, mldsaType);

        // Export public key (signed certificate)
        X509Certificate2 signedPub1 = X509CertificateLoader.LoadCertificate(privateLeaf1.Export(X509ContentType.Cert));

        // Setup directory with signed public keys
        string pubKeyDirPath = Path.Combine(TestContext!.TestRunDirectory, Path.GetRandomFileName());
        Directory.CreateDirectory(pubKeyDirPath);
        DirectoriesToDelete.Add(pubKeyDirPath);
        File.WriteAllBytes(Path.Combine(pubKeyDirPath, "LocalMLDsaLeaf1.cer"), signedPub1.Export(X509ContentType.Cert));

        // Mock certificate store with private keys
        X509Certificate2Collection privateKeyStore = [privateLeaf1];
        Mock<ICertificateFileAndStoreWrapper> mockStoreWrapper = new();
        mockStoreWrapper.Setup(w => w.GetCertificateCollectionFromStore(It.IsAny<string>(), It.IsAny<StoreLocation>()))
            .Returns(privateKeyStore);
        mockStoreWrapper.Setup(w => w.InstallCertificates(It.IsAny<X509Certificate2Collection>(), It.IsAny<string>(), It.IsAny<StoreLocation>()));

        // Setup command
        MergeCertRequestsCommand command = new()
        {
            PublicKeys = pubKeyDirPath,
            LocalKeys = true,
            SourceStoreName = "REQUEST",
            SourceStoreLocation = StoreLocation.CurrentUser,
            DestinationStoreName = "FulfilledCertificates",
            X509StoreWrapper = mockStoreWrapper.Object,
            Verbose = true
        };

        // Act
        int result = await command.RunAsync().ConfigureAwait(false);

        // Assert
        Assert.AreEqual((int)ErrorCodes.None, result);
        mockStoreWrapper.Verify(w => w.InstallCertificates(It.IsAny<X509Certificate2Collection>(), "FulfilledCertificates", StoreLocation.CurrentUser), Times.Once);
    }

    /// <summary>
    /// Test MLDsa local merge with destination folder specified
    /// </summary>
    [TestMethod]
    public async Task LocalMergeMLDsaWithDestinationFolder_Test()
    {
        if (!MLDsa.IsSupported)
        {
            Assert.Inconclusive("MLDsa is not supported on this platform, skipping test.");
        }

        // Arrange
        X509Certificate2 root = CertificateRequestHelper.CreateMLDsaTestCertificate("CN=TestRoot", algo: MLDsaAlgorithm.MLDsa65);
        X509Certificate2 privateLeaf = CertificateRequestHelper.CreateMLDsaTestCertificate("CN=LocalMLDsaLeafPfx", root, MLDsaAlgorithm.MLDsa65);
        X509Certificate2 signedPub = X509CertificateLoader.LoadCertificate(privateLeaf.Export(X509ContentType.Cert));

        // Setup directories
        string pubKeyDirPath = Path.Combine(TestContext!.TestRunDirectory, Path.GetRandomFileName());
        string destFolderPath = Path.Combine(TestContext.TestRunDirectory, Path.GetRandomFileName());
        Directory.CreateDirectory(pubKeyDirPath);
        DirectoriesToDelete.Add(pubKeyDirPath);
        DirectoriesToDelete.Add(destFolderPath);
        File.WriteAllBytes(Path.Combine(pubKeyDirPath, "LocalMLDsaLeafPfx.cer"), signedPub.Export(X509ContentType.Cert));

        // Mock certificate store
        X509Certificate2Collection privateKeyStore = [privateLeaf];
        Mock<ICertificateFileAndStoreWrapper> mockStoreWrapper = new();
        mockStoreWrapper.Setup(w => w.GetCertificateCollectionFromStore(It.IsAny<string>(), It.IsAny<StoreLocation>()))
            .Returns(privateKeyStore);
        mockStoreWrapper.Setup(w => w.InstallCertificates(It.IsAny<X509Certificate2Collection>(), It.IsAny<string>(), It.IsAny<StoreLocation>()));

        // Setup command with destination folder
        MergeCertRequestsCommand command = new()
        {
            PublicKeys = pubKeyDirPath,
            LocalKeys = true,
            SourceStoreName = "REQUEST",
            SourceStoreLocation = StoreLocation.CurrentUser,
            DestinationStoreName = "FulfilledCertificates",
            DestinationFolder = destFolderPath, // Specify destination folder for PFX files
            X509StoreWrapper = mockStoreWrapper.Object,
            Verbose = true
        };

        // Act
        int result = await command.RunAsync().ConfigureAwait(false);

        // Assert
        Assert.AreEqual((int)ErrorCodes.None, result);
        mockStoreWrapper.Verify(w => w.InstallCertificates(It.IsAny<X509Certificate2Collection>(), "FulfilledCertificates", StoreLocation.CurrentUser), Times.Once);
        
        // Verify PFX file was created in destination folder
        string expectedPfxPath = Path.Combine(destFolderPath, "LocalMLDsaLeafPfx.pfx");
        Assert.IsTrue(File.Exists(expectedPfxPath), $"Expected PFX file not found at {expectedPfxPath}");
    }

    /// <summary>
    /// Test local merge requires source store name
    /// </summary>
    [TestMethod]
    public async Task LocalMergeRequiresSourceStoreName_Test()
    {
        // Arrange
        string pubKeyDirPath = Path.Combine(TestContext!.TestRunDirectory, Path.GetRandomFileName());
        Directory.CreateDirectory(pubKeyDirPath);
        DirectoriesToDelete.Add(pubKeyDirPath);
        
        // Create a dummy .cer file so we pass the empty directory check
        File.WriteAllBytes(Path.Combine(pubKeyDirPath, "dummy.cer"), [1, 2, 3]);

        // Setup command without source store name
        MergeCertRequestsCommand command = new()
        {
            PublicKeys = pubKeyDirPath,
            LocalKeys = true,
            SourceStoreName = null, // Missing required parameter
            SourceStoreLocation = StoreLocation.CurrentUser,
            DestinationStoreName = "FulfilledCertificates",
            Verbose = true
        };

        // Act - RunAsync catches exceptions and returns error codes
        int result = await command.RunAsync().ConfigureAwait(false);

        // Assert - Should return BadArguments error code
        Assert.AreEqual((int)ErrorCodes.BadArguments, result);
    }

    /// <summary>
    /// Test local merge requires destination store name
    /// </summary>
    [TestMethod]
    public async Task LocalMergeRequiresDestinationStoreName_Test()
    {
        // Arrange
        string pubKeyDirPath = Path.Combine(TestContext!.TestRunDirectory, Path.GetRandomFileName());
        Directory.CreateDirectory(pubKeyDirPath);
        DirectoriesToDelete.Add(pubKeyDirPath);
        
        // Create a dummy .cer file so we pass the empty directory check
        File.WriteAllBytes(Path.Combine(pubKeyDirPath, "dummy.cer"), [1, 2, 3]);

        // Setup command without destination store name
        MergeCertRequestsCommand command = new()
        {
            PublicKeys = pubKeyDirPath,
            LocalKeys = true,
            SourceStoreName = "REQUEST",
            SourceStoreLocation = StoreLocation.CurrentUser,
            DestinationStoreName = null, // Missing required parameter
            Verbose = true
        };

        // Act - RunAsync catches exceptions and returns error codes
        int result = await command.RunAsync().ConfigureAwait(false);

        // Assert - Should return BadArguments error code
        Assert.AreEqual((int)ErrorCodes.BadArguments, result);
    }

    /// <summary>
    /// Test local merge requires source store location
    /// </summary>
    [TestMethod]
    public async Task LocalMergeRequiresSourceStoreLocation_Test()
    {
        // Arrange
        string pubKeyDirPath = Path.Combine(TestContext!.TestRunDirectory, Path.GetRandomFileName());
        Directory.CreateDirectory(pubKeyDirPath);
        DirectoriesToDelete.Add(pubKeyDirPath);
        
        // Create a dummy .cer file so we pass the empty directory check
        File.WriteAllBytes(Path.Combine(pubKeyDirPath, "dummy.cer"), [1, 2, 3]);

        // Setup command without source store location
        MergeCertRequestsCommand command = new()
        {
            PublicKeys = pubKeyDirPath,
            LocalKeys = true,
            SourceStoreName = "REQUEST",
            SourceStoreLocation = null, // Missing required parameter
            DestinationStoreName = "FulfilledCertificates",
            Verbose = true
        };

        // Act - RunAsync catches exceptions and returns error codes
        int result = await command.RunAsync().ConfigureAwait(false);

        // Assert - Should return BadArguments error code
        Assert.AreEqual((int)ErrorCodes.BadArguments, result);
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
