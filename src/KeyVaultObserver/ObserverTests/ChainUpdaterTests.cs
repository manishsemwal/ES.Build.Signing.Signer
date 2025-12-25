// ---------------------------------------------------------------------------
// <copyright file="ChainUpdaterTests.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ---------------------------------------------------------------------------

using Azure.Identity;
using Azure.Security.KeyVault.Secrets;
using FluentAssertions;
using ObserverTests;
using System.Security.Cryptography.X509Certificates;
using TDK;

namespace Observer.ObserverChainUpdater.Tests
{
    [TestClass()]
    public class ChainUpdaterTests : TestBase
    {
        private static readonly ITelemetryContext Telemetry = TelemetryFactory.CreateEmptyTelemetryContext(Guid.NewGuid(), "Observer.ObserverChainUpdater");
        private static readonly SecretClient DefaultClient = new(new Uri(DevStagingVaultUrl), new DefaultAzureCredential());

        #region offline tests
        // Tests for methods with no online dependencies

        [TestMethod()]
        public void ConvertToSecretBasicSuccess()
        {
            // Arrange
            var cert = CreateSingleCert();

            // Act
            var secret = ChainUpdater.ConvertToSecret(cert, "Test");

            // Assert
            secret.Value.Should().NotBeEmpty();
            secret.Properties.Tags["CertificateType"].Should().Be("Test");
        }

        [TestMethod()]
        public void ConvertToSecretSelfSignedIsRoot()
        {
            // Arrange
            var cert = CreateSingleCert();

            // Act
            var secret = ChainUpdater.ConvertToSecret(cert);

            // Assert
            secret.Value.Should().NotBeEmpty();
            secret.Properties.Tags["CertificateType"].Should().Be("Root");
        }

        [TestMethod()]
        public void ConvertToSecretChainedIsIntermediate()
        {
            // Arrange
            var cert = CreateTestChain()[1];

            // Act
            var secret = ChainUpdater.ConvertToSecret(cert);

            // Assert
            secret.Value.Should().NotBeEmpty();
            secret.Properties.Tags["CertificateType"].Should().Be("Intermediate");
        }

        [TestMethod()]
        public void ConvertToSecretIsReversible()
        {
            // Arrange
            var cert = CreateTestChain()[1];

            // Act
            var secret = ChainUpdater.ConvertToSecret(cert);
            var cert2 = new X509Certificate2(Convert.FromBase64String(secret.Value));

            // Assert
            cert2.GetCertHashString().Should().Be(cert.GetCertHashString());
        }

        [TestMethod()]
        public void GetCertNameFromQueueItemTest()
        {
            Assert.Inconclusive();  // Implement when I know the service bus message format
        }

        [TestMethod]
        public void GetCertificateTypeReturnsSetValue()
        {
            // Arrange
            var cert = CreateSingleCert();
            var secret = ChainUpdater.ConvertToSecret(cert, "Root");
            var updater = new ChainUpdater(Telemetry, DefaultClient);

            // Act
            var type = updater.GetCertificateType(secret);

            // Assert
            type.Should().Be("Root");
        }

        [TestMethod]
        public void GetCertificateTypeReturnsDefaultValue()
        {
            // Arrange
            var cert = CreateSingleCert();
            var secret = ChainUpdater.ConvertToSecret(cert);
            secret.Properties.Tags.Remove("CertificateType");
            var updater = new ChainUpdater(Telemetry, DefaultClient);

            // Act
            var type = updater.GetCertificateType(secret);

            // Assert
            type.Should().Be("Leaf");
        }

        [TestMethod()]
        public void GetRootsAndIntermediatesBasicSuccess()
        {
            // Arrange
            var updater = new ChainUpdater(Telemetry, DefaultClient);
            var certs = CreateTestChain();
            List<KeyVaultSecret> secrets = [];
            foreach (var cert in certs)
            {
                KeyVaultSecret secret = ChainUpdater.ConvertToSecret(cert);
                secret.Properties.Tags.Remove("CertificateType");
                secrets.Add(secret);
            }
            secrets[0].Properties.Tags["CertificateType"] = "Root";
            secrets[1].Properties.Tags["CertificateType"] = "Intermediate";

            // Act
            List<X509Certificate2>? rootsAndIntermediates = updater.GetRootsAndIntermediates(secrets);

            // Assert
            rootsAndIntermediates?.Count.Should().Be(2);
        }
        #endregion

        #region key vault tests
        // Tests for methods that perform key vault functions

        [TestMethod()]
        public void AddCertToKeyVaultBasicSuccess()
        {
            // Arrange
            var cert = CreateSingleCert();
            ChainUpdater updater = new(Telemetry, DefaultClient);

            try
            {
                // Act:
                Task t = Task.Run(() => updater.AddCertToKeyVaultAsync(cert, 3));
                t.Wait();
            }
            finally
            {
                // Clean up
                CleanKeyVault(cert);
            }
        }

