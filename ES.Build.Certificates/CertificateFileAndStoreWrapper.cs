// <copyright file="CertificateFileAndStoreWrapper.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Certificates;

using System.Security.Cryptography;
using System.Security.Cryptography.Pkcs;
using System.Security.Cryptography.X509Certificates;
using System.Threading;
using ES.Build.Certificates.Interfaces;
using ES.Build.Signing.Utilities;

/// <summary>
/// A class defining a CertificateFileAndStoreWrapper
/// Wraps operations dealing directly with certificate files and stores so they can be replaced during unit testing
/// </summary>
public class CertificateFileAndStoreWrapper : ICertificateFileAndStoreWrapper
{
    /// <summary>
    /// This is a cache to prevent reading of certificates from the store multiple times
    /// </summary>
    /// <remarks>
    /// Creates a CertificateCache object
    /// </remarks>
    /// <param name="storeName">The store name for the cache</param>
    /// <param name="storeLocation">The store location for the cache</param>
    /// <param name="certificates">The certificates to save in the cache</param>
    /// <exception cref="ArgumentNullException">storeName and certificates must not be null</exception>
    private sealed class CertificateCache(string storeName, StoreLocation storeLocation, List<X509Certificate2> certificates)
    {
        /// <summary>
        /// Gets the certificate cache
        /// </summary>
        public List<X509Certificate2> Certificates { get; } = certificates ?? throw new ArgumentNullException(nameof(certificates));

        /// <summary>
        /// Gets the store location
        /// </summary>
        public StoreLocation StoreLocation { get; } = storeLocation;

        /// <summary>
        /// Gets the store name
        /// </summary>
        public string StoreName { get; } = storeName ?? throw new ArgumentNullException(nameof(storeName));

        /// <summary>
        /// Converts this cache back into a <see cref="X509Certificate2Collection"/>
        /// </summary>
        /// <returns>The converted collection</returns>
        public X509Certificate2Collection ToX509Certificate2Collection()
        {
            return new X509Certificate2Collection(Certificates.ToArray());
        }
    }

    /// <summary>
    ///  Certificate cache collection
    /// </summary>
    private static readonly List<CertificateCache> CertificateCaches = [];

    /// <summary>
    /// Sanitizes the store name to resolve common .NET/Windows naming inconsistencies
    /// </summary>
    /// <param name="storeName"></param>
    /// <returns>A .NET X509Store name</returns>
    public static string SanitizeX509StoreName(string storeName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(storeName, nameof(storeName));

        return (storeName == StoreName.CertificateAuthority.ToString()) ?
            "CA" :
            storeName;
    }

    /// <summary>
    /// Gets all the certificates from the given store
    /// </summary>
    /// <param name="storeName">Name of store</param>
    /// <param name="location">Location of store</param>
    /// <returns>All certs from that store</returns>
    /// <exception cref="ArgumentException">Thrown when <paramref name="location"/> is invalid.</exception>
    /// <exception cref="CryptographicException">Thrown when store <see cref="X509Store"/> cannot be opened as requested.</exception>
    public X509Certificate2Collection? GetCertificateCollectionFromStore(string storeName, StoreLocation location)
    {
        // There is a CLR quirk where StoreName.CertificateAuthority is turned into "CertificateAuthority" when ToString is called
        // The correct name for X509 should be "CA", so we need to convert it if necessary
        string finalName = SanitizeX509StoreName(storeName);
        X509Certificate2Collection? allCertificates = null;

        EnterCertificateStoreCriticalRegion(storeName, location, () =>
        {
            // Check cache to see if we have loaded from this store name and location before
            // If so use that instead of opening the store (which is very slow)
            CertificateCache? cache = CertificateCaches
                .FirstOrDefault(c => c.StoreName == finalName && c.StoreLocation == location);

            if (cache is not null)
            {
                allCertificates = cache.ToX509Certificate2Collection();
                return;
            }

            // Otherwise load from store
            using X509Store store = new(finalName, location);

            store.Open(OpenFlags.ReadOnly);
            allCertificates = new X509Certificate2Collection(store.Certificates);

            // Save to cache
            CertificateCaches.Add(
                new CertificateCache(finalName, location, allCertificates.Cast<X509Certificate2>().ToList())
            );
        });

        return allCertificates;
    }

