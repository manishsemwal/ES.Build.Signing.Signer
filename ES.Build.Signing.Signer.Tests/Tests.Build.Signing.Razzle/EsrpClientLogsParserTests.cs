// <copyright file="EsrpClientLogsParserTests.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Signer.Tests.Esrp;

using ES.Build.Certificates;

[TestClass]
public sealed class EsrpClientLogsParserTests : TestBase
{
    private ICertificateFileAndStoreWrapper CertificateFileAndStoreWrapper { get; }
    private static string DeploymentDirectory { get; set; }
    private const string TestCertificateFile = "5bc4d759-431d-40c3-8ffb-1b09981823e3.pfx";

    public EsrpClientLogsParserTests()
    {
        CertificateFileAndStoreWrapper = new SignCertificateFileAndStoreWrapper();
    }

    [ClassInitialize]
    public static void ClassInitialize(TestContext context)
    {
        DeploymentDirectory = context.DeploymentDirectory;
    }

    [TestCleanup]
    public void TearDown()
    {
        string certPath = Path.Combine(DeploymentDirectory, TestCertificateFile);
        if (File.Exists(certPath))
        {
            RemoveCertChain(certPath);
        }
    }

    /// <summary>
    /// Test that verifies we can parse the ESRPResponse json object and log it.
    /// </summary>
    [DeploymentItem("TestData\\ESRPResponse.json")]
    [TestMethod]
    public void ESRPResponseTest()
    {
        string json = Path.Combine(TestContext?.TestDeploymentDir, "ESRPResponse.json");
        VerifyFileExists(json);

        string jsonContents = File.ReadAllText(json);
        Assert.IsNotNull(jsonContents);

        List<ESRPResponse> responseCollection = EsrpClientLogsParser.GetResponses(jsonContents);
        Assert.IsNotNull(responseCollection);

        ESRPResponse? response = responseCollection.FirstOrDefault();
        Assert.IsNotNull(response);

        Assert.AreEqual("NeoSigningServiceFailedError", response.ErrorCode);
        Assert.AreEqual(@"D:\wd\out\makeimg.BSPDB.xml.cab", response.File);
        Assert.AreEqual("kQXRtP2jEPCR+Maq5K3g+hbLzUzKtmAg1iDASvBhlxY=", response.FileHash);
        Assert.AreEqual("494", response.FileSizeInBytes);
        Assert.AreEqual("b05f4d82-94e1-4b04-84af-4fa58dd511cd", response.OperationId);
        Assert.AreEqual("0a2921a5-5edf-4d5c-b14e-da5d1af83960", response.SessionGuid);
        Assert.AreEqual("FailDoNotRetry", response.StatusCode);

        KVP errorKVP = response.Errors.FirstOrDefault(err => err.Key.EqualsIgnoreCase($"{nameof(ESRPResponse)}_error"));
        Assert.IsNotNull(errorKVP);
        Assert.AreEqual("An exception occurred in the NEO Static Signer service.", errorKVP.Value);

        KVP exceptionKVP = response.Errors.FirstOrDefault(err => err.Key.EqualsIgnoreCase($"{nameof(ESRPResponse)}_exception"));
        Assert.IsNotNull(exceptionKVP);
        Assert.AreEqual("Sign operation failed: The following operation set code does not exist: SigntoolSignNoVerify For RequestId: b05f4d82-94e1-4b04-84af-4fa58dd511cd", exceptionKVP.Value);

        // Test logging response as error
        foreach (var e in responseCollection)
        {
            // Note: You can test this is emitting real telemetry if you add an InstrumentationKey to point to the App Insights instance.
            // TestBase sets the key to empty to avoid unit tests logging to telemetry database, but you can set that if you need to do live testing.
            Log.Error(ErrorCodes.ESRPSigningError, nameof(ESRPResponse), kvp: e?.ToKVP());
        }
    }

    [TestMethod]
    public void ErrorLogIsEmpty()
    {
        string inputLog = Path.Combine(DeploymentDirectory, "TestData\\EmptyFile");
        var (errors, parseFailedMessage) = EsrpClientLogsParser.ExtractErrors(inputLog);
        Assert.IsTrue(errors.Count == 0);
        Assert.IsTrue(parseFailedMessage == string.Empty);
    }

