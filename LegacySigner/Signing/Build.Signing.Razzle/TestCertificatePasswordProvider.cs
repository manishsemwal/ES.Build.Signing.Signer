// ----------------------------------------------------------------------------------------
// <copyright file="TestCertificatePasswordProvider.cs" company="Microsoft">
//      Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Signing.Razzle
{
    using Internal.Windows.Tools.Build.Utilities;
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.Globalization;
    using System.Linq;
    using System.Security.Cryptography;
    using System.Security.Cryptography.X509Certificates;
    using System.Text;

    /// <summary>
    /// A class defining a TestCertificatePasswordProvider
    /// </summary>
    public sealed class TestCertificatePasswordProvider : ITestCertificatePasswordProvider
    {
        private ICertificateFileAndStoreWrapper CertificateFileAndStoreWrapper { get; }

        private string PasswordFilesDirectory { get; }
        private Encoding PasswordEncoding { get;  }
        private static Func<byte[], string> RawPasswordConversionFunction = Convert.ToBase64String;

        private const string PasswordFileExtension = ".Password";
        private const string PublicKeyFileExtension = ".cer";
        private const bool fOAEPField = true;
        private const int RawPasswordByteArraySize = 64;
        private const StoreLocation PasswordCertificateStoreLocation = StoreLocation.CurrentUser;

        public TestCertificatePasswordProvider(
            string filesDirectory,
            ICertificateFileAndStoreWrapper certWrapper)
        {
            CertificateFileAndStoreWrapper = certWrapper;

            PasswordFilesDirectory = Environment.ExpandEnvironmentVariables(filesDirectory);
            PasswordEncoding = Encoding.ASCII;
        }

        /// <summary>
        /// Retrieves an encrypted password from a Password file and unencrypting it using an installed certificate
        /// </summary>
        /// <param name="encryptionCertificateStoreName">Name of certificate store to scan for encryption certs</param>
        public string GetPassword(string encryptionCertificateStoreName)
        {
            // Get the certificates to search through
            X509Certificate2Collection storeCerts = CertificateFileAndStoreWrapper.GetCertificateCollectionFromStore(encryptionCertificateStoreName, PasswordCertificateStoreLocation);
            string passwordFilesSearchPattern = LongPath.ChangeExtension("*.", PasswordFileExtension);
            string[] passwordFilepathList = LongDirectory.GetFiles(PasswordFilesDirectory, passwordFilesSearchPattern);

            // Iterate through each password pair and find the first pair with its certificate installed
            var exceptionList = new List<Exception>();
            foreach (string passwordFilePath in passwordFilepathList)
            {
                string certThumbprint = LongPath.GetFileNameWithoutExtension(passwordFilePath);

                X509Certificate2Collection foundCerts = storeCerts.Find(X509FindType.FindByThumbprint, certThumbprint, false);
                if(foundCerts.Count != 0)
                {
                    if(!foundCerts[0].HasPrivateKey)
                    {
                        exceptionList.Add(
                            new SignerException(
                                FormattableString.Invariant($"Certificate {certThumbprint} does not have required private key")));
                        continue;
                    }
                    try
                    {
                        // Decrypt and set the password with the found private key and return
                        return DecryptPassword(passwordFilePath, foundCerts[0]);
                    }
                    catch(Exception e)
                    {
                        exceptionList.Add(
                            new SignerException(
                                FormattableString.Invariant($"Certificate {passwordFilePath} failed to unlock password"),
                                e));
                    }
                }
                else
                {
                    exceptionList.Add(
                        new SignerException(
                            FormattableString.Invariant($"Certificate {certThumbprint} not found in certificate store {encryptionCertificateStoreName}")));

                }
            }

            // If we didn't find a certificate to use raise an aggregate exception with any collected exceptions
            // or empty list if we didn't find any matches
            throw new AggregateException(
                string.Format(CultureInfo.InvariantCulture, "Failed to recover test-certificate password. Unable to find required certificate in '{0}' store for '{1}'", encryptionCertificateStoreName, PasswordCertificateStoreLocation),
                exceptionList);
        }

        /// <summary>
        /// Generates a new password and updates the password files with it
        /// </summary>
        public void GenerateNewPasswordAndUpdateFiles()
        {
            // Generate the new password
            string newPassword = GeneratePasswordString();

            // Update the Password files
            Dictionary<string, X509Certificate2> passwordDictionary = GetPasswordDictionary();
            foreach (var passwordPair in passwordDictionary)
            {
                string passwordFilepath = passwordPair.Key;
                X509Certificate2 cert = passwordPair.Value;

                RSACryptoServiceProvider publicKey = cert.PublicKey.Key as RSACryptoServiceProvider;
                ExportPasswordToFile(newPassword, passwordFilepath, publicKey);
            }
        }

        /// <summary>
        /// Adds a new password user
        /// </summary>
        /// <param name="publicKeyPath">Path to the public key for the new user</param>
        public void AddPasswordUser(string publicKeyPath)
        {
            if(!LongFile.Exists(publicKeyPath))
            {
                throw new System.IO.FileNotFoundException(string.Format(CultureInfo.InvariantCulture, "Public key file \"{0}\" not found", publicKeyPath));
            }

            X509Certificate2 userCert = CertificateFileAndStoreWrapper.GetCertificateFromFile(publicKeyPath, (string)null);
            RSACryptoServiceProvider publicKey = userCert.PublicKey.Key as RSACryptoServiceProvider;
            string userCertThumbprint = userCert.Thumbprint;
            string userPublicKeyFilename = LongPath.ChangeExtension(userCertThumbprint, PublicKeyFileExtension);
            string userPublicKeyFilepath = LongPath.Combine(PasswordFilesDirectory, userPublicKeyFilename);
            string userPasswordFilePath = LongPath.ChangeExtension(userPublicKeyFilepath, PasswordFileExtension);

            // Check if the user is already present
            if (LongFile.Exists(userPublicKeyFilepath))
            {
                throw new SignerException(string.Format(CultureInfo.InvariantCulture, "User with thumbprint '{0}' already exists", userCertThumbprint));
            }

            // Create the files for the new user
            string password = GetPassword(StoreName.My.ToString());
            ExportPasswordToFile(password, userPasswordFilePath, publicKey);
            LongFile.Copy(publicKeyPath, userPublicKeyFilepath, true);

            Trace.TraceInformation(string.Format(CultureInfo.InvariantCulture, "Test-certificate password user with thumbprint '{0}' successfully added", userCertThumbprint));
        }

        /// <summary>
        /// Gets the Password dictionary.
        /// Layout: PathToPasswordFile -> PublicKeyCertForPassword
        /// </summary>
        /// <returns>A dictionary containing password key pairs</returns>
        private Dictionary<string, X509Certificate2> GetPasswordDictionary()
        {
            Dictionary<string, X509Certificate2> passwordDictionary = new Dictionary<string, X509Certificate2>();

            string passwordFilesSearchPattern = LongPath.ChangeExtension("*.", PasswordFileExtension);
            List<string> passwordFilepathList = LongDirectory.GetFiles(PasswordFilesDirectory, passwordFilesSearchPattern).ToList();
            foreach (string passwordFilepath in passwordFilepathList)
            {
                string certPath = LongPath.ChangeExtension(passwordFilepath, PublicKeyFileExtension);
                try
                {
                    X509Certificate2 cert = CertificateFileAndStoreWrapper.GetCertificateFromFile(certPath, (string)null);

                    passwordDictionary.Add(passwordFilepath, cert);
                }
                catch (Exception e)
                {
                    Trace.TraceInformation(FormattableString.Invariant($"Failed to get certificate from {certPath} for {passwordFilepath} due to {e.GetType()}"));
                }
            }

            return passwordDictionary;
        }

        /// <summary>
        /// Decrypts the password and sets it
        /// </summary>
        /// <param name="passwordFilePath">Path to the password file to be decrypted</param>
        /// <param name="cert">The certificate to use for unlocking</param>
        private string DecryptPassword(string passwordFilePath, X509Certificate2 cert)
        {
            RSACryptoServiceProvider privateKey = cert.PrivateKey as RSACryptoServiceProvider;

            if (privateKey == null)
            {
                throw new SignerException(
                    FormattableString.Invariant($"Certificate {cert.Thumbprint} not in RSA Crypto Provider"));
            }

            byte[] encryptedPasswordBytes = LongFile.ReadAllBytes(passwordFilePath);
            byte[] decryptedPasswordBytes = privateKey.Decrypt(encryptedPasswordBytes, fOAEPField);

            Trace.TraceInformation(FormattableString.Invariant($"Test-certificate password recovered using certificate with thumbprint \'{cert.Thumbprint}\'"));

            return PasswordEncoding.GetString(decryptedPasswordBytes);
        }

        /// <summary>
        /// Generates a cryptographically randomized password string
        /// </summary>
        /// <returns>A password string</returns>
        internal static string GeneratePasswordString()
        {
            using (RNGCryptoServiceProvider rngCrypto = new RNGCryptoServiceProvider())
            {
                byte[] rawPassword = new byte[RawPasswordByteArraySize];
                rngCrypto.GetBytes(rawPassword);
                string passwordString = RawPasswordConversionFunction(rawPassword);

                return passwordString;
            }
        }

        /// <summary>
        /// Encrypts and writes the given password to a file
        /// </summary>
        /// <param name="value">Password to export</param>
        /// <param name="filePath">Path the encrypted password will be written to</param>
        /// <param name="publicKey">Public key to encrypt the password with</param>
        public void ExportPasswordToFile(string value, string filePath, RSACryptoServiceProvider publicKey)
        {
            if(string.IsNullOrEmpty(value))
            {
                throw new ArgumentException("Given blank or empty password to export");
            }

            byte[] passwordBytes = PasswordEncoding.GetBytes(value);
            byte[] encryptedPasswordBytes = publicKey.Encrypt(passwordBytes, fOAEPField);
            LongFile.WriteAllBytes(filePath, encryptedPasswordBytes);
        }
    }
}