// <copyright file="ThumbprintProvider.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

// Ignore Spelling: Thumbprint

namespace ES.Build.Signing.Library;

using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using ES.Build.Signing.SignCertInstaller.Library.Types;

/// <summary>
/// Provides thumbprint from store.
/// </summary>
public sealed class ThumbprintProvider(ICertificateFileAndStoreWrapper certWrapper) : IThumbprintProvider
{
    private ICertificateFileAndStoreWrapper CertificateFileAndStoreWrapper { get; } = certWrapper;

    /// <summary>
    /// Used to store the thumbprint cache
    /// </summary>
    private readonly ConcurrentDictionary<string, string> ThumbprintCache = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Used to store the thumbprint cache
    /// </summary>
    private readonly ConcurrentDictionary<string, string?> StoreNameCache = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// The name of the certificate store to use as a backup if the primary store does not contain the certificate.
    /// </summary>
    private const string BackupStoreName = CertStoreNames.My;

    /// <summary>
    /// Clears the in memory [ThumbprintCache] cache
    /// </summary>
    internal void ClearThumbprintCache()
    {
        ThumbprintCache.Clear();
        StoreNameCache.Clear();
    }

    /// <summary>
    /// Gets the thumbprint from SignCertInstaller [LastUpdateToken] or from the local certificate store
    /// and caches for future lookups by subsequent signer calls.
    /// </summary>
    /// <param name="certificateInfo">The certificate info</param>
    /// <returns>The thumbprint</returns>
    public string? GetTestCertThumbprint(CertificateInfo certificateInfo) => GetTestCertThumbprint(certificateInfo, null);

    /// <summary>
    /// Gets the thumbprint from SignCertInstaller [LastUpdateToken] or from the local certificate store
    /// and caches for future lookups by subsequent signer calls.
    /// </summary>
    /// <param name="certificateInfo">The certificate info</param>
    /// <param name="storeName">The store name</param>
    /// <returns>The thumbprint</returns>
    public string? GetTestCertThumbprint(CertificateInfo certificateInfo, string? storeName)
    {
        ValidateCertificateInfoFilePath(certificateInfo);

        string? cachedThumbprint = GetTestCertThumbprintFromCache(certificateInfo, out string? cachedStoreName);
        return
            cachedThumbprint is not null && cachedStoreName is not null ? cachedThumbprint
            : storeName is null ? GetTestCertThumbprintFromCertStore(certificateInfo)
            : GetTestCertThumbprintFromCertStore(certificateInfo, storeName);
    }

    /// <summary>
    /// Gets the thumbprint from SignCertInstaller [LastUpdateToken] or from the local certificate store
    /// </summary>
    /// <param name="certificateInfo">The certificate info</param>
    /// <param name="storeCerts">The certificates from the test cert store if opened</param>
    /// <param name="backupCerts">The certificates from the backup cert store if opened</param>
    /// <param name="storeName">The name of the store the current certificate was found in, if not from cache</param>
    /// <param name="expectedStoreName">The name of the store to look in</param>
    /// <returns>The thumbprint of the target certificate if found</returns>
    /// <exception cref="ArgumentException">The certifiacte info lacks a subject or EKUs</exception>
    /// <exception cref="CertificateException">The certificate could not be found in either store</exception>
    public string GetTestCertThumbprint(CertificateInfo certificateInfo, X509Certificate2Collection? storeCerts, X509Certificate2Collection? backupCerts, out string? storeName, string? expectedStoreName = null)
    {
        Variables.TestCertificatesStoreName ??= CertStoreNames.Test;

        // Get the cert thumbprint
        if (certificateInfo.Subject is null || certificateInfo.Ekus is null)
        {
            throw new ArgumentException("Cannot find thumbprint from certificate store. Subject and Ekus cannot be null.");
        }

        // Try the cache first
        return GetTestCertThumbprintFromCache(certificateInfo, out storeName)
            ?? GetTestCertThumbprintFromCertStore(certificateInfo, storeCerts, backupCerts, out storeName, expectedStoreName);
    }