    [TestMethod]
    public void LogWithErrorsIsParsedSuccessfully()
    {
        string inputLog = Path.Combine(DeploymentDirectory, "TestData\\EsrpClientFailureLogs\\ErrorLogs\\EsrpclientWithErrors");
        var (errors, parseFailedMessage) = EsrpClientLogsParser.ExtractErrors(inputLog);
        Assert.IsTrue(errors.Count == 4);
        Assert.IsTrue(parseFailedMessage == string.Empty);
        foreach (string error in errors)
        {
            Assert.IsTrue(!error.Contains(Environment.NewLine));
        }
    }

    [TestMethod]
    public void LogWithNoError()
    {
        string inputLog = Path.Combine(DeploymentDirectory, "TestData\\EsrpClientFailureLogs\\ErrorLogs\\EsrpclientWithNoError");
        var (errors, parseFailedMessage) = EsrpClientLogsParser.ExtractErrors(inputLog);
        Assert.IsTrue(errors.Count == 0);
        Assert.IsTrue(parseFailedMessage == string.Empty);
    }

    [TestMethod]
    public void LogWithErrorButNoEndPattern()
    {
        string inputLog = Path.Combine(DeploymentDirectory, "TestData\\EsrpClientFailureLogs\\ErrorLogs\\EsrpclientWithErrorAndNoEndPattern");
        var (errors, parseFailedMessage) = EsrpClientLogsParser.ExtractErrors(inputLog);
        Assert.IsTrue(errors.Count == 1);
        Assert.IsTrue(parseFailedMessage == string.Empty);
    }

    [TestMethod]
    public void ErrorLogFileDoesntExist()
    {
        string inputLog = Path.Combine(DeploymentDirectory, "random");
        var (errors, parseFailedMessage) = EsrpClientLogsParser.ExtractErrors(inputLog);
        Assert.IsTrue(errors.Count == 0);
        Assert.IsTrue(!string.IsNullOrEmpty(parseFailedMessage));
    }

    /// <summary>
    /// Test when there is no response log contents
    /// </summary>
    [TestMethod]
    public void ResponseLogIsEmpty()
    {
        string inputLog = Path.Combine(DeploymentDirectory, "TestData\\EmptyFile");
        VerifyFileExists(inputLog);

        string jsonContents = File.ReadAllText(inputLog);
        var responses = EsrpClientLogsParser.GetResponses(jsonContents);

        Assert.IsNotNull(responses);
        Assert.IsFalse(responses.Any());

        var errorMessage = LogErrorMessages.FirstOrDefault(l => l.Contains($"{Log.SigningErrorPrefix}SGNR1032: Unable to deserialize ESRPResponse"));
        Assert.IsNotNull(errorMessage);
    }

    [TestMethod]
    public void ResponseLogWithValidJson()
    {
        string inputLog = Path.Combine(DeploymentDirectory, "TestData\\EsrpClientFailureLogs\\ResponseLogs\\EsrpclientValidResponse");
        VerifyFileExists(inputLog);

        string jsonContents = File.ReadAllText(inputLog);
        Assert.IsFalse(string.IsNullOrWhiteSpace(jsonContents));
        var responses = EsrpClientLogsParser.GetResponses(jsonContents);

        Assert.IsNotNull(responses);
        Assert.IsTrue(responses.Count == 493);
    }

    [TestMethod]
    public void ResponseLogWithInvalidJson()
    {
        string inputLog = Path.Combine(DeploymentDirectory, $"TestData\\EsrpClientFailureLogs\\ResponseLogs\\EsrpclientInvalidResponse");
        VerifyFileExists(inputLog);

        string jsonContents = File.ReadAllText(inputLog);
        var responses = EsrpClientLogsParser.GetResponses(jsonContents);

        Assert.IsNotNull(responses);
        Assert.IsFalse(responses.Any());

        string? errorMessage = LogErrorMessages.FirstOrDefault(l => l.Contains($"{Log.SigningErrorPrefix}SGNR1032: Unable to deserialize ESRPResponse"));
        Assert.IsNotNull(errorMessage);

        string? errorMessage2 = LogErrorMessages.FirstOrDefault(l => l.Contains($"{Log.SigningErrorPrefix}SGNR1032: Newtonsoft.Json.JsonSerializationException: Unexpected end when deserializing object"));
        Assert.IsNotNull(errorMessage2);
    }

