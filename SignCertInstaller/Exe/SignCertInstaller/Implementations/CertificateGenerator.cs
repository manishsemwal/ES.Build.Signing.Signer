// <copyright file="CertificateGenerator.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.SignCertInstaller.Implementations;

using System;
using System.Collections.Generic;
using System.Linq;
using ES.Build.Certificates.Interfaces;
using ES.Build.Certificates;
using ES.Build.Signing.Data.DataModels;
using ES.Build.Signing.Data;

using X509StoreLocation = System.Security.Cryptography.X509Certificates.StoreLocation;
using X509StoreName = System.Security.Cryptography.X509Certificates.StoreName;
using ES.Build.Signing.SignCertInstaller.Library.Types;

/// <summary>
/// Class for generating and preparing certificates for SCI based on provided <see cref="CertificateInfo"/>.
/// </summary>
public class CertificateGenerator
{
    private CertificateInfoProvider CertInfoProvider { get; }
    private ICertificateFileAndStoreWrapper CertStoreWrapper { get; }
    private string FriendlyNameSuffix { get; set; }
    private ITelemetryContext TelemetryContext { get; }

    /// <summary>
    /// Constructs a new <see cref="CertificateGenerator"/>
    /// </summary>
    /// <param name="scenario">A <see cref="SelfSignedToCertStore"/> scenario containing certificate generation and installation information</param>
    /// <param name="store">An <see cref="ICertificateFileAndStoreWrapper"/> to handle certificate store operations</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1062:Validate arguments of public methods", Justification = "<Pass-through constructor. Validation done in main constructor>")]
    public CertificateGenerator(SelfSignedToCertStore scenario, ICertificateFileAndStoreWrapper? store = null, ITelemetryContext? telemetryContext = null) :
        this(scenario?.CertificatesInfoDir, scenario?.FriendlyNameSuffix, store, telemetryContext) { }

    /// <summary>
    /// Constructs a new <see cref="CertificateGenerator"/>
    /// </summary>
    /// <param name="certificatesInfoDir">The directory containing <see cref="CertificateInfo"/> XMLs</param>
    /// <param name="friendlyNameSuffix">String to append to certificate friendly names</param>
    /// <param name="store">An <see cref="ICertificateFileAndStoreWrapper"/> to handle certificate store operations</param>
    public CertificateGenerator(
        string certificatesInfoDir,
        string friendlyNameSuffix = "SelfSigned",
        ICertificateFileAndStoreWrapper? store = null,
        ITelemetryContext? telemetryContext = null)
    {
        ArgumentNullException.ThrowIfNullOrWhiteSpace(certificatesInfoDir, nameof(certificatesInfoDir));

        TelemetryContext = telemetryContext ?? Telemetry.TelemetryContext.Instance;
        CertStoreWrapper = store ?? new CertificateFileAndStoreWrapper();
        FriendlyNameSuffix = friendlyNameSuffix;
        EkuValueProvider ekuProvider = new(ResourceConstants.EkuValuesFilePath);
        CertInfoProvider = new(ekuProvider, certificatesInfoDir);
    }