    /// <summary>
    /// Gets the test certificate thumbprint from in memory or disk cache
    /// </summary>
    /// <param name="certificateInfo">The certificate info</param>
    /// <returns>The thumbprint of the certificate and the name of the certiifate store it was installed to</returns>
    /// <exception cref="ArgumentException">Certificate info FilePath or Name is invalid</exception>
    public string? GetTestCertThumbprintFromCache(CertificateInfo certificateInfo, out string? storeName)
    {
        storeName = null;
        ValidateCertificateInfoFilePath(certificateInfo);

        // Try to get the thumbprint from the memory cache first, then disk cache.
        string certificateInfoName = certificateInfo.Name!;

        // Attempt to get thumbprint from in memory cache
        if (ThumbprintCache.TryGetValue(certificateInfoName, out string? thumbprint) && StoreNameCache.TryGetValue(certificateInfoName, out storeName))
        {
            return thumbprint;
        }

        // Attempt to get thumbprint from sharded token disk cache and add to in memory cache
        if (!string.IsNullOrWhiteSpace(Variables.ThumbprintsFolderPath) && Directory.Exists(Variables.ThumbprintsFolderPath))
        {
            Directory.CreateDirectory(Variables.ThumbprintsFolderPath);
            string searchFilter = $"{certificateInfoName}-*";
            FileInfo? lastUpdateThumbprintCacheFile = Directory.GetFiles(Variables.ThumbprintsFolderPath, searchFilter, SearchOption.TopDirectoryOnly)
                .Select(f => new FileInfo(f))
                .OrderByDescending(f => f.LastWriteTime)
                .FirstOrDefault();
            string? lastUpdateThumbprintCacheFileName = lastUpdateThumbprintCacheFile?.Name;
            if (!string.IsNullOrWhiteSpace(lastUpdateThumbprintCacheFileName))
            {
                string[] atoms = lastUpdateThumbprintCacheFileName.Split('-');
                thumbprint = atoms.LastOrDefault();
                storeName = atoms.Length > 2 ? atoms[atoms.Length - 2] : null;
                if (!string.IsNullOrWhiteSpace(thumbprint))
                {
                    _= ThumbprintCache.TryAdd(certificateInfoName, thumbprint);
                }

                if (!string.IsNullOrWhiteSpace(storeName))
                {
                    _= StoreNameCache.TryAdd(certificateInfoName, storeName);
                }
            }
        }

        return thumbprint;
    }