    #region Extract Auth JSON data tests

    [TestMethod]
    public void SuccessfulExtractionOfDataFromAuthJson()
    {
        // Arrange
        const string authCertStoreName = CertStoreNames.Test;
        const string rscStoreName = CertStoreNames.My;
        const string authJson = "{ \"AuthenticationType\": \"AAD_CERT\", \"ClientId\" :\"5bc4d759-431d-40c3-8ffb-1b09981823e3\", " +
        "\"AuthCert\":	{ \"SubjectName\": \"5bc4d759-431d-40c3-8ffb-1b09981823e3\", \"StoreLocation\" : \"CurrentUser\", \"StoreName\": \"" + authCertStoreName + "\" }, " +
        "\"RequestSigningCert\": { \"SubjectName\": \"5bc4d759-431d-40c3-8ffb-1b09981823e3\", \"StoreLocation\" : \"CurrentUser\", \"StoreName\": \"" + rscStoreName + "\" }}";
        var expectedSubjectNames = new List<string>
        {
            "CN=5bc4d759-431d-40c3-8ffb-1b09981823e3",
            "CN=EsrpClientTest-IntermediateCert",
            "CN=EsrpClientTest-RootCert",
        };

        CreateTestCertificatesChain();

        string certPath = Path.Combine(DeploymentDirectory, TestCertificateFile);
        InstallCertChain(certPath, authCertStoreName);

        // Act
        var (authData, failMessage) =
            EsrpClientLogsParser.ExtractDataFromAuthJson(authJson, CertificateFileAndStoreWrapper);

        // Assert
        Assert.IsTrue(string.IsNullOrEmpty(failMessage));
        Assert.IsNotNull(authData);
        Assert.AreEqual(authData.ClientId, "5bc4d759-431d-40c3-8ffb-1b09981823e3");
        Assert.IsTrue(authData.CertsChain.Count == 2);
        Assert.IsNotNull(authData.CertsChain[CertType.AuthCert]);
        Assert.IsNotNull(authData.CertsChain[CertType.RequestSigningCert]);

        var actualSubjectNames = new List<string>();
        foreach (X509Certificate2 cert in authData.CertsChain[CertType.AuthCert])
        {
            actualSubjectNames.Add(cert.SubjectName.Name);
        }

        CollectionAssert.AreEquivalent(expectedSubjectNames, actualSubjectNames);

        // Cert store cleanup
        RemoveCertChain(certPath);
    }

    [TestMethod]
    public void ExtractDataFromEmptyAuthJson_ShouldGiveNullResult_WithFailureMessage()
    {
        // Arrange
        var wrapperMock = new Mock<ICertificateFileAndStoreWrapper>();

        // Act
        var (authData, failMessage) =
            EsrpClientLogsParser.ExtractDataFromAuthJson(string.Empty, wrapperMock.Object);

        // Assert
        Assert.IsTrue(!string.IsNullOrEmpty(failMessage));
        Assert.IsNull(authData);
    }

    [TestMethod]
    public void ExtractDataFromNullAuthJsonString_ShouldGiveNullResult_WithFailureMessage()
    {
        // Arrange
        var wrapperMock = new Mock<ICertificateFileAndStoreWrapper>();

        // Act
        var (authData, failMessage) =
            EsrpClientLogsParser.ExtractDataFromAuthJson(null, wrapperMock.Object);

        // Assert
        Assert.IsTrue(!string.IsNullOrEmpty(failMessage));
        Assert.IsNull(authData);
    }

    [TestMethod]
    public void ExtractDataFromAuthJsonStringWithWhitespacesOnly_ShouldGiveNullResult_WithFailureMessage()
    {
        // Arrange
        var wrapperMock = new Mock<ICertificateFileAndStoreWrapper>();

        // Act
        var (authData, failMessage) =
            EsrpClientLogsParser.ExtractDataFromAuthJson("    ", wrapperMock.Object);

        // Assert
        Assert.IsTrue(!string.IsNullOrEmpty(failMessage));
        Assert.IsNull(authData);
    }

