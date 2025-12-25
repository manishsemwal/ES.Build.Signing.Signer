// ---------------------------------------------------------------------------
// <copyright file="ServiceBusAlert.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ---------------------------------------------------------------------------

namespace Observer.ObserverChainUpdater;

using Azure;
using Azure.Security.KeyVault.Secrets;
using Microsoft.Azure.WebJobs;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Observer.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using TDK;
using KVP = System.Collections.Generic.KeyValuePair<string, string?>;
using MVP = System.Collections.Generic.KeyValuePair<string, double>;

/// <summary>
/// Initializes a new instance of the <see cref="ChainUpdater"/> class.
/// </summary>
/// <param name="telemetryContext"></param>
/// <param name="secretClient"></param>
public partial class ChainUpdater(ITelemetryContext telemetryContext, SecretClient secretClient)
{
    /// <summary>
    /// Gets the ITelemetry context provided by the dependency injection
    /// </summary>
    private ITelemetryContext Telemetry { get; } = telemetryContext;

    /// <summary>
    /// Gets the secret client provided by the dependency injection
    /// </summary>
    private SecretClient VaultClient { get; } = secretClient;

    // The details of the certificate that was rotated
    private KVP[] CertificateDetails = [];
    private KVP[] SecretDetails = [];
    private KVP VaultDetails;

    /// <summary>
    /// Supplies key vaults with missing root and intermediate certificates, if any, when it notified via the "certificaterotated" service bus queue that a certificate has been rotated.
    /// </summary>
    /// <param name="queueItem">The JSON-formatted message passed on the service bus by LogQuery</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    /// <exception cref="JsonReaderException">Thrown if <paramref name="queueItem"/> is not a valid JSON string.</exception>"
    /// <exception cref="RequestFailedException">Thrown if the request to add a secret to the key vault fails.</exception>"
    /// <exception cref="CryptographicException">Thrown if the secret value cannot be converted to an X509Certificate2</exception>"
    [FunctionName("ChainUpdater")]
    public async Task Run([ServiceBusTrigger("certificaterotated", Connection = "ServiceBusConnectionString")] string queueItem)
    {
        string certName = GetCertNameFromQueueItem(queueItem);  // Can throw JsonReaderException - handled in child method
        using var w = Telemetry.WatchMethod();

        try
        {
            Telemetry.Info("Getting Certificate", [new KVP("SecretName", certName)]);

            VaultDetails = new KVP("VaultUri", VaultClient.VaultUri.AbsoluteUri);
            KeyVaultSecret secret = await VaultClient.GetSecretAsync(certName);   // Can throw RequestFailedException

            SecretDetails = GetSecretDetails(secret);
            string certificateType = GetCertificateType(secret);

            if (certificateType == "Test" || certificateType == "Leaf")
            {
                // Build an X509Certificate2 object from the secret value
                X509Certificate2 cert = new(Convert.FromBase64String(secret.Value), (string)null, X509KeyStorageFlags.EphemeralKeySet);    // Can throw CryptographicException - handled in child method

                CertificateDetails = GetCertDetails(cert);

                // Check the certificate chain, and if a required root or intermediate is missing, add it to the key vault
                _= await ProcessCertificateChain(cert);
            }
        }
        catch (RequestFailedException ex)
        {
            Telemetry.Failed("Leaf node certificate not found in key vault", [
                new KVP("CertName", certName),
                VaultDetails,
                new KVP("HttpStatusCode", ex.Status.ToString()),
                new KVP("Message", ex.Message)]);
            throw;
        }
    }

    /// <summary>
    /// Attempts to parse <paramref name="queueItem"/> as a <see cref="CertificateRotatetdNotification"/> and return the name of the certificate that was rotated.
    /// </summary>
    /// <param name="queueItem">A JSON-formatted string whose structure matches the structure of a CertificateRotatedNotification.</param>
    /// <returns>The name of the certificate that was rotated.</returns>
    /// <exception cref="JsonReaderException">Thrown if <paramref name="queueItem"/> is not a valid JSON string.</exception>"
    public string GetCertNameFromQueueItem(string queueItem)
    {
        try
        {
            JObject queueArray = JObject.Parse(queueItem);
            CertificateRotatetdNotification certNotification = queueArray?.ToObject<CertificateRotatetdNotification>()
                ?? throw new JsonReaderException();
            return certNotification.CertificateName;
        }
        catch (JsonReaderException ex)
        {
            Telemetry.Failed("Failed to parse JSON from service bus queue", [
                new KVP("Message", ex.Message),
                new KVP("Content", queueItem)]);
            throw;
        }
    }

