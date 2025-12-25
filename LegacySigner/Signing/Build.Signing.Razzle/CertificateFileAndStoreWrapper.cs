// ----------------------------------------------------------------------------------------
// <copyright file="CertificateFileAndStoreWrapper.cs" company="Microsoft">
//      Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Signing.Razzle
{
    using Internal.Windows.Tools.Build.Utilities;
    using System;
    using System.Collections.Generic;
    using System.Diagnostics.CodeAnalysis;
    using System.Linq;
    using System.Runtime.InteropServices;
    using System.Security.Cryptography;
    // using System.IO; Use Long versions of Path, Directory, and File
    using System.Security.Cryptography.X509Certificates;
    using System.Threading;

    /// <summary>
    /// A class defining a CertificateFileAndStoreWrapper
    /// Wraps operations dealing directly with certificate files and stores so they can be replaced during unit testing
    /// </summary>
    public sealed class CertificateFileAndStoreWrapper : ICertificateFileAndStoreWrapper
    {
        /// <summary>
        /// This is a cache to prevent reading of certificates from the store multiple times
        /// </summary>
        private sealed class CertificateCache
        {
            /// <summary>
            /// Gets the store name
            /// </summary>
            public string StoreName { get; }

            /// <summary>
            /// Gets the store location
            /// </summary>
            public StoreLocation StoreLocation { get; }

            /// <summary>
            /// Gets the certificate cache
            /// </summary>
            public List<X509Certificate2> Certificates { get; } = new List<X509Certificate2>();

            /// <summary>
            /// Creates a CertificateCache object
            /// </summary>
            /// <param name="storeName">The store name for the cache</param>
            /// <param name="storeLocation">The store loation for the cache</param>
            /// <param name="certificates">The certificates to save in the cache</param>
            /// <exception cref="ArgumentNullException">storeName and certificates must not be null</exception>
            public CertificateCache(string storeName, StoreLocation storeLocation, List<X509Certificate2> certificates)
            {
                StoreName = storeName ?? throw new ArgumentNullException(nameof(storeName));
                StoreLocation = storeLocation;
                Certificates = certificates ?? throw new ArgumentNullException(nameof(certificates));
            }

            /// <summary>
            /// Converts this cache back into a <see cref="X509Certificate2Collection"/>
            /// </summary>
            /// <returns>The converted collection</returns>
            public X509Certificate2Collection ToX509Certificate2Collection()
            {
                return new X509Certificate2Collection(Certificates.ToArray());
            }
        }

        private readonly List<CertificateCache> CertificateCaches = new List<CertificateCache>();

        /// <summary>
        /// Gets all the certificates from the given store
        /// </summary>
        /// <param name="name">Name of store</param>
        /// <param name="location">Location of store</param>
        /// <returns>All certs from that store</returns>
        /// <exception cref="ArgumentException">Thrown when <paramref name="location"/> is invalid.</exception>
        /// <exception cref="CryptographicException">Thrown when store <see cref="X509Store"/> cannot be opened as requested.</exception>
        public X509Certificate2Collection GetCertificateCollectionFromStore(string name, StoreLocation location)
        {
            // There is a CLR quirk where StoreName.CertificateAuthority is turned into "CertificateAuthority" when ToString is called
            // The correct name for X509 should be "CA", so we need to convert it if necessary
            string finalName = name == StoreName.CertificateAuthority.ToString() ? "CA" : name;
            X509Certificate2Collection allCertificates = null;

            EnterCertificateStoreCriticalRegion(name, location, () =>
            {
                // Check cache to see if we have loaded from this store name and location before
                // If so use that instead of opening the store (which is very slow)
                CertificateCache cache = CertificateCaches
                    .FirstOrDefault(c => c.StoreName == finalName && c.StoreLocation == location);

                if (cache != null)
                {
                    allCertificates = cache.ToX509Certificate2Collection();
                    return;
                }

                // Otherwise load from store
                using (X509Store store = new X509Store(finalName, location))
                {
                    store.Open(OpenFlags.ReadOnly);
                    allCertificates = new X509Certificate2Collection(store.Certificates);

                    // Save to cache
                    CertificateCaches.Add(
                        new CertificateCache(finalName, location, allCertificates.Cast<X509Certificate2>().ToList())
                    );
                }
            });

            return allCertificates;
        }

        /// <summary>
        /// Installs all given certificates to the given store
        /// </summary>
        /// <param name="collection">Certificates to install</param>
        /// <param name="name">Name of store</param>
        /// <param name="location">Location of store</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="collection"/> is null.</exception>
        /// <exception cref="ArgumentException">Thrown when <paramref name="location"/> or <paramref name="name"/> is invalid.</exception>
        /// <exception cref="CryptographicException">Thrown when store <see cref="X509Store"/> cannot be opened as requested.</exception>
        public void InstallCertificates(X509Certificate2Collection collection, StoreName name, StoreLocation location) 
            => UpdateCertificates(collection, name, location, (store) => store.AddRange(collection));

        /// <summary>
        /// Removes all given certificates from the given store.
        /// </summary>
        /// <param name="collection">Certificates to remove.</param>
        /// <param name="name">Specifies name of the certificate store to open.</param>
        /// <param name="location">Specifies location of the certificate store.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="collection"/> is null.</exception>
        /// <exception cref="ArgumentException">Thrown when <paramref name="location"/> or <paramref name="name"/> is invalid.</exception>
        /// <exception cref="CryptographicException">Thrown when store <see cref="X509Store"/> cannot be opened as requested.</exception>
        public void RemoveAllCertificates(X509Certificate2Collection collection, StoreName name, StoreLocation location) 
            => UpdateCertificates(collection, name, location, (store) => store.RemoveRange(collection));

        private void UpdateCertificates(X509Certificate2Collection collection, StoreName name, StoreLocation location, Action<X509Store> action)
        {
            if (collection == null || collection.Count == 0)
            {
                return;
            }

            EnterCertificateStoreCriticalRegion(name.ToString(), location, () =>
            {
                using (X509Store store = new X509Store(name, location))
                {
                    store.Open(OpenFlags.ReadWrite);
                    action(store);
                }

                // Invalidate cache
                CertificateCaches
                    .RemoveAll(c => c.StoreName == name.ToString() && c.StoreLocation == location);
            });
        }

        private static void EnterCertificateStoreCriticalRegion(string name, StoreLocation location, Action accessStore)
        {
            string lockName = "Global\\signing_certstore_lock_" + name + location;
            int timeoutMinutes = 60;
            DateTimeOffset timeout = DateTimeOffset.Now.AddMinutes(timeoutMinutes);

            while (DateTimeOffset.Now < timeout)
            {
                try
                {
                    // Create a mutex for signings usage of the certificate store and attempt to sync all of our calls against it.
                    // Make sure the name is in the "Global" namepspace so its properly global to all users not just a user.
                    using (Mutex mutex = new Mutex(false, lockName))
                    {
                        // Wait for some time to get the mutex, this can generate an AbandonedMutexException if the other process
                        // closes its mutex
                        if (mutex.WaitOne(TimeSpan.FromMinutes(5)))
                        {
                            accessStore?.Invoke();
                            break;
                        }
                        else
                        {
                            // TODO add telmetry event in modern signer
                            Tracer.TraceInformation(FormattableString.Invariant($"Waiting on mutex {lockName} ..."));
                            continue;
                        }
                    }
                }
                // TODO assess the need of this catch
                catch (AbandonedMutexException)
                {
                    // If another thead held the mutex and disposed of it just do this again
                    continue;
                }
            }

            if (DateTimeOffset.Now >= timeout)
            {
                Tracer.TraceError(FormattableString.Invariant($"Timeout waiting for {lockName} after {timeoutMinutes} minutes"));
            }
        }

        /// <summary>
        /// Gets a single X509Certificate2 from a file (.cer or .pfx)
        /// </summary>
        /// <param name="filePath">Path to the certificate file</param>
        /// <param name="password">Password for the certificate file. Use null if the certificate is not password protected, or if it is password protected and you want to use AD authentication</param>
        /// <returns>The X509Certificate2</returns>
        [SuppressMessage("Microsoft.Reliability", "CA2000:Dispose objects before losing scope",
            Justification = "Caller takes ownership of object")]
        public X509Certificate2 GetCertificateFromFile(string filePath, string password)
        {
            // The X509Certificate2 constructor throws a cryptographic exception if the file cannot be found
            // We manually create FNF exceptions to differentiate problems with finding the certificate file, and problems accessing it
            if (!LongFile.Exists(filePath))
            {
                throw new System.IO.FileNotFoundException(FormattableString.Invariant($"Unable to access certificate file. File '{filePath}' not found"), filePath);
            }

            // Don't use a "using" statement here or the cert gets destructed on the return path which cause errors later
            var cert = new X509Certificate2(filePath, password, X509KeyStorageFlags.PersistKeySet);
            if (cert.NotAfter < DateTime.UtcNow)
            {
                var exceptionMessage = FormattableString.Invariant($"Certificate {cert.Thumbprint} expired at {cert.NotAfter} and can not be used");
                cert.Dispose();
                throw new CryptographicException(exceptionMessage);
            }
            return cert;
        }

        /// <summary>
        /// Gets a X509Certificate2Collection from a file (.p7b)
        /// </summary>
        /// <param name="filePath"></param>
        /// <returns>The X509Certificate2Collection</returns>
        public X509Certificate2Collection GetCertificateCollectionFromFile(string filePath)
        {
            // The import function throws a cryptographic exception if the file cannot be found
            // We manually create FNF exceptions to differentiate problems with finding the certificate file, and problems accessing it
            if (!LongFile.Exists(filePath))
            {
                throw new System.IO.FileNotFoundException(FormattableString.Invariant($"Unable to access certificate file. File '{filePath}' not found"), filePath);
            }

            X509Certificate2Collection certificateCollection = new X509Certificate2Collection();
            certificateCollection.Import(filePath);
            return certificateCollection;
        }


        /// <inheritdoc/>
        public X509Certificate2 GetMatchingCert(string thumbprint)
        {
            X509Certificate2Collection storeCerts = GetCertificateCollectionFromStore(StoreName.My.ToString(), StoreLocation.CurrentUser);
            return storeCerts
                .Find(X509FindType.FindByThumbprint, thumbprint, false)
                .Cast<X509Certificate2>()
                .OrderBy(c => c.NotBefore)
                .FirstOrDefault();
        }

        /// <summary>
        /// Loads a certificate from the local store and writes it to a .pfx file in a temporary location.
        /// Always be sure to delete any certificates created this way as soon as you are done signing with them.
        /// </summary>
        /// <param name="cert">The certificate to write.</param>
        /// <param name="password">A password to set on the .pfx file.</param>
        /// <returns>The path to the .pfx file.</returns>
        public string WriteCertToRandomTempFolder(X509Certificate2 cert, string password)
        {
            _ = password ?? throw new ArgumentNullException("password", "Password for cert export is null");

            if (!IsExportable(cert))
            {
                throw new SignerException(FormattableString.Invariant($"Certificate with thumbprint {cert.Thumbprint} is not exportable."));
            }

            string folderPath = LongPath.Combine(Environment.GetEnvironmentVariable("temp"), Guid.NewGuid().ToString());
            string filePath = LongPath.Combine(folderPath, $"{cert.Thumbprint}.pfx");

            // Export the cert to a writable format
            byte[] bytes = cert.Export(X509ContentType.Pkcs12, password);

            // Write to file
            LongDirectory.CreateDirectory(folderPath);
            LongFile.WriteAllBytes(filePath, bytes);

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
        public IEnumerable<X509Certificate2> GetCertificateChain(string subjectName, string storeName, StoreLocation storeLocation)
        {
            List<X509Certificate2> certsChain = null;
            X509Certificate2 cert = GetCertBySubjectName(subjectName, storeName, storeLocation);
            if (cert != null)
            {
                certsChain = new List<X509Certificate2>();
                using (X509Chain chain = X509Chain.Create())
                {
                    chain.Build(cert);
                    foreach (X509ChainElement element in chain.ChainElements)
                    {
                        certsChain.Add(element.Certificate);
                    }
                }
            }

            return certsChain;
        }

        private X509Certificate2 GetCertBySubjectName(string subjectName, string storeName, StoreLocation storeLocation)
        {
            X509Certificate2Collection storeCerts = GetCertificateCollectionFromStore(storeName, storeLocation);
            return storeCerts
                .Find(X509FindType.FindBySubjectName, subjectName, false)
                .Cast<X509Certificate2>()
                .FirstOrDefault();
        }

        private static bool IsExportable(X509Certificate2 cert)
        {
            RSACryptoServiceProvider rsa = cert.PrivateKey as RSACryptoServiceProvider;
            DSACryptoServiceProvider dsa = cert.PrivateKey as DSACryptoServiceProvider;
            ECDsaCng cng = cert.PrivateKey as ECDsaCng;

            return rsa?.CspKeyContainerInfo.Exportable
                ?? dsa?.CspKeyContainerInfo.Exportable
                ?? cng?.Key.ExportPolicy.HasFlag(CngExportPolicies.AllowExport)
                ?? false;
        }
    }
}