    [TestMethod]
    public void ExtractDataFromInvalidAuthJsonString_ShouldHandleException()
    {
        // Arrange
        const string authJson = "{ \"AuthenticationType\": \"AAD_CERT\", \"ClientId\" :\"5bc4d759-431d-40c3-8ffb-1b09981823e3\", " +
        "\"AuthCert\":	{ \"SubjectName\": \"5bc4d759-431d-40c3-8ffb-1b09981823e3\", \"StoreLocation\" : \"CurrentUser\", \"StoreName\":\"My\" }, " +
        "\"RequestSigningCert\": { \"SubjectName\": \"5bc4d759-431d-40c3-8ffb-1b09981823e3\", \"StoreLocation\" : \"CurrentUser\", \"StoreName\":\"My\" ";
        var wrapperMock = new Mock<ICertificateFileAndStoreWrapper>();

        // Act
        var (authData, failMessage) =
            EsrpClientLogsParser.ExtractDataFromAuthJson(authJson, wrapperMock.Object);

        // Assert
        Assert.IsTrue(!string.IsNullOrEmpty(failMessage));
        Assert.IsNull(authData);
    }

    [TestMethod]
    public void ExtractDataFromAuthFile_WithInvalidStoreName_ShouldReturnNullCertsChain()
    {
        // Arrange
        const string authJson = "{ \"AuthenticationType\": \"AAD_CERT\", \"ClientId\" :\"5bc4d759-431d-40c3-8ffb-1b09981823e3\", " +
        "\"AuthCert\":	{ \"SubjectName\": \"5bc4d759-431d-40c3-8ffb-1b09981823e3\", \"StoreLocation\" : \"CurrentUser\", \"StoreName\":\"Invalid\" }, " +
        "\"RequestSigningCert\": { \"SubjectName\": \"5bc4d759-431d-40c3-8ffb-1b09981823e3\", \"StoreLocation\" : \"CurrentUser\", \"StoreName\":\"Invalid\" }}";

        // Act
        var (authData, failMessage) =
            EsrpClientLogsParser.ExtractDataFromAuthJson(authJson, CertificateFileAndStoreWrapper);

        // Assert
        Assert.IsTrue(string.IsNullOrEmpty(failMessage));
        Assert.IsNotNull(authData);
        Assert.AreEqual(authData.ClientId, "5bc4d759-431d-40c3-8ffb-1b09981823e3");
        Assert.IsTrue(authData.CertsChain.Count == 2);
    }

    [TestMethod]
    public void ExtractDataFromAuthFile_WithNullStoreName_ShouldHandleException()
    {
        // Arrange
        const string authJson = "{ \"AuthenticationType\": \"AAD_CERT\", \"ClientId\" :\"5bc4d759-431d-40c3-8ffb-1b09981823e3\", " +
        "\"AuthCert\":	{ \"SubjectName\": \"5bc4d759-431d-40c3-8ffb-1b09981823e3\", \"StoreLocation\" : \"CurrentUser\" }, " +
        "\"RequestSigningCert\": { \"SubjectName\": \"5bc4d759-431d-40c3-8ffb-1b09981823e3\", \"StoreLocation\" : \"CurrentUser\", \"StoreName\":\"Invalid\" }}";

        // Act
        var (authData, failMessage) =
            EsrpClientLogsParser.ExtractDataFromAuthJson(authJson, CertificateFileAndStoreWrapper);

        // Assert
        Assert.IsTrue(!string.IsNullOrEmpty(failMessage));
        Assert.IsNotNull(authData);
        Assert.AreEqual(authData.ClientId, "5bc4d759-431d-40c3-8ffb-1b09981823e3");
        Assert.IsNotNull(authData.AuthCert);
        Assert.IsNotNull(authData.RequestSigningCert);
        Assert.IsTrue(authData.CertsChain.Count == 0);
    }

    [TestMethod]
    public void ExtractDataFromAuthFile_WithCertsNotInstalled_ShouldReturnNullCertsChain()
    {
        // Arrange
        const string authJson = "{ \"AuthenticationType\": \"AAD_CERT\", \"ClientId\" :\"5bc4d759-431d-40c3-8ffb-1b09981823e3\", " +
        "\"AuthCert\":	{ \"SubjectName\": \"5bc4d759-431d-40c3-8ffb-1b09981823e3\", \"StoreLocation\" : \"CurrentUser\", \"StoreName\":\"My\" }, " +
        "\"RequestSigningCert\": { \"SubjectName\": \"5bc4d759-431d-40c3-8ffb-1b09981823e3\", \"StoreLocation\" : \"CurrentUser\", \"StoreName\":\"My\" }}";

        // Act
        var (authData, failMessage) =
            EsrpClientLogsParser.ExtractDataFromAuthJson(authJson, CertificateFileAndStoreWrapper);

        // Assert
        Assert.IsTrue(string.IsNullOrEmpty(failMessage));
        Assert.IsNotNull(authData);
        Assert.AreEqual(authData.ClientId, "5bc4d759-431d-40c3-8ffb-1b09981823e3");
        Assert.IsTrue(authData.CertsChain.Count == 2);
    }