    [System.Diagnostics.CodeAnalysis.SuppressMessage("Reliability", "CA2000:Dispose objects before losing scope", Justification = "<Official .NET guidance says to suppress when the IDisposable is wrapped by returned object>")]
    public List<CertData> GenerateCertificates(string storeName)
    {
        using var w = TelemetryContext.WatchMethod();

        Pkcs12LoaderLimits limits = new()
        {
            // Preserves the certificate alias, also known as the friendly name.
            PreserveCertificateAlias = true
        };

        List<CertificateInfo> certInfos = CertInfoProvider.GetAllCertificateInfos();
        certInfos.ForEach(c =>
        {
            // If the template name is not specified, we will add one.
            if (string.IsNullOrWhiteSpace(c.TemplateName))
            {
                c.TemplateName = c.Name;
            }
        });

        ICertificateRequestSubmission[] subs = CertificateRequestHelper.GenerateCertificateSubmissions(
            [.. certInfos],
            $"Certificate Generated for\n" +
                $"{Environment.UserName} on machine {Environment.MachineName}");

        // The list of certificates to install
        List<CertData> certData = [];

        // The key will be the "real" root subject name we are mocking.
        // The mock root cert will have user name appended to subject.
        Dictionary<string, X509Certificate2> issuerRoots = [];
        X509Certificate2[] storeRoots =
            [.. CertStoreWrapper.GetCertificateCollectionFromStore(storeName, X509StoreLocation.CurrentUser)];

        foreach (ICertificateRequestSubmission sub in subs)
        {
            bool isEcc = CertificateRequestHelper.IsEcc(sub.Request.PublicKey);

            if (!issuerRoots.TryGetValue(sub.SourceCertInfo?.RootSubjectName, out X509Certificate2? root))
            {
                TelemetryContext.Verbose($"Cache-miss for test-root with subject name {sub.SourceCertInfo.RootSubjectName}, " +
                    $"searching for suitable issuer in root store...");

                // If the root certificate has not already been created,
                // we will need to see if there is a suitable one installed,
                // or create/install a new one.
                root = storeRoots
                    .FirstOrDefault(r =>
                        CertificateRequestHelper.IsEcc(r.PublicKey) == isEcc &&
                        r.NotAfter > DateTime.Now &&
                        r.HasPrivateKey &&
                        r.Subject.Contains(
                            sub.SourceCertInfo.RootSubjectName,
                            StringComparison.OrdinalIgnoreCase));
                
                if (root is null)
                {
                    TelemetryContext.Verbose($"Suitable test-root not found in root store, " +
                        $"Creating new root certificate for {sub.SourceCertInfo.RootSubjectName}...");

                    string rootSubject = $"CN={sub.SourceCertInfo.RootSubjectName} ({Environment.UserName})";

                    using X509Certificate2 ephemeralRoot = isEcc ?
                        CertificateRequestHelper.CreateECDsaTestCertificate(
                            rootSubject,
                            null,
                            HashAlgorithmName.SHA384) :
                        CertificateRequestHelper.CreateRsaTestCertificate(
                            rootSubject,
                            null,
                            HashAlgorithmName.SHA384,
                            4096);

                    root = X509CertificateLoader.LoadPkcs12(
                        ephemeralRoot.Export(X509ContentType.Pfx),
                        string.Empty,
                        X509KeyStorageFlags.Exportable |
                        X509KeyStorageFlags.PersistKeySet |
                        X509KeyStorageFlags.UserKeySet,
                        limits);

                    root.FriendlyName = root.Subject;

                    // Add the new root certificate to the list of certificates to install
                    // Need to also add to user store so that the private key is accessible
                    issuerRoots.Add(sub.SourceCertInfo.RootSubjectName, root);
                    certData.AddRange([
                        new CertData(root)
                        {
                            Tags = new Dictionary<string, string>
                            {
                                { CertData.ExportableTag, "True" },
                                { CertData.CertificateTypeTag, CertificateType.Root.ToString() },
                            }
                        },
                        new CertData(root)
                        {
                            Tags = new Dictionary<string, string>
                            {
                                { CertData.ExportableTag, "True" },
                                { CertData.CertificateTypeTag, CertificateType.Leaf.ToString() },
                            },
                        }
                    ]);
                }
            }

            // Generate a serial number for the new certificate
            byte[] serialNumber = new byte[8];
            RandomNumberGenerator.Fill(serialNumber);

            // Sign the public key with the root certificate
            using X509Certificate2 signedPubCert = sub.Request.Create(
                root,
                root.NotBefore,
                root.NotAfter,
                serialNumber);

            // Merges the signed public certificate with the private key to create a new certificate
            using X509Certificate2 privCert = sub.Merge(signedPubCert);

            X509Certificate2 exportableCert = X509CertificateLoader.LoadPkcs12(
                privCert.Export(X509ContentType.Pfx),
                string.Empty,
                X509KeyStorageFlags.Exportable | X509KeyStorageFlags.PersistKeySet | X509KeyStorageFlags.UserKeySet,
                limits);
            exportableCert.FriendlyName = $"{sub.SourceCertInfo.Name}-{FriendlyNameSuffix}";

            TelemetryContext.Verbose($"Certificate {exportableCert.FriendlyName} created.");

            // Add the new leaf certificate to the list of certificates to install
            certData.Add(new CertData(exportableCert)
            {
                Name = sub.SourceCertInfo.Name,
                Tags = new Dictionary<string, string>
                {
                    { CertData.ExportableTag, "True" },
                    { CertData.CertificateTypeTag, CertificateType.Leaf.ToString() },
                },
            });
        }

        return certData;
    }
}
