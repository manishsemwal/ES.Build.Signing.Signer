// ---------------------------------------------------------------------------
// <copyright file="Class1.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ---------------------------------------------------------------------------

namespace ObserverTests
{
    using Azure.Identity;
    using Azure.Security.KeyVault.Secrets;
    using System;
    using System.Collections.Generic;
    using System.Runtime.CompilerServices;
    using System.Security.Cryptography;
    using System.Security.Cryptography.X509Certificates;

    public class TestBase
    {
        // IMPORTANT: To unit tests you must
        // 1. Get access to Core-ES-Signing-Dev subsription at https://ms.portal.azure.com/#@microsoft.onmicrosoft.com/resource/subscriptions/3f01c831-e426-4e17-99dd-de39d98c4ead/overview
        // 2. Get access to the es-dev-staging-auth key vault https://ms.portal.azure.com/#@microsoft.onmicrosoft.com/resource/subscriptions/3f01c831-e426-4e17-99dd-de39d98c4ead/resourceGroups/Dev_Subscription_Resources/providers/Microsoft.KeyVault/vaults/es-dev-staging-auth/overview
        // 3. Run the following in PowerShell as admin:
        //      Install-Module -Name Az -AllowClobber
        //      Connect-AzAccount`

        protected const string DevStagingVaultUrl = "https://es-dev-staging-auth.vault.azure.net/";
        protected static SecretClient Client { get; } = new SecretClient(new Uri(DevStagingVaultUrl), new DefaultAzureCredential());
        protected static List<string> CertsToRemove { get; set; } = [];

        /// <summary>
        /// If true, the test will remove all secrets from the key vault that contain the test method name
        /// Otherwise, only the secrets created by the current test run will be removed.
        /// </summary>
        protected static bool DeepClean { get; } = false;


        /// <summary>
        /// Creates a test certificate
        /// </summary>
        /// <param name="subjectName">The subject name</param>
        /// <param name="issuingCert">Optional: The issuing certificate</param>
        /// <returns>The certificate if created</returns>
        protected static X509Certificate2? CreateTestCertificate(string subjectName, X509Certificate2? issuingCert = null)
        {
            using ECDsa ecdsa = ECDsa.Create();

            CertificateRequest request = new(subjectName, ecdsa, HashAlgorithmName.SHA256);
            request.CertificateExtensions.Add(new X509BasicConstraintsExtension(true, true, 12, true));
            request.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.KeyCertSign, true));
            
            if (issuingCert == null)    // Root cert - self-signed
            {
                return request.CreateSelfSigned(DateTimeOffset.Now, DateTimeOffset.Now.AddYears(1));
            }

            return request  // Intermediate or leaf cert - signed by issuing cert
                .Create(issuingCert, issuingCert.NotBefore, issuingCert.NotAfter, new byte[] { 1, 2, 3, 4 })
                .CopyWithPrivateKey(ecdsa);
        }

        protected static X509Certificate2 CreateSingleCert([CallerMemberName] string testName = "methodUnknown") =>
            CreateTestCertificate($"CN={testName}-{Guid.NewGuid()}")!;

        protected static X509Certificate2Collection CreateTestChain([CallerMemberName] string testName = "methodUnknown")
        {
            string guid = Guid.NewGuid().ToString();
            string prefix = $"CN={testName}-{guid}";

            X509Certificate2? rootCert = CreateTestCertificate($"{prefix}-RootCert", null);
            X509Certificate2 rootPublicKeyCert = ExportCertificatePublicKey(rootCert!);

            X509Certificate2 intermediateCert = CreateTestCertificate($"{prefix}-IntermediateCert", rootCert)!;
            X509Certificate2 intermediatePublicKeyCert = ExportCertificatePublicKey(intermediateCert);

            X509Certificate2 leafCert = CreateTestCertificate($"{prefix}-LeafCert", intermediateCert)!;

            return [rootPublicKeyCert, intermediatePublicKeyCert, leafCert];
        }

        protected static X509Certificate2 ExportCertificatePublicKey(X509Certificate2 certificate)
        {
            var publicKeyBytes = certificate.Export(X509ContentType.Cert);
            return new X509Certificate2(publicKeyBytes);
        }

        protected static void CleanKeyVault(X509Certificate2Collection certs, [CallerMemberName] string caller = "name unknown")
        {
            if (DeepClean)
            {
                DeepCleanKeyVault(caller);
                return;
            }
            foreach (var cert in certs)
            {
                string secretName = cert.Subject.Split("CN=")[1];
                Client.StartDeleteSecret(secretName);
            }
        }

        protected static void CleanKeyVault(X509Certificate2 cert, [CallerMemberName] string caller = "name unknown")
        {
            if (DeepClean)
            {
                DeepCleanKeyVault(caller);
                return;
            }
            string secretName = cert.Subject.Split("CN=")[1];
            Client.StartDeleteSecret(secretName);
        }

        protected static void DeepCleanKeyVault(string caller)
        {
            Client.GetPropertiesOfSecrets().Select(s => s.Name).Where(n => n.Contains(caller)).ToList().ForEach(n => Client.StartDeleteSecret(n));
        }
    }
}