    /// <summary>
    /// Installs all given certificates to the given store
    /// </summary>
    /// <param name="collection">Certificates to install</param>
    /// <param name="storeName">Name of store</param>
    /// <param name="location">Location of store</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="collection"/> is null.</exception>
    /// <exception cref="ArgumentException">Thrown when <paramref name="location"/> or <paramref name="storeName"/> is invalid.</exception>
    /// <exception cref="CryptographicException">Thrown when store <see cref="X509Store"/> cannot be opened as requested.</exception>
    public void InstallCertificates(X509Certificate2Collection collection, string storeName, StoreLocation location)
        => UpdateCertificates(collection, SanitizeX509StoreName(storeName), location, (store) => store.AddRange(collection));

    /// <summary>
    /// Removes all given certificates from the given store.
    /// </summary>
    /// <param name="collection">Certificates to remove.</param>
    /// <param name="storeName">Specifies name of the certificate store to open.</param>
    /// <param name="location">Specifies location of the certificate store.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="collection"/> is null.</exception>
    /// <exception cref="ArgumentException">Thrown when <paramref name="location"/> or <paramref name="storeName"/> is invalid.</exception>
    /// <exception cref="CryptographicException">Thrown when store <see cref="X509Store"/> cannot be opened as requested.</exception>
    public void RemoveAllCertificates(X509Certificate2Collection collection, string storeName, StoreLocation location)
        => UpdateCertificates(collection, SanitizeX509StoreName(storeName), location, (store) => store.RemoveRange(collection));

    private static void UpdateCertificates(X509Certificate2Collection collection, string storeName, StoreLocation location, Action<X509Store> action)
    {
        if (collection is null || collection.Count == 0)
        {
            return;
        }

        storeName = SanitizeX509StoreName(storeName);

        EnterCertificateStoreCriticalRegion(storeName.ToString(), location, () =>
        {
            using X509Store store = new(storeName, location);

            store.Open(OpenFlags.ReadWrite);
            action(store);

            // Invalidate cache
            CertificateCaches
                .RemoveAll(c => c.StoreName == storeName.ToString() && c.StoreLocation == location);
        });
    }

    /// <summary>
    /// Gets a single X509Certificate2 from a file (.cer or .pfx)
    /// </summary>
    /// <param name="filePath">Path to the certificate file</param>
    /// <param name="password">Password for the certificate file. Use null if the certificate is not password protected, or if it is password protected and you want to use AD authentication</param>
    /// <returns>The X509Certificate2</returns>
    public X509Certificate2 GetCertificateFromFile(string filePath, string password)
    {
        // The X509Certificate2 constructor throws a cryptographic exception if the file cannot be found
        // We manually create FNF exceptions to differentiate problems with finding the certificate file, and problems accessing it
        if (!RetryFileHelper.FileExists(filePath))
        {
            throw new FileNotFoundException($"Unable to access certificate file. File '{filePath}' not found", filePath);
        }

        // Check if the file is a .cer or a .pfx
        X509Certificate2 cert = X509Certificate2.GetCertContentType(filePath) == X509ContentType.Cert
            ? X509CertificateLoader.LoadCertificateFromFile(filePath)
            : X509CertificateLoader.LoadPkcs12FromFile(
                filePath,
                password,
                X509KeyStorageFlags.PersistKeySet,
                new Pkcs12LoaderLimits()
                {
                    // Preserves the friendly name of the certificate
                    PreserveCertificateAlias = true
                });

        if (cert.NotAfter < DateTime.UtcNow)
        {
            string exceptionMessage = $"Certificate {cert.Thumbprint} expired at {cert.NotAfter} and can not be used";
            cert.Dispose();
            throw new CryptographicException(exceptionMessage);
        }
        return cert;
    }

