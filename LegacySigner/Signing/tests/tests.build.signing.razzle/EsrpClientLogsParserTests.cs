// ----------------------------------------------------------------------------------------
// <copyright file="EsrpClientLogsParserTests.cs" company="Microsoft">
//      Copyright (c) Microsoft. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Internal.Windows.Tools.Signing.Razzle.Tests
{
    using Microsoft.Build.Signing;
    using Microsoft.Build.Signing.Razzle;
    using Microsoft.Internal.Windows.Tools.Build.Utilities;
    using Microsoft.VisualStudio.TestTools.UnitTesting;
    using Moq;
    using System;
    using System.Collections.Generic;
    using System.Security.Cryptography;
    using System.Security.Cryptography.X509Certificates;

    [TestClass]
    public sealed class EsrpClientLogsParserTests
    {
        private ICertificateFileAndStoreWrapper CertificateFileAndStoreWrapper { get; }
        private static string DeploymentDirectory { get; set; }
        private const string TestCertificateFile = "5bc4d759-431d-40c3-8ffb-1b09981823e3.pfx";

        public EsrpClientLogsParserTests()
        {
            CertificateFileAndStoreWrapper = new CertificateFileAndStoreWrapper();
        }

        [ClassInitialize]
        public static void ClassInitialize(TestContext context)
        {
            DeploymentDirectory = context.DeploymentDirectory;
        }

        [TestCleanup]
        public void TearDown()
        {
            string certPath = LongPath.Combine(DeploymentDirectory, TestCertificateFile);
            if (LongFile.Exists(certPath))
            {
                RemoveCertChain(certPath);
            }
        }

        [TestMethod]
        [DeploymentItem("TestData\\EmptyFile")]
        public void ErrorLogIsEmpty()
        {
            string inputLog = LongPath.Combine(DeploymentDirectory, "EmptyFile");
            var (errors, parseFailedMessage) = EsrpClientLogsParser.ExtractErrors(inputLog);
            Assert.IsTrue(errors.Count == 0);
            Assert.IsTrue(parseFailedMessage == string.Empty);
        }

        [TestMethod]
        [DeploymentItem("TestData\\EsrpClientFailureLogs\\ErrorLogs\\EsrpclientWithErrors")]
        public void LogWithErrorsIsParsedSuccessfully()
        {
            string inputLog = LongPath.Combine(DeploymentDirectory, "EsrpclientWithErrors");
            var (errors, parseFailedMessage) = EsrpClientLogsParser.ExtractErrors(inputLog);
            Assert.IsTrue(errors.Count == 4);
            Assert.IsTrue(parseFailedMessage == string.Empty);
            foreach (string error in errors)
            {
                Assert.IsTrue(!error.Contains(Environment.NewLine));
            }
        }

        [TestMethod]
        [DeploymentItem("TestData\\EsrpClientFailureLogs\\ErrorLogs\\EsrpclientWithNoError")]
        public void LogWithNoError()
        {
            string inputLog = LongPath.Combine(DeploymentDirectory, "EsrpclientWithNoError");
            var (errors, parseFailedMessage) = EsrpClientLogsParser.ExtractErrors(inputLog);
            Assert.IsTrue(errors.Count == 0);
            Assert.IsTrue(parseFailedMessage == string.Empty);
        }

        [TestMethod]
        [DeploymentItem("TestData\\EsrpClientFailureLogs\\ErrorLogs\\EsrpclientWithErrorAndNoEndPattern")]
        public void LogWithErrorButNoEndPattern()
        {
            string inputLog = LongPath.Combine(DeploymentDirectory, "EsrpclientWithErrorAndNoEndPattern");
            var (errors, parseFailedMessage) = EsrpClientLogsParser.ExtractErrors(inputLog);
            Assert.IsTrue(errors.Count == 1);
            Assert.IsTrue(parseFailedMessage == string.Empty);
        }

        [TestMethod]
        public void ErrorLogFileDoesntExist()
        {
            string inputLog = LongPath.Combine(DeploymentDirectory, "random");
            var (errors, parseFailedMessage) = EsrpClientLogsParser.ExtractErrors(inputLog);
            Assert.IsTrue(errors.Count == 0);
            Assert.IsTrue(!string.IsNullOrEmpty(parseFailedMessage));
        }

        [TestMethod]
        [DeploymentItem("TestData\\EmptyFile")]
        public void ResponseLogIsEmpty()
        {
            string inputLog = LongPath.Combine(DeploymentDirectory, "EmptyFile");
            var (errors, parseFailedMessage) = EsrpClientLogsParser.ExtractFailedResponsesFromJson(inputLog);
            Assert.IsTrue(errors.Count == 0);
            Assert.IsTrue(!string.IsNullOrEmpty(parseFailedMessage));
            Assert.IsTrue(parseFailedMessage.Contains("No response"));
        }

        [TestMethod]
        public void ResponseLogFileDoesntExist()
        {
            string inputLog = LongPath.Combine(DeploymentDirectory, "random");
            var (errors, parseFailedMessage) = EsrpClientLogsParser.ExtractFailedResponsesFromJson(inputLog);
            Assert.IsTrue(errors.Count == 0);
            Assert.IsTrue(!string.IsNullOrEmpty(parseFailedMessage));
        }

        [TestMethod]
        [DeploymentItem("TestData\\EsrpClientFailureLogs\\ResponseLogs\\EsrpclientValidResponse")]
        public void ResponseLogWithValidJson()
        {
            string inputLog = LongPath.Combine(DeploymentDirectory, "EsrpclientValidResponse");
            var (errors, parseFailedMessage) = EsrpClientLogsParser.ExtractFailedResponsesFromJson(inputLog);
            Assert.IsTrue(errors.Count == 1);
            Assert.IsTrue(!errors[0].Contains(Environment.NewLine));
            Assert.IsTrue(parseFailedMessage == string.Empty);
        }

        [TestMethod]
        [DeploymentItem("TestData\\EsrpClientFailureLogs\\ResponseLogs\\EsrpclientInvalidResponse")]
        public void ResponseLogWithInvalidJson()
        {
            string inputLog = LongPath.Combine(DeploymentDirectory, "EsrpclientInvalidResponse");
            var (errors, parseFailedMessage) = EsrpClientLogsParser.ExtractFailedResponsesFromJson(inputLog);
            Assert.IsTrue(errors.Count == 0);
            Assert.IsTrue(!string.IsNullOrEmpty(parseFailedMessage));
        }

        #region Extract Auth JSON data tests

        [TestMethod]
        public void SuccessfulExtractionOfDataFromAuthJson()
        {
            // Arrange
            const string authJson = "{ \"AuthenticationType\": \"AAD_CERT\", \"ClientId\" :\"5bc4d759-431d-40c3-8ffb-1b09981823e3\", " +
            "\"AuthCert\":	{ \"SubjectName\": \"5bc4d759-431d-40c3-8ffb-1b09981823e3\", \"StoreLocation\" : \"CurrentUser\", \"StoreName\":\"My\" }, " +
            "\"RequestSigningCert\": { \"SubjectName\": \"5bc4d759-431d-40c3-8ffb-1b09981823e3\", \"StoreLocation\" : \"CurrentUser\", \"StoreName\":\"My\" }}";
            var expectedSubjectNames = new List<string> 
            {
                "CN=5bc4d759-431d-40c3-8ffb-1b09981823e3",
                "CN=EsrpClientTest-IntermediateCert",
                "CN=EsrpClientTest-RootCert",
            };

            CreateTestCertificatesChain();

            string certPath = LongPath.Combine(DeploymentDirectory, TestCertificateFile);
            InstallCertChain(certPath);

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
            X509Certificate2 rootCert = CreateTestCertificate("CN=EsrpClientTest-RootCert", null);
            SaveCertificateToPfxFile("EsrpClientTest-RootCert.pfx", rootCert, null, null);

            var chain = new X509Certificate2Collection();
            X509Certificate2 intermediateCert = CreateTestCertificate("CN=EsrpClientTest-IntermediateCert", rootCert);
            var rootPublicKeyCert = ExportCertificatePublicKey(rootCert);
            SaveCertificateToPfxFile("EsrpClientTest-IntermediateCert.pfx", intermediateCert, rootPublicKeyCert, chain);
            chain.Add(rootPublicKeyCert);

            X509Certificate2 leafCert = CreateTestCertificate("CN=5bc4d759-431d-40c3-8ffb-1b09981823e3", intermediateCert);
            var intermediatePublicKeyCert = ExportCertificatePublicKey(intermediateCert);
            SaveCertificateToPfxFile(TestCertificateFile, leafCert, intermediatePublicKeyCert, chain);
        }

        private X509Certificate2 CreateTestCertificate(string subjectName, X509Certificate2 issuingCert)
        {
            X509Certificate2 testCert = null;
            using (var ecdsa = ECDsa.Create())
            {
                var request = new CertificateRequest(subjectName, ecdsa, HashAlgorithmName.SHA256);
                request.CertificateExtensions.Add(new X509BasicConstraintsExtension(true, false, 0, false));
                if (issuingCert == null)
                {
                    testCert = request.CreateSelfSigned(DateTimeOffset.Now, DateTimeOffset.Now.AddYears(1));
                }
                else
                {
                    var cert = request.Create(issuingCert, issuingCert.NotBefore, issuingCert.NotAfter, new byte[] { 1, 2, 3, 4 });
                    testCert = cert.CopyWithPrivateKey(ecdsa);
                }
            }

            return testCert;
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
            LongFile.WriteAllBytes(LongPath.Combine(DeploymentDirectory, filename), certBytes);
        }

        private static X509Certificate2 ExportCertificatePublicKey(X509Certificate2 certificate)
        {
            var publicKeyBytes = certificate.Export(X509ContentType.Cert);
            return new X509Certificate2(publicKeyBytes);
        }

        private void InstallCertChain(string certPath)
        {
            X509Certificate2Collection certCollection = 
                CertificateFileAndStoreWrapper.GetCertificateCollectionFromFile(certPath);
            CertificateFileAndStoreWrapper.InstallCertificates(certCollection, StoreName.My, StoreLocation.CurrentUser);
        }

        private void RemoveCertChain(string certPath)
        {
            X509Certificate2Collection certCollection =
                CertificateFileAndStoreWrapper.GetCertificateCollectionFromFile(certPath);
            CertificateFileAndStoreWrapper.RemoveAllCertificates(certCollection, StoreName.My, StoreLocation.CurrentUser);
        }
    }
}
