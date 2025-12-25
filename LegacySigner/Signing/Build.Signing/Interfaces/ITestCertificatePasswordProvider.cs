// ----------------------------------------------------------------------------------------
// <copyright file="ITestCertificatePasswordProvider.cs" company="Microsoft">
//      Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Signing
{
    using System.Security.Cryptography.X509Certificates;

    /// <summary>
    /// An interface defining a TestCertificatePasswordProvider
    /// </summary>
    public interface ITestCertificatePasswordProvider
    {
        /// <summary>
        /// Gets the password using a certificate from the given store
        /// </summary>
        string GetPassword(string encryptionCertificateStoreName);

        /// <summary>
        /// Generates a new password and updates the password files
        /// </summary>
        void GenerateNewPasswordAndUpdateFiles();

        /// <summary>
        /// Adds a new password user
        /// </summary>
        /// <param name="publicKeyPath">Path to the public key for the new user</param>
        void AddPasswordUser(string publicKeyPath);
    }
}