    /// <summary>
    /// Gets a X509Certificate2Collection from a file (.p7b)
    /// </summary>
    /// <param name="filePath"></param>
    /// <param name="password"></param>
    /// <returns>The X509Certificate2Collection</returns>
    public X509Certificate2Collection GetCertificateCollectionFromFile(string filePath, string password = "")
    {
        // The import function throws a cryptographic exception if the file cannot be found
        // We manually create FNF exceptions to differentiate problems with finding the certificate file, and problems accessing it
        if (!RetryFileHelper.FileExists(filePath))
        {
            throw new FileNotFoundException($"Unable to access certificate file. File '{filePath}' not found", filePath);
        }

        X509Certificate2Collection certificateCollection = [];

        X509ContentType certContentType = X509Certificate2.GetCertContentType(filePath);
        if (certContentType == X509ContentType.Pkcs7)
        {
            SignedCms cms = new();
            cms.Decode(File.ReadAllBytes(filePath));
            certificateCollection = cms.Certificates;
        }
        else if (certContentType == X509ContentType.Pkcs12)
        {
            certificateCollection = X509CertificateLoader.LoadPkcs12CollectionFromFile(
                filePath,
                password,
                X509KeyStorageFlags.PersistKeySet,
                new Pkcs12LoaderLimits()
                {
                    // Preserves the friendly name of the certificate
                    PreserveCertificateAlias = true
                });
        }
        else
        {
            // Unfortunately, X509CertificateLoader does not support loading a collection of non-PEM .cer files.
            // Sticking with old way until we have a better way to do this: https://github.com/dotnet/runtime/issues/111547
#pragma warning disable SYSLIB0057
            certificateCollection.Import(filePath);
#pragma warning restore SYSLIB0057
        }

        return certificateCollection;
    }

    /// <inheritdoc/>
    public X509Certificate2? GetCertByThumbprint(string thumbprint, string storeName, StoreLocation location = StoreLocation.CurrentUser)
    {
        storeName = SanitizeX509StoreName(storeName);
        X509Certificate2Collection? storeCerts = GetCertificateCollectionFromStore(storeName, location);
        return storeCerts?
            .Find(X509FindType.FindByThumbprint, thumbprint, false)
            .Cast<X509Certificate2>()
            .OrderBy(c => c.NotBefore)
            .FirstOrDefault();
    }

    /// <inheritdoc/>
    public virtual X509Certificate2? GetCertByThumbprint(string thumbprint) => GetCertByThumbprint(thumbprint, CertStoreNames.Test, StoreLocation.CurrentUser);

    /// <summary>
    /// Loads a certificate from the local store and writes it to a .pfx file in a temporary location.
    /// Always be sure to delete any certificates created this way as soon as you are done signing with them.
    /// </summary>
    /// <param name="cert">The certificate to write.</param>
    /// <param name="password">A password to set on the .pfx file.</param>
    /// <returns>The path to the .pfx file.</returns>
    public virtual string WriteCertToRandomTempFolder(X509Certificate2 cert, string password)
    {
        _ = password ?? throw new ArgumentNullException(nameof(password), "Password for cert export is null");

        if (!cert.HasPrivateKey)
        {
            throw new CryptographicException($"Certificate with thumbprint {cert.Thumbprint} could not be exported because it lacks a private key.");
        }

        byte[] bytes;
        try
        {
            // Export the cert to a writable format
            bytes = cert.Export(X509ContentType.Pkcs12, password);
        }
        catch (CryptographicException)
        {
            throw new CryptographicException($"Certificate with thumbprint {cert.Thumbprint} could not be exported because the Exportable flag is not set.");
        }

        string folderPath = Path.Combine(Path.GetRandomFileName(), Guid.NewGuid().ToString());
        string filePath = Path.Combine(folderPath, $"{cert.Thumbprint}.pfx");

        // Write to file
        Directory.CreateDirectory(folderPath);
        RetryFileHelper.WriteAllBytes(filePath, bytes);

        return filePath;
    }

    /// <summary>
    /// Retrieves list of certificates in the certificate chain of the given subject.
    /// </summary>
    /// <param name="subjectName">Subject name of the certificate whose chain elements are required.</param>
    /// <param name="storeName">Specifies name of the certificate store to open.</param>
    /// <param name="storeLocation">Specifies location of the certificate store to open.</param>
    /// <returns>List of certificates in the chain of the certificate with given subject name.</returns>
    /// <exception cref="ArgumentException">Thrown when <paramref name="storeLocation"/> is invalid.</exception>
    /// <exception cref="CryptographicException">Thrown when store <see cref="X509Store"/> cannot be opened as requested.</exception>
    public List<X509Certificate2> GetCertificateChain(string subjectName, string storeName, StoreLocation storeLocation)
    {
        List<X509Certificate2> certsChain = [];
        storeName = SanitizeX509StoreName(storeName);
        X509Certificate2? cert = GetCertBySubjectName(subjectName, storeName, storeLocation);
        if (cert is not null)
        {
            using X509Chain chain = X509Chain.Create();

            // X509Chain.Build doesn't check custom cert stores by default, so we have to add the store contents to the chain policy
            chain.ChainPolicy.ExtraStore.AddRange(GetCertificateCollectionFromStore(storeName, storeLocation) ?? []);
            chain.Build(cert);

            foreach (X509ChainElement element in chain.ChainElements)
            {
                certsChain.Add(element.Certificate);
            }
        }

        return certsChain;
    }