    [TestMethod]
    public void ExtractDataFromAuthFile_WithInvalidStoreLocation_ShouldHandleExceptions()
    {
        // Arrange
        const string authJson = "{ \"AuthenticationType\": \"AAD_CERT\", \"ClientId\" :\"5bc4d759-431d-40c3-8ffb-1b09981823e3\", " +
        "\"AuthCert\":	{ \"SubjectName\": \"5bc4d759-431d-40c3-8ffb-1b09981823e3\", \"StoreLocation\" : \"Invalid\", \"StoreName\":\"My\" }, " +
        "\"RequestSigningCert\": { \"SubjectName\": \"5bc4d759-431d-40c3-8ffb-1b09981823e3\", \"StoreLocation\" : \"Invalid\", \"StoreName\":\"My\" }}";

        // Act
        var (authData, failMessage) =
            EsrpClientLogsParser.ExtractDataFromAuthJson(authJson, CertificateFileAndStoreWrapper);

        // Assert
        Assert.IsTrue(!string.IsNullOrEmpty(failMessage));
        Assert.IsNotNull(authData);
        Assert.AreEqual(authData.ClientId, "5bc4d759-431d-40c3-8ffb-1b09981823e3");
        Assert.IsNotNull(authData.AuthCert);
        Assert.IsNotNull(authData.RequestSigningCert);
        Assert.IsTrue(authData.CertsChain.Count == 0);
    }

    [TestMethod]
    public void ExtractDataFromAuthFile_WithInvalidRequestSigningCertStoreLocation_ShouldHandleExceptions()
    {
        // Arrange
        const string authJson = "{ \"AuthenticationType\": \"AAD_CERT\", \"ClientId\" :\"5bc4d759-431d-40c3-8ffb-1b09981823e3\", " +
        "\"AuthCert\":	{ \"SubjectName\": \"5bc4d759-431d-40c3-8ffb-1b09981823e3\", \"StoreLocation\" : \"CurrentUser\", \"StoreName\":\"My\" }, " +
        "\"RequestSigningCert\": { \"SubjectName\": \"5bc4d759-431d-40c3-8ffb-1b09981823e3\", \"StoreLocation\" : \"Invalid\", \"StoreName\":\"My\" }}";

        // Act
        var (authData, failMessage) =
            EsrpClientLogsParser.ExtractDataFromAuthJson(authJson, CertificateFileAndStoreWrapper);

        // Assert
        Assert.IsTrue(!string.IsNullOrEmpty(failMessage));
        Assert.IsNotNull(authData);
        Assert.AreEqual(authData.ClientId, "5bc4d759-431d-40c3-8ffb-1b09981823e3");
        Assert.IsNotNull(authData.AuthCert);
        Assert.IsNotNull(authData.RequestSigningCert);
        Assert.IsTrue(authData.CertsChain.Count == 1);
    }

    [TestMethod]
    public void ExtractDataFromAuthFile_WithMissingCertDefinitionInJson_ShouldReturnEmptyCertsChain()
    {
        // Arrange
        const string authJson = "{ \"AuthenticationType\": \"AAD_CERT\", \"ClientId\" :\"5bc4d759-431d-40c3-8ffb-1b09981823e3\" }";
        var wrapperMock = new Mock<ICertificateFileAndStoreWrapper>();

        // Act
        var (authData, failMessage) =
            EsrpClientLogsParser.ExtractDataFromAuthJson(authJson, wrapperMock.Object);

        // Assert
        Assert.IsTrue(string.IsNullOrEmpty(failMessage));
        Assert.IsNotNull(authData);
        Assert.AreEqual(authData.ClientId, "5bc4d759-431d-40c3-8ffb-1b09981823e3");
        Assert.IsNull(authData.AuthCert);
        Assert.IsNull(authData.RequestSigningCert);
        Assert.IsTrue(authData.CertsChain.Count == 0);
    }

