// <copyright file="CertificateInstaller.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

// Ignore Spelling: admin

namespace ES.Build.Signing.SignCertInstaller.Implementations;

using System.Globalization;
using ES.Build.Signing.Extensions;
using ES.Build.Signing.SignCertInstaller.Library.Shared;
using ES.Build.Signing.SignCertInstaller.Library.Types;

/// <summary>
/// Class for installing certificates
/// </summary>
internal sealed class CertificateInstaller : ICertificateInstaller
{
    private ICertificateFactory CertFactory { get; }
    private IAdminCheck AdminCheck { get; }
    private ITelemetryContext TelemetryContext { get; }
    private ISCILogger Log { get; }

    /// <summary>
    /// The application settings for the current run.
    /// </summary>
    public AppSettings AppSettings { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="CertificateInstaller"/> class.
    /// </summary>
    public CertificateInstaller(
        AppSettings? appSettings = null,
        IAdminCheck? adminCheck = null,
        ICertificateFactory? certFactory = null,
        ISCILogger? logger = null,
        ITelemetryContext? telemetryContext = null)
    {
        AppSettings = appSettings ?? AppSettings.Instance;
        CertFactory = certFactory ?? new CertificateFactory();
        AdminCheck = adminCheck ?? Implementations.AdminCheck.Instance;
        TelemetryContext = telemetryContext ?? Telemetry.TelemetryContext.Instance;
        Log = logger ?? SCILogger.Instance;
    }

    /// <summary>
    /// Installs the certificates in <paramref name="toInstall"/> to the store specified in <paramref name="storeName"/> based on the specified match <paramref name="criteria"/>.
    /// If <code>ReinstallCerts</code> is set in AppSetting, all certs that match the criteria in the local store are deleted and reinstalled;
    /// otherwise only certs missing from the local store are installed.
    /// If matching by SubjectName, any local certs that match the subject name of the cert to install but do not match the thumbprint will be marked 'stale' and deleted.
    /// If matching by Thumbprint, only expired certs or certs with invalid private keys will be marked stale.
    /// </summary>
    /// <param name="toInstall">The certificates to install</param>
    /// <param name="exportable">true if exportable</param>
    /// <param name="storeName">The name of the local store to install to</param>
    /// <param name="storeLocation">The location of the local store</param>
    /// <param name="criteria">The criteria to match certificates on</param>
    /// <returns>A return code indicating success or type of failure</returns>
    public ReturnResult InstallCertificateCollection(Dictionary<string, X509Certificate2> toInstall, bool exportable, string storeName, StoreLocation storeLocation, CertMatchCriteria criteria = CertMatchCriteria.Thumbprint)
    {
        using var w = TelemetryContext.WatchMethod(
        [
            new KVP(nameof(exportable), exportable.ToString(CultureInfo.InvariantCulture)),
            new KVP(nameof(StoreName), storeName),
            new KVP(nameof(StoreLocation), storeLocation.ToString()),
            new KVP(nameof(CertMatchCriteria), criteria.ToString()),
            new KVP("CertificatesToInstall", toInstall?.Count.ToString(CultureInfo.InvariantCulture)),
            new KVP(nameof(AppSettings.Action), AppSettings.Action.ToString())
        ]);

        // nothing to install
        if (toInstall.IsNullOrEmpty())
        {
            return new(ReturnCode.Success);
        }
        ArgumentException.ThrowIfNullOrWhiteSpace(storeName, nameof(storeName));

        try
        {
            ReturnResult result = new(ReturnCode.Success);

            Log.Verbose(AppSettings.Action switch
            {
                CertAction.Install => "➡️ Installing certs from key vault...",
                CertAction.Reinstall => "🔁 Replacing all matching leaf node certs with certs from key vault...",
                CertAction.Clean => "🧹 Removing all leaf node certs from machine that match those in key vault...",
                CertAction.DeepClean => "🧹 Removing all certs from machine that match those in key vault, including roots and intermediates...",
                _ => throw new ArgumentException(nameof(AppSettings.Action)),
            });

            Func<X509Certificate2Collection, X509Certificate2, X509Certificate2Collection>? storeContainsCertificate = CertificateMatchingHelper.CreateMatchingFunction(criteria);

            IX509Wrapper wrapper = CertFactory.CreateX509Wrapper(TelemetryContext);

            X509Certificate2Collection certsFailedToInstall = wrapper.InstallCertificatesRange(
                new X509Certificate2Collection(toInstall.Select(kvp => kvp.Value).ToArray()),
                exportable,
                storeName,
                storeLocation,
                3,
                storeContainsCertificate: storeContainsCertificate,
                action: AppSettings.Action,
                whatIf: AppSettings.WhatIf
            );

            string[] certsFailedToInstallThumbprints = certsFailedToInstall.Cast<X509Certificate2>()
                .Select(x => x.Thumbprint)
                .ToArray();

            Dictionary<string, X509Certificate2> certsSuccessful = toInstall
                .Where(kvp => !certsFailedToInstallThumbprints.Contains(kvp.Value.Thumbprint))
                .ToDictionary(kvp => kvp.Key, kvp => kvp.Value);

            switch (AppSettings.Action)
            {
                case CertAction.Install:
                    result
                        .AddCertificatesInstalled(certsSuccessful);
                    break;

                case CertAction.Reinstall:
                    result
                        .AddCertificatesRemoved(certsSuccessful)
                        .AddCertificatesInstalled(certsSuccessful);
                    break;

                case CertAction.Clean:
                case CertAction.DeepClean:
                    result
                        .AddCertificatesRemoved(certsSuccessful);
                    break;
            }

            // if we fail to install certs after retries, we will fail here
            if (certsFailedToInstall.Count > 0)
            {
                Dictionary<string, X509Certificate2> certsFailedToInstallMapped = certsFailedToInstall.Cast<X509Certificate2>()
                    .ToDictionary(c => toInstall.First(sc => sc.Value.Thumbprint == c.Thumbprint).Key, c => c);

                result.ReturnCode = ReturnCode.CertStoreInstallFailure;
                result.AddCertificatesFailed(certsFailedToInstallMapped);

                string failedThumbprints = JsonConvert.SerializeObject(certsFailedToInstall.Cast<X509Certificate2>().Select(c => c.Thumbprint));
                Log.Error($"🛑 {failedThumbprints} failed to install.");
                TelemetryContext.Failed($"Failed to perform certificate actions",
                [
                    new KVP(nameof(StoreLocation), storeLocation.ToString()),
                    new KVP(nameof(StoreName), storeName),
                    new KVP("CertsFailedThumbprints", failedThumbprints)
                ],
                [
                    new MVP("CertsFailedCount", certsFailedToInstall.Count),
                ]);

                return result;
            }
            return result;
        }
        catch (CryptographicException ex)
        {
            bool isAdmin = AdminCheck.RunningAsAdmin();
            // A cryptographic exception while installing to the LocalMachine store means the user is not an admin
            if (storeLocation == StoreLocation.LocalMachine && !isAdmin)
            {
                TelemetryContext.Warning("Current user is not running as admin. Cannot access local cert store", ex,
                [
                    new KVP(nameof(StoreLocation), storeLocation.ToString()),
                    new KVP(nameof(StoreName), storeName),
                    new KVP("IsAdmin", isAdmin.ToString(CultureInfo.InvariantCulture)),
                ]);

                Log.Verbose("⚠️ Current user is not running as admin. Cannot access localmachine root cert store.");
                ReturnResult result = new(ReturnCode.RootCertificateNeedElevation);
                result.AddCertificatesFailed(toInstall);
                return result;
            }
            else
            {
                string action = AppSettings.Action is CertAction.Clean or CertAction.DeepClean ? "removing" : "installing";
                TelemetryContext.Failed($"Failed to {action} certificates", ex);

                // Rethrow the exception if it was unrelated to root certificates
                throw;
            }
        }
    }

    /// <summary>
    /// Install the given certificates to the given store
    /// </summary>
    /// <param name="certInfos">The certificates to install</param>
    /// <param name="storeName">The name of the local store to install to</param>
    /// <param name="storeLocation">The location of the local store</param>
    /// <param name="criteria">The criteria to match certificates on</param>
    /// <returns>A return code indicating success or type of failure</returns>
    public ReturnResult InstallCertificateSecrets(CertData[] certInfos, string storeName, StoreLocation storeLocation, CertMatchCriteria criteria = CertMatchCriteria.Thumbprint)
    {
        if (certInfos.IsNullOrEmpty())
        {
            return new ReturnResult(ReturnCode.Success);
        }
        ArgumentException.ThrowIfNullOrWhiteSpace(storeName, nameof(storeName));

        Dictionary<string, X509Certificate2> toInstallExportable = certInfos
            .Where(s => s.IsExportable is true)
            .ToDictionary(s => s.Name ?? "Unknown", s => s.Certificate);

        Dictionary<string, X509Certificate2> toInstallNonExportable = certInfos
            .Where(s => s.IsExportable is false)
            .ToDictionary(s => s.Name ?? "Unknown", s => s.Certificate);

        ReturnResult exportableResult = InstallCertificateCollection(toInstallExportable, true, storeName, storeLocation, criteria);
        ReturnResult nonExportableResult = InstallCertificateCollection(toInstallNonExportable, false, storeName, storeLocation, criteria);

        return new ReturnResult(exportableResult, nonExportableResult);
    }

    /// <summary>
    /// Converts a secret, with additional KeyVaultSecret checks on behavior
    /// </summary>
    /// <param name="secret">The key vault secret to convert</param>
    /// <returns>The converted CertInfo, which includes the <see cref="X509Certificate2"/></returns>
    public CertData ConvertFromSecret(KeyVaultSecret secret)
    {
        ArgumentNullException.ThrowIfNull(secret, nameof(secret));

        IX509Wrapper wrapper = CertFactory.CreateX509Wrapper(TelemetryContext);
        X509Certificate2 certificate = wrapper.ConvertFromSecret(secret);

        if (certificate.Handle == IntPtr.Zero)
        {
            throw new InvalidOperationException($"Unable to convert secret {secret.Name} to a certificate ... Handle is null.");
        }

        CertData certInfo = new(certificate, secret);

        return certInfo;
    }

    /// <summary>
    /// Gets the certificate from the file system and populates the CertInfo object
    /// </summary>
    /// <param name="certInfo">The certificate info object to populate</param>
    /// <param name="secretSpecification">The information about the secret which should have the file path</param>
    /// <returns>The original <see cref="CertData"/> with the populated <see cref="X509Certificate2"/> object</returns>
    /// <exception cref="FileNotFoundException">Thrown if the secret specification's file path is not to a valid certificate</exception>
    /// <exception cref="InvalidOperationException">Thrown if the certificate can't be opened</exception>
    /// <exception cref="ArgumentNullException">Thrown if the preconditions are null</exception>   
    public CertData PopulateCertificateFromFileSystem(CertData certInfo, FileWriteSecretSpecification secretSpecification)
    {
        ArgumentNullException.ThrowIfNull(certInfo, nameof(certInfo));
        ArgumentNullException.ThrowIfNull(secretSpecification, nameof(secretSpecification));

        string certificateFilePath = Path.Combine(Environment.ExpandEnvironmentVariables(secretSpecification.RestorePath), secretSpecification.FileName);
        if (!File.Exists(certificateFilePath))
        {
            throw new FileNotFoundException($"Certificate file '{certificateFilePath}' not found... Unable to install certificate from package.");
        }

        X509Certificate2? certificateWithoutPassword = null;

        string fileExtension = Path.GetExtension(certificateFilePath);
        if (fileExtension.Equals(".pfx", StringComparison.OrdinalIgnoreCase))
        {
            Pkcs12LoaderLimits limits = new()
            {
                // Preserves the certificate alias, also known as the friendly name.
                PreserveCertificateAlias = true
            };

            // Get password with seed derived from CertInfo data and use on the certificate
            string password = InstallScenarioPassword.GetPassword(secretSpecification.Password);
            using X509Certificate2 certificateWithPassword = X509CertificateLoader.LoadPkcs12FromFile(certificateFilePath, password, X509KeyStorageFlags.Exportable | X509KeyStorageFlags.PersistKeySet, limits);

            // Export the certificate with the private key
            byte[] exportedData = certificateWithPassword.Export(X509ContentType.Pfx, string.Empty);

            // Import the exported data into a new certificate object without a password
            certificateWithoutPassword = X509CertificateLoader.LoadPkcs12(exportedData, string.Empty, X509KeyStorageFlags.Exportable | X509KeyStorageFlags.PersistKeySet, limits);
        }
        else if (fileExtension.Equals(".cer", StringComparison.OrdinalIgnoreCase))
        {
            certificateWithoutPassword = X509CertificateLoader.LoadCertificateFromFile(certificateFilePath);
        }

        if (certificateWithoutPassword is not null)
        {
            certInfo.Certificate = certificateWithoutPassword;
        }
        else
        {
            throw new InvalidOperationException($"unable to install certificate because exporting the certificate from file failed {certificateFilePath}... {nameof(certificateWithoutPassword)} was null.");
        }

        return certInfo;
    }

    /// <summary>
    /// Gets the root and intermediates for a set of leaf certificates
    /// </summary>
    /// <param name="certInfos">The leaf certificates to inspect</param>
    /// <returns>A tuple with the roots and intermediate certificates populated</returns>
    public (CertData[] roots, CertData[] intermediates) GetRootsAndIntermediates(CertData[] certInfos)
    {
        ArgumentNullException.ThrowIfNull(certInfos, nameof(certInfos));
        ArgumentOutOfRangeException.ThrowIfZero(certInfos.Length, nameof(certInfos));

        IX509Wrapper wrapper = CertFactory.CreateX509Wrapper(TelemetryContext);

        X509Certificate2Collection chainCerts = wrapper.BuildAndGetUniqueChainCertificates(new X509Certificate2Collection(certInfos.Select(c => c.Certificate).ToArray()));
        X509Certificate2Collection roots = wrapper.FilterToRootCertificates(chainCerts);
        X509Certificate2Collection intermediates = wrapper.FilterToIntermediateCertificates(chainCerts);

        CertData[] rootsInfos = roots.Cast<X509Certificate2>().Select(certificate =>
        {
            return new CertData(certificate)
            {
                Tags = new() { ["CertificateType"] = CertificateType.Root.ToString() },
                VaultUri = certInfos.First().VaultUri
            };
        }).ToArray();

        CertData[] intermediateInfos = intermediates.Cast<X509Certificate2>().Select(certificate =>
        {
            return new CertData(certificate)
            {
                Tags = new() { ["CertificateType"] = CertificateType.Intermediate.ToString() },
                VaultUri = certInfos.First().VaultUri
            };
        }).ToArray();

        return (rootsInfos, intermediateInfos);
    }
}