    /// <summary>
    /// Gets the test certificate thumbprint from the specified X509Certificate2Collection
    /// </summary>
    /// <param name="certificateInfo">The certificate info</param>
    /// <param name="storeCerts">A  collection of certificates to look through.</param>
    /// <returns>The thumbprint or null if not found</returns>
    /// <exception cref="ArgumentException">Certificate info FilePath or Name is invalid</exception>
    public string? GetTestCertThumbprintFromCollection(CertificateInfo certificateInfo, X509Certificate2Collection? storeCerts)
    {
        ValidateCertificateInfoFilePath(certificateInfo);

        //Find certs matching subject name.Last argument to find returns only valid certs when set to true.
        X509Certificate2Collection? matchingSubjectCerts = storeCerts?.Find(
            X509FindType.FindBySubjectDistinguishedName,
            certificateInfo.Subject?.ToString() ?? string.Empty,
            certificateInfo.IsValid);
        if (matchingSubjectCerts is null || matchingSubjectCerts.Count == 0)
        {
            return null;
        }

        HashSet<string?>? ekus = certificateInfo.Ekus?.Select(eku => eku?.Value)?.ToHashSet();
        List<X509Certificate2> matchingEkuCerts = [];

        int min = int.MaxValue;

        //Find certs with least excess Ekus.
        // For Example
        // SN=A, EKUs=Cs,Store,Appx,WP
        // SN=A, EKUs=Cs,Store,Appx.WP,Arm
        // SN=B, EKUs=Cs,Hal,OEM,Crit
        // SN=B, EKUs=Cs,Hal,OEM,Crit,Alpha,Vsix,Arm
        // Lets say the EKU requirement is SN=B and EKUs=Cs, you first find 3&4 with the SN=B, then 3 most closely matches because it has the "least" excess EKUs.
        for (int i = 0; i < matchingSubjectCerts.Count; i++)
        {
            HashSet<string?> storeCertEkus = matchingSubjectCerts[i].Extensions
                                .Cast<X509Extension>()
                                .Where(e => e.Oid?.FriendlyName == "Enhanced Key Usage")
                                .Cast<X509EnhancedKeyUsageExtension>()
                                .Select(ekue => ekue.EnhancedKeyUsages)
                                .Cast<OidCollection>()
                                .SelectMany(oid => oid.Cast<Oid>().Select(oid => oid.Value))
                                .ToHashSet();

            // Add certs from store with EKUs matching argument ekus and skip any we don't recognize.
            if (ekus is not null && ekus.All(s => storeCertEkus.Contains(s)) is true)
            {
                if (storeCertEkus.Count < min)
                {
                    matchingEkuCerts.Clear();
                    matchingEkuCerts.Add(matchingSubjectCerts[i]);
                }
                else if (storeCertEkus.Count == min)
                {
                    matchingEkuCerts.Add(matchingSubjectCerts[i]);
                }
                min = Math.Min(min, storeCertEkus.Count);
            }
        }

        // Sort store certs by most valid not after date.
        List<X509Certificate2>? orderedMatchingCerts = matchingEkuCerts?.OrderByDescending(cert => cert.NotAfter).ToList();

        string? certStoreThumbprint =
            // If the certificate name is provided, try to find a certificate with a matching friendly name.
            orderedMatchingCerts?.FirstOrDefault(cert => certificateInfo.Name is not null
                && cert.FriendlyName.StartsWith($"{certificateInfo.Name}-", StringComparison.OrdinalIgnoreCase))?.Thumbprint
            // Otherwise, return the thumbprint of the first certificate in the list.
            ?? orderedMatchingCerts?.FirstOrDefault()?.Thumbprint;

        if (certificateInfo.Name is not null && !string.IsNullOrWhiteSpace(certStoreThumbprint))
        {
            Log.UpsertToSummaryWithAppend(new KVP("ThumbprintFromCertStore", $"{certificateInfo.Name}-{certStoreThumbprint}"));
            ThumbprintCache.TryAdd(certificateInfo.Name, certStoreThumbprint);
        }

        return certStoreThumbprint;
    }

    /// <summary>
    /// Gets the test certificate thumbprint from either the default or backup cert store
    /// </summary>
    /// <param name="certificateInfo">The certificate info</param>
    /// <returns>The thumbprint or null if not found</returns>
    /// <exception cref="ArgumentException">Certificate info FilePath or Name is invalid</exception>
    public string? GetTestCertThumbprintFromCertStore(CertificateInfo certificateInfo)
    {
        string storeName = Variables.TestCertificatesStoreName ?? CertStoreNames.Test;
        return GetTestCertThumbprintFromCertStore(certificateInfo, storeName)
            ?? GetTestCertThumbprintFromCertStore(certificateInfo, BackupStoreName);
    }

    /// <summary>
    /// Gets the test certificate thumbprint from the specified cert store if present
    /// </summary>
    /// <param name="certificateInfo">The certificate info</param>
    /// <param name="storeName">The store name</param>
    /// <returns>The thumbprint or null if not found</returns>
    /// <exception cref="ArgumentException">Certificate info FilePath or Name is invalid</exception>
    public string? GetTestCertThumbprintFromCertStore (CertificateInfo certificateInfo, string? storeName)
    {
        storeName ??= Variables.TestCertificatesStoreName ?? CertStoreNames.Test;
        X509Certificate2Collection? storeCerts = CertificateFileAndStoreWrapper.GetCertificateCollectionFromStore(storeName, StoreLocation.CurrentUser);

        string? thumbprint = storeCerts?.Count > 0 ? GetTestCertThumbprintFromCollection(certificateInfo, storeCerts) : null;
        if (thumbprint is not null)
        {
            StoreNameCache.TryAdd(certificateInfo.Name!, storeName);
        }

        return thumbprint;
    }