    /// <summary>
    /// Gets the certificate type from the secret's tags. Defaults to "Leaf" if no CertificateType tag is found.
    /// </summary>
    /// <param name="secret">The key vault secret to check.</param>
    /// <returns>The certificate type.</returns>
    public string GetCertificateType(KeyVaultSecret secret)
    {
        string certName = secret.Name;

        if (!secret.Properties.Tags.TryGetValue("CertificateType", out string? certificateType))
        {
            // TODO: figure out why TryGetValue is not finding the cert tag (it is in the telemetry event above)
            Telemetry.Info($"No CertificateType set for cert {certName}. Setting to 'Leaf'");
            certificateType = "Leaf";
        }

        return certificateType;
    }

    /// <summary>
    /// Processes the certificate chain of <paramref name="leafCert"/> and adds any missing root or intermediate certificates to the key vault.
    /// </summary>
    /// <param name="leafCert">The certificate to process.</param>
    /// <returns>The number of certificates added to the key vault.</returns>
    /// <exception cref="RequestFailedException">Thrown if the list of key vault secrets cannot be obtained.</exception>
    /// <exception cref="CryptographicException">Thrown if the certificate chain cannot be built, or a root or intermediate could not be parsed, or a certificate could not be added to key vault.</exception>""
    public async Task<int> ProcessCertificateChain(X509Certificate2 leafCert, X509ChainPolicy? chainPolicy=null)
    {
        int addedCerts = 0;
        // if cert has PrivateKey, then proceed
        if (leafCert.HasPrivateKey)
        {
            // Get the other certs from key vault and filter down to roots and intermediates
            List<X509Certificate2>? rootAndIntermediateCertificates = await GetRootsAndIntermediatesAsync() ?? [];  // Can throw CryptographicException - handled in child method

            // get certificate chain of decoded cert       
            X509Chain chain = new();
            chain.ChainPolicy = chainPolicy ?? chain.ChainPolicy;
            try
            {
                chain.Build(leafCert);
            }
            catch (CryptographicException ex)
            {
                Telemetry.Failed("The certificate was unreadable", CertificateDetails.Append(new KVP("message", ex.Message)));
                throw;
            }

            X509ChainElementCollection chainElements = chain.ChainElements;

            // loop through chain, if item not in root/intermediates
            // add to vault with CertificateType tag set correctly
            for (int i = 1; i < chainElements.Count; i++)
            {
                // skip first element in chainElements (start on int i = 1)
                X509Certificate2 currentCert = chainElements[i].Certificate;

                if (!rootAndIntermediateCertificates.Contains(currentCert))
                {
                    await AddCertToKeyVaultAsync(currentCert, 3);    // Can throw RequestFailedException -- handled in child method
                    Telemetry.Info("Added certificate to key vault",
                    [
                        new KVP("CertName", currentCert.SubjectName.Name),
                        new KVP("VaultName", VaultClient.VaultUri.AbsoluteUri)
                    ]);
                    addedCerts++;
                }
            }
        }
        else
        {
            // No need to throw here. Some public key certs may get rotated but they're not the ones we care about.
            Telemetry.Failed("Certificate has no private key", [ new KVP("x509 object", leafCert.ToString()) ]);
        }

        return addedCerts;
    }

    /// <summary>
    /// Adds a certificate to the key vault with retries.
    /// </summary>
    /// <param name="cert">The certificate to add.</param>
    /// <param name="maxRetries">The maximum number of retries.</param>
    /// <returns>A Task that describes success or failure.</returns>
    public async Task AddCertToKeyVaultAsync(X509Certificate2 cert, int maxRetries=3)
    {
        // Create the secret
        KeyVaultSecret secret = ConvertToSecret(cert);
        KVP[] chainCertDetails = GetCertDetails(cert);

        for (int i = 0; i < maxRetries; i++)
        {
            try
            {
                await VaultClient.SetSecretAsync(secret);
                return;
            }
            catch (RequestFailedException ex)
            {
                if (i+1 == maxRetries)
                {
                    Telemetry.Failed("Failed to add certificate to key vault", chainCertDetails.Concat(
                    [
                        new KVP("VaultName", VaultClient.VaultUri.AbsoluteUri),
                        new KVP("HttpStatusCode", ex.Status.ToString()),
                        new KVP("Reason", ex.Message)
                    ]));

                    throw;
                }
            }
        }
    }

    /// <summary>
    /// Converts an X509Certificate2 to a KeyVaultSecret
    /// </summary>
    /// <param name="cert">The certificate to convert</param>
    /// <param name="certificateType">The value of the CertificateType tag for the secret.
    /// Defaults to "Root" for self-signed and "Intermediate" for chained certificates.</param>
    /// <returns>Cert as a KeyVaultSecret</returns>
    public static KeyVaultSecret ConvertToSecret(X509Certificate2 cert, string? certificateType = null)
    {
        byte[] certRawData = cert.RawData;
        string value = Convert.ToBase64String(certRawData);

        // get the secret we just made so we can set the tags appropriately
        string secretName = cert.SubjectName.Name.Replace("CN=", "");

        // Remove any characters that are not letters, numbers, or dashes
        secretName = NotLetterNumberDash().Replace(secretName, "");

        // Create the secret
        KeyVaultSecret secret = new(secretName, value);
        secret.Properties.Tags["CertificateType"] = certificateType ?? (cert.Issuer == cert.SubjectName.Name ? "Root" : "Intermediate");
        secret.Properties.ExpiresOn = cert.NotAfter;
        secret.Properties.ContentType = "application/pkix-cert";

        return secret;
    }