    /// <summary>
    /// Copies a certificate from one store to another
    /// </summary>
    /// <param name="thumbprint">The tumbprint of the certificate to copy</param>
    /// <param name="sourceStoreName">The name of the store to copy from</param>
    /// <param name="destStoreName">The name of the store to copy to</param>
    /// <param name="sourceStoreLocation">The location of the store to copy from</param>
    /// <param name="destStoreLocation">The location of the store to copy to</param>
    /// <exception cref="CryptographicException">Thrown when the certificate with the given thumbprint is not found in the source store.</exception>"
    public virtual void CopyCertificateToAlternateStore(
        string thumbprint,
        string sourceStoreName,
        string destStoreName,
        StoreLocation sourceStoreLocation = StoreLocation.CurrentUser,
        StoreLocation destStoreLocation = StoreLocation.CurrentUser)
    {
        sourceStoreName = SanitizeX509StoreName(sourceStoreName);
        destStoreName = SanitizeX509StoreName(destStoreName);

        if (sourceStoreName.EqualsIgnoreCase(destStoreName) && sourceStoreLocation == destStoreLocation)
        {
            return;
        }

        // Check the destination store for the certificate
        using X509Store destStore = new(destStoreName, destStoreLocation);
        destStore.Open(OpenFlags.ReadWrite);

        // If the certificate is not already in the destination store, add it
        if (destStore.Certificates.Find(X509FindType.FindByThumbprint, thumbprint, false).Count == 0)
        {
            X509Certificate2? cert = GetCertByThumbprint(thumbprint, sourceStoreName, sourceStoreLocation) ??
                throw new CryptographicException($"Certificate with thumbprint {thumbprint} was not found in the local certificate store.");

            destStore.Add(cert);
        }
    }

    /// <summary>
    /// Wrap the action [accessStore] into a critical region
    /// </summary>
    /// <param name="name"></param>
    /// <param name="location"></param>
    /// <param name="accessStore"></param>
    private static void EnterCertificateStoreCriticalRegion(string name, StoreLocation location, Action accessStore)
    {
        string lockName = $"Global\\signing_certstore_lock_{name}{location}";
        const int timeoutMinutes = 60;
        DateTimeOffset timeout = DateTimeOffset.Now.AddMinutes(timeoutMinutes);

        while (DateTimeOffset.Now < timeout)
        {
            // Create a mutex for signings usage of the certificate store and attempt to sync all of our calls against it.
            // Make sure the name is in the "Global" namespace so its properly global to all users not just a user.
            using Mutex mutex = new(false, lockName);
            bool mutexAcquired = false;

            try
            {
                // Wait for some time to get the mutex, this can generate an AbandonedMutexException if the other process
                // closes its mutex
                if (mutexAcquired = mutex.WaitOne(TimeSpan.FromMinutes(5)))
                {
                    accessStore?.Invoke();
                    break;
                }
                else
                {
                    continue;
                }
            }
            // The process owning the named mutex could crash leading to AbandonedMutexException for other waiting processes.
            catch (AbandonedMutexException)
            {
                // The process handling AbandonedMutexException gets ownership of the mutex.
                mutexAcquired = true;

                // If another thread held the mutex and disposed of it just do this again
                continue;
            }
            finally
            {
                // Release only if we have the ownership otherwise leads to exception:
                //  'Object synchronization method was called from an unsynchronized block of code.'
                // Release the mutex even if it's abondoned and try to acquire it again in the loop.
                // This makes sure to release the mutex if the thread hits timeout and never enters the loop to acquire it again.
                if (mutexAcquired)
                {
                    mutex.ReleaseMutex();
                }
            }
        }
    }

    private X509Certificate2? GetCertBySubjectName(string subjectName, string storeName, StoreLocation storeLocation)
    {
        storeName = SanitizeX509StoreName(storeName);
        X509Certificate2Collection? storeCerts = GetCertificateCollectionFromStore(storeName, storeLocation);
        return storeCerts?
            .Find(X509FindType.FindBySubjectName, subjectName, false)
            .Cast<X509Certificate2>()
            .FirstOrDefault();
    }
}