    /// Gets the thumbprint from SignCertInstaller [LastUpdateToken] or from the local certificate store
    /// </summary>
    /// <param name="certificateInfo">The certificate info</param>
    /// <param name="storeCerts">The certificates from the test cert store if opened</param>
    /// <param name="backupCerts">The certificates from the backup cert store if opened</param>
    /// <param name="storeName">The name of the store the current certificate was found in, if not from cache</param>
    /// <param name="expectedStoreName">The name of the store to look in</param>
    /// <returns>The thumbprint of the target certificate if found</returns>
    /// <exception cref="ArgumentException">The certifiacte info lacks a subject or EKUs</exception>
    /// <exception cref="CertificateException">The certificate could not be found in either store</exception>
    public string GetTestCertThumbprintFromCertStore(CertificateInfo certificateInfo, X509Certificate2Collection? storeCerts, X509Certificate2Collection? backupCerts, out string storeName, string? expectedStoreName = null)
    {
        expectedStoreName ??= Variables.TestCertificatesStoreName ?? CertStoreNames.Test;
        Variables.TestCertificatesStoreName ??= expectedStoreName;

        // Get the cert thumbprint
        if (certificateInfo.Subject is null || certificateInfo.Ekus is null)
        {
            throw new ArgumentException("Cannot find thumbprint from certificate store. Subject and Ekus cannot be null.");
        }

        // Try the primary test store first
        storeName = expectedStoreName;
        storeCerts ??= CertificateFileAndStoreWrapper.GetCertificateCollectionFromStore(storeName!, StoreLocation.CurrentUser);
        string? thumbprint = GetTestCertThumbprintFromCollection(certificateInfo, storeCerts);

        // If the thumbprint is not found in the primary store, try the backup store
        if (string.IsNullOrEmpty(thumbprint) && storeName != BackupStoreName)
        {
            storeName = BackupStoreName;
            backupCerts ??= CertificateFileAndStoreWrapper.GetCertificateCollectionFromStore(storeName, StoreLocation.CurrentUser);
            thumbprint = GetTestCertThumbprintFromCollection(certificateInfo, backupCerts!);
        }

        _ = thumbprint ?? throw new CertificateException($"Certificate {Path.GetFileNameWithoutExtension(certificateInfo.FileName)} is missing from the {storeName} store.");

        StoreNameCache.TryAdd(certificateInfo.Name!, storeName);
        return thumbprint;
    }