    [TestMethod]
    public void ExtractDataFromAuthFile_WithMissingStoreDefinitionInJson_ShouldHandleExceptions()
    {
        // Arrange
        const string authJson = "{ \"AuthenticationType\": \"AAD_CERT\", \"ClientId\" :\"5bc4d759-431d-40c3-8ffb-1b09981823e3\", " +
        "\"AuthCert\":	{ \"SubjectName\": \"5bc4d759-431d-40c3-8ffb-1b09981823e3\" }, " +
        "\"RequestSigningCert\": { \"SubjectName\": \"5bc4d759-431d-40c3-8ffb-1b09981823e3\" }}";

        // Act
        var (authData, failMessage) =
            EsrpClientLogsParser.ExtractDataFromAuthJson(authJson, CertificateFileAndStoreWrapper);

        // Assert
        Assert.IsTrue(!string.IsNullOrEmpty(failMessage));
        Assert.IsNotNull(authData);
        Assert.AreEqual(authData.ClientId, "5bc4d759-431d-40c3-8ffb-1b09981823e3");
        Assert.IsNotNull(authData.AuthCert);
        Assert.IsNotNull(authData.RequestSigningCert);
        Assert.IsTrue(authData.CertsChain.Count == 0);
    }

    #endregion Extract Auth JSON data tests

    private void CreateTestCertificatesChain()
    {
        X509Certificate2 rootCert = CertificateRequestHelper.CreateECDsaTestCertificate("CN=EsrpClientTest-RootCert");
        SaveCertificateToPfxFile("EsrpClientTest-RootCert.pfx", rootCert, null, null);

        var chain = new X509Certificate2Collection();
        X509Certificate2 intermediateCert = CertificateRequestHelper.CreateECDsaTestCertificate("CN=EsrpClientTest-IntermediateCert", rootCert);
        var rootPublicKeyCert = ExportCertificatePublicKey(rootCert);
        SaveCertificateToPfxFile("EsrpClientTest-IntermediateCert.pfx", intermediateCert, rootPublicKeyCert, chain);
        chain.Add(rootPublicKeyCert);

        X509Certificate2 leafCert = CertificateRequestHelper.CreateECDsaTestCertificate("CN=5bc4d759-431d-40c3-8ffb-1b09981823e3", intermediateCert);
        var intermediatePublicKeyCert = ExportCertificatePublicKey(intermediateCert);
        SaveCertificateToPfxFile(TestCertificateFile, leafCert, intermediatePublicKeyCert, chain);
    }

    private static void SaveCertificateToPfxFile(
        string filename,
        X509Certificate2 certificate,
        X509Certificate2 signingCertPublicKey,
        X509Certificate2Collection chain)
    {
        var certCollection = new X509Certificate2Collection(certificate);
        if (chain != null)
        {
            certCollection.AddRange(chain);
        }

        if (signingCertPublicKey != null)
        {
            certCollection.Add(signingCertPublicKey);
        }

        var certBytes = certCollection.Export(X509ContentType.Pkcs12);
        File.WriteAllBytes(Path.Combine(DeploymentDirectory, filename), certBytes);
    }

    private static X509Certificate2 ExportCertificatePublicKey(X509Certificate2 certificate)
    {
        var publicKeyBytes = certificate.Export(X509ContentType.Cert);
        return X509CertificateLoader.LoadCertificate(publicKeyBytes);
    }

    private void InstallCertChain(string certPath, string storeName, StoreLocation location = StoreLocation.CurrentUser)
    {
        X509Certificate2Collection certCollection =
            CertificateFileAndStoreWrapper.GetCertificateCollectionFromFile(certPath);
        CertificateFileAndStoreWrapper.InstallCertificates(certCollection, storeName, location);
    }

    private void RemoveCertChain(string certPath)
    {
        X509Certificate2Collection certCollection =
            CertificateFileAndStoreWrapper.GetCertificateCollectionFromFile(certPath);
        CertificateFileAndStoreWrapper.RemoveAllCertificates(certCollection, CertStoreNames.Test, StoreLocation.CurrentUser);
    }
}