        [TestMethod()]
        public void GetAllSecretsBasicSuccess()
        {
            // Arrange
            var cert = CreateSingleCert();
            string certname = cert.Subject.Split("CN=")[1];
            ChainUpdater updater = new(Telemetry, DefaultClient);
            _ = updater.AddCertToKeyVaultAsync(cert, 3);
            try
            {

                // Act
                var secrets = Task.Run(() => ChainUpdater.GetAllSecretsAsync(DefaultClient)).GetAwaiter().GetResult();

                // Assert
                secrets.FirstOrDefault(s => s.Name.Contains(certname)).Should().NotBeNull();
            }
            finally
            {
                // Clean up
                CleanKeyVault(cert);
            }
        }
        #endregion

        #region orchestration tests
        // Tests for the top-level orchestration methods. These require a connection to the key vault.

        [TestMethod]
        public void ProcessCertificateChainAllCertsInVaultNoAction()
        {
            // Arrange
            var certs = CreateTestChain();
            var policy = GetTestChainPolicy(certs);
            ChainUpdater updater = new(Telemetry, DefaultClient);

            // Act: Add all certs to the key vault
            List<Task> tasks = certs.Select(cert => updater.AddCertToKeyVaultAsync(cert, 3)).ToList();
            Task.WhenAll(tasks).Wait();

            // Assert
            try
            {
                Task.Run(() => updater.ProcessCertificateChain(certs[2], policy))
                    .GetAwaiter().GetResult().Should().Be(0, "The roots and intermediates should already be in the key vault.");
            }
            finally
            {
                CleanKeyVault(certs);
            }
        }

        [TestMethod]
        public void ProcessCertificateChainRootMissingAddsRootToKeyVault()
        {
            // Arrange
            var certs = CreateTestChain();
            var policy = GetTestChainPolicy(certs);
            ChainUpdater updater = new(Telemetry, DefaultClient);

            // Act: Add all certs to the key vault
            List<Task> tasks = [updater.AddCertToKeyVaultAsync(certs[1], 3), updater.AddCertToKeyVaultAsync(certs[2], 3)];
            Task.WhenAll(tasks).Wait();

            // Assert
            try
            {
                Task.Run(() => updater.ProcessCertificateChain(certs[2], policy))
                    .GetAwaiter().GetResult().Should().Be(1, "The root certificate should be added to the key vault.");
            }
            finally
            {
                CleanKeyVault(certs);
            }
        }

        [TestMethod]
        public void RunBasicSuccess()
        {
            Assert.Inconclusive();  // Implement when I know the service bus message format
        }

        [TestMethod]
        public void RunExceptionHandling()
        {
            Assert.Inconclusive();  // Implement when I know the service bus message format

            // JsonReaderException on invalid service bus message
            // RequestFailedException on missing leaf cert
            // CryptographicException on invalid cert from downloaded key vault secret -- may not need to test this
        }
        #endregion

        #region helper methods
        private static X509Certificate2 GetTestCertFromStore()
        {
            using X509Store store = new("ESRP_Test", StoreLocation.CurrentUser);
            store.Open(OpenFlags.ReadOnly);
            X509Certificate2? storeCert = store.Certificates.FirstOrDefault(c => c.Subject.Contains("Microsoft"));
            if (storeCert == null)
            {
                Assert.Inconclusive("This test only runs locally, and only on machines where the IC test certs are installed to the ESRP_Test store.");
            }

            return storeCert;
        }

        private static X509ChainPolicy GetTestChainPolicy(X509Certificate2Collection certs)
        {
            X509ChainPolicy policy = new();
            policy.ExtraStore.AddRange(certs);
            return policy;
        }
        #endregion

        #region external API verification
        // These tests are only to verify the behaviors of the X509Chain class that KeyVaultObserver relies on.

        [TestMethod]
        public void VerifyCertChainLogic_StoreCert()
        {
            // Arrange
            X509Certificate2 storeCert = GetTestCertFromStore();
            X509Chain chain = new();

            // Act
            bool success = chain.Build(storeCert);
            X509ChainStatus[] status = chain.ChainStatus;   // Keep this for debugging

            // Assert
            chain.ChainElements.Count.Should().Be(3);
        }

        [TestMethod]
        public void VerifyCertChainLogic_LocalCerts()
        {
            // Arrange
            X509Certificate2Collection certs = CreateTestChain();
            X509ChainPolicy policy = GetTestChainPolicy(certs);
            X509Chain chain = new()
            {
                ChainPolicy = policy
            };

            // Act
            bool success = chain.Build(certs[2]);
            X509ChainStatus[] status = chain.ChainStatus;   // Keep this for debugging

            // Assert
            chain.ChainElements.Count.Should().Be(3);
        }
        #endregion
    }
}