    /// <summary>
    /// Writes the last update token thumbprint data to a disk cache
    /// Queries the SignCertInstaller LastUpdateToken data and extracts the scenario and thumbprint into small
    /// files into [Variables.ThumbprintsFolderPath] with the name of [CertificateInfoName]-[Thumbprint]
    /// </summary>
    /// <param name="certificateInfo">The certificate info</param>
    /// <exception cref="ArgumentException">certificate info is null or [Variables.LastUpdateTokenDirectory] is null</exception>
    public void WriteToLastUpdateTokenDiskCache(CertificateInfo certificateInfo)
    {
        ArgumentNullException.ThrowIfNull(certificateInfo);
        ArgumentNullException.ThrowIfNull(Variables.LastUpdateTokenDirectory);

        if (string.IsNullOrWhiteSpace(certificateInfo.Name))
        {
            throw new ArgumentException($"{nameof(WriteToLastUpdateTokenDiskCache)}: {nameof(certificateInfo)}.{nameof(certificateInfo.Name)} is null or empty");
        }

        Log.InfoTelemetry("Querying for SignCertInstaller LastUpdate token files");
        string lastUpdateTokenDirectory = Variables.LastUpdateTokenDirectory;
        if (!Directory.Exists(lastUpdateTokenDirectory))
        {
            Log.Info($"Unable to find any LastUpdate token files in '{lastUpdateTokenDirectory}' because directory does not exist");
            return;
        }

        // Create the sharded cache of the LastUpdateToken that SignCertInstaller should have created
        // Example: C:\Users\LeeroyJenkins\AppData\Roaming\Microsoft\signcertinstaller
        // Sort store certs and return cert with most valid not after date.
        FileInfo[] lastUpdateTokenFileInfosOrderedByDate = [.. Directory.GetFiles(lastUpdateTokenDirectory, "*.token", SearchOption.TopDirectoryOnly)
            .Select(f => new FileInfo(f))
            .OrderBy(f => f.LastWriteTime)];

        if (lastUpdateTokenFileInfosOrderedByDate.Length == 0)
        {
            return;
        }

        Log.InfoTelemetry("Found some SignCertInstaller LastUpdate token files, attempting to create a sharded disk cache for them");
        string? thumbprintsFolderPath = Variables.ThumbprintsFolderPath;
        if (string.IsNullOrWhiteSpace(thumbprintsFolderPath))
        {
            Log.Info($"Unable to write thumbprints to sharded token directory because {nameof(Variables)}.{nameof(Variables.ThumbprintsFolderPath)} is not set");
            return;
        }

        foreach (FileInfo lastUpdateTokenFileInfo in lastUpdateTokenFileInfosOrderedByDate)
        {
            string lastUpdateTokenContent = RetryFileHelper.ReadAllText(lastUpdateTokenFileInfo.FullName, Log.InfoTelemetry);
            if (string.IsNullOrWhiteSpace(lastUpdateTokenContent))
            {
                continue;
            }

            LastUpdateToken lastUpdateToken = LastUpdateToken.Deserialize(lastUpdateTokenContent);
            if (lastUpdateToken.CertNameThumbprints?.Count > 0 is false)
            {
                Log.Info($"Unable to deserialize {lastUpdateTokenFileInfo.FullName}");
                continue;
            }

            if (lastUpdateToken.Version != LastUpdateToken.CurrentVersion)
            {
                continue;
            }

            Dictionary<string, string> certNameThumbprints = lastUpdateToken.CertNameThumbprints
                .ToDictionary(x => x.Key, x => x.Value, StringComparer.OrdinalIgnoreCase);

            if (certNameThumbprints.TryGetValue(certificateInfo.Name, out string? thumbprint) is true)
            {
                string? storeName = lastUpdateToken.StoreName;
                string fileName = storeName is null ? $"{certificateInfo.Name}-{thumbprint}" : $"{certificateInfo.Name}-{storeName}-{thumbprint}";
                string shardedLastUpdateTokenFilePath = Path.Combine(Variables.ThumbprintsFolderPath, fileName);

                if (!RetryFileHelper.FileExists(shardedLastUpdateTokenFilePath))
                {
                    Log.InfoTelemetry($"Write sharded token file: {shardedLastUpdateTokenFilePath}");
                    Directory.CreateDirectory(thumbprintsFolderPath);
                    RetryFileHelper.WriteAllText(shardedLastUpdateTokenFilePath, string.Empty, Log.InfoTelemetry);
                }
            }
        }
    }

    /// <summary>
    /// Validates the certificate info has a valid file name and will throw and report error if not
    /// </summary>
    /// <param name="certificateInfo">The certificate info</param>
    /// <exception cref="ArgumentException">Certificate info FilePath or Name is invalid</exception>
    private static void ValidateCertificateInfoFilePath(CertificateInfo certificateInfo)
    {
        ArgumentNullException.ThrowIfNull(certificateInfo);

        if (string.IsNullOrWhiteSpace(certificateInfo.FilePath))
        {
            throw new ArgumentException($"{nameof(certificateInfo)}.{nameof(certificateInfo.FilePath)} cannot be null or empty");
        }

        string? certificateInfoName = certificateInfo.Name;
        if (string.IsNullOrWhiteSpace(certificateInfoName))
        {
            throw new ArgumentException($"{nameof(certificateInfo)}.{nameof(certificateInfo.Name)} is invalid (null or empty)");
        }
    }
}