// <copyright file="SignCertificateFileAndStoreWrapper.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Library;

using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Threading;
using ES.Build.Certificates;

/// <summary>
/// A class defining a CertificateFileAndStoreWrapper
/// Wraps operations dealing directly with certificate files and stores so they can be replaced during unit testing
/// </summary>
public sealed class SignCertificateFileAndStoreWrapper : CertificateFileAndStoreWrapper
{
    /// <inheritdoc/>
    public override X509Certificate2? GetCertByThumbprint(string thumbprint) => GetCertByThumbprint(thumbprint, Variables.TestCertificatesStoreName ?? CertStoreNames.Test, StoreLocation.CurrentUser);

    /// <summary>
    /// Loads a certificate from the local store and writes it to a .pfx file in a temporary location.
    /// Always be sure to delete any certificates created this way as soon as you are done signing with them.
    /// </summary>
    /// <param name="cert">The certificate to write.</param>
    /// <param name="password">A password to set on the .pfx file.</param>
    /// <returns>The path to the .pfx file.</returns>
    public override string WriteCertToRandomTempFolder(X509Certificate2 cert, string password)
    {
        _ = password ?? throw new ArgumentNullException(nameof(password), "Password for cert export is null");

        if (!cert.HasPrivateKey)
        {
            throw new SignerException($"Certificate with thumbprint {cert.Thumbprint} could not be exported because it lacks a private key.");
        }

        byte[] bytes;
        try
        {
            // Export the cert to a writable format
            bytes = cert.Export(X509ContentType.Pkcs12, password);
        }
        catch (CryptographicException)
        {
            throw new SignerException($"Certificate with thumbprint {cert.Thumbprint} could not be exported because the Exportable flag is not set.");
        }

        string folderPath = Path.Combine(Variables.Temp, Guid.NewGuid().ToString());
        string filePath = Path.Combine(folderPath, $"{cert.Thumbprint}.pfx");

        // Write to file
        Directory.CreateDirectory(folderPath);
        RetryFileHelper.WriteAllBytes(filePath, bytes, Log.InfoTelemetry);

        return filePath;
    }

    /// <summary>
    /// Copies a certificate from one store to another
    /// </summary>
    /// <param name="thumbprint">The tumbprint of the certificate to copy</param>
    /// <param name="sourceStoreName">The name of the store to copy from</param>
    /// <param name="destStoreName">The name of the store to copy to</param>
    /// <param name="sourceStoreLocation">The location of the store to copy from</param>
    /// <param name="destStoreLocation">The location of the store to copy to</param>
    /// <exception cref="CertificateException">Thrown when the certificate with the given thumbprint is not found in the source store.</exception>"
    public override void CopyCertificateToAlternateStore(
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
                throw new CertificateException($"Certificate with thumbprint {thumbprint} was not found in the local certificate store.");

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

        // Create a mutex for signings usage of the certificate store and attempt to sync all of our calls against it.
        // Make sure the name is in the "Global" namespace so its properly global to all users not just a user.
        using Mutex mutex = new(false, lockName);
        bool mutexAcquired = false;

        while (DateTimeOffset.Now < timeout)
        {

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
                    // TODO add telemetry event in modern signer
                    Log.Info($"Waiting on mutex {lockName} ...");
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

        if (DateTimeOffset.Now >= timeout)
        {
            Log.Error(
                ErrorCodes.CertificateStoreReadError,
                $"Timeout attempting to read the certificate store",
                [
                    new(nameof(lockName), lockName),
                    new(nameof(timeoutMinutes), timeoutMinutes.ToString()) ]);
        }
    }
}