    /// <summary>
    /// Identifies the root and intermediate certificates in a list of secrets.
    /// </summary>
    /// <param name="secretList">A list of certificates as KeyVaultSecret items.</param>
    /// <returns>The root and intermediate certificates.</returns>
    /// <exception cref="CryptographicException">Thrown if a secret value cannot be converted to an X509Certificate2.</exception>"
    public List<X509Certificate2>? GetRootsAndIntermediates(List<KeyVaultSecret> secretList)
    {
        try
        {
            IEnumerable<KeyVaultSecret>? rootAndIntermediateSecrets = secretList?
                .Where(s => s.Properties.Tags.ContainsKey("CertificateType")
                && (s.Properties.Tags["CertificateType"] == "Intermediate" || s.Properties.Tags["CertificateType"] == "Root"));

            return rootAndIntermediateSecrets?
                .Select(s => s.Value)
                .Select(Convert.FromBase64String)
                .Select(c => new X509Certificate2(c, (string)null, X509KeyStorageFlags.EphemeralKeySet))
                .ToList();
        }
        catch (CryptographicException ex)
        {
            Telemetry.Failed("Could not decode secret into X509Certificate2 object", SecretDetails.Concat([new KVP("Message", ex.Message)]));
            throw;
        }
    }

    /// <summary>
    /// Identifies the root and intermediate certificates in a list of secrets.
    /// </summary>
    /// <param name="secretList">A list of certificates as KeyVaultSecret items.</param>
    /// <returns>The root and intermediate certificates.</returns>
    /// <exception cref="CryptographicException">Thrown if a secret value cannot be converted to an X509Certificate2.</exception>"
    /// <exception cref="RequestFailedException">Thrown if certificates could not be downloaded from key vault.</exception>
    public async Task<List<X509Certificate2>?> GetRootsAndIntermediatesAsync()
    {
        try
        {
            List<KeyVaultSecret> secretList = await GetAllSecretsAsync(VaultClient);
            Telemetry.Info("Found secrets in vault", metrics: [new MVP("SecretsFound", secretList.Count)]);
            return GetRootsAndIntermediates(secretList);
        }
        catch (RequestFailedException ex)
        {
            Telemetry.Failed("Failed to get secrets from key vault", [
                VaultDetails,
                    new KVP("HttpStatusCode", ex.Status.ToString()),
                    new KVP("Message", ex.Message)]);
            throw;
        }
    }

    /// <summary>
    /// Gets all the secrets in the key vault.
    /// </summary>
    /// <param name="client">The SecretClient to use.</param>
    /// <returns>A task containing all of the available secrets in the vault if successfull.</returns>
    /// <exception cref="RequestFailedException">Thrown if the request to get the properties of the secrets fails or getting a secret from key vault fails.</exception>"
    public static async Task<List<KeyVaultSecret>> GetAllSecretsAsync(SecretClient client)
    {
        List<KeyVaultSecret> secrets = [];
        await foreach (SecretProperties secretProperties in client.GetPropertiesOfSecretsAsync())
        {
            KeyVaultSecret secret = await client.GetSecretAsync(secretProperties.Name);
            secrets.Add(secret);
        }
        return secrets;
    }


    private static KVP[] GetSecretDetails(KeyVaultSecret secret) => (KVP[])new[]
        {
            new KVP(nameof(secret.Id), secret.Id.AbsoluteUri),
            new KVP(nameof(secret.Name), secret.Name),
            new KVP(nameof(secret.Properties.ContentType), secret.Properties.ContentType),
            new KVP(nameof(secret.Properties.CreatedOn), secret.Properties.CreatedOn.ToString() ?? "unknown"),
        }.Concat(secret.Properties.Tags.Select(kvp => new KVP($"Tag:{kvp.Key}", kvp.Value)));

    private static KVP[] GetCertDetails(X509Certificate2 cert) => [
        new KVP("SubjectName", cert.SubjectName.Name),
        new KVP("Thumbprint", cert.Thumbprint),
        new KVP("SerialNumber", cert.SerialNumber),
        new KVP("HasPrivetKey", cert.HasPrivateKey.ToString()),
        new KVP("Issuer Name", cert.IssuerName?.ToString() ?? "unknown")
    ];

    private static Regex NotLetterNumberDash() => new("[^A-Za-z0-9-]");
}




/// This should take the service bus trigger and process the message "myQueueItem" -- message should have id of one cert that needs rotating
/// The actual rotation code id missing - Noah thinks it may have not been pushed to Main yet



