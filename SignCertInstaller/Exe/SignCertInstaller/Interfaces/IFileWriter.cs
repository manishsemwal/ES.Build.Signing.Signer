// <copyright file="IFileWriter.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.SignCertInstaller.Interfaces;

/// <summary>
/// An interface for the FileWriter object for testability
/// </summary>
public interface IFileWriter
{
    /// <summary>
    /// Writes a byte array of a secret value to a file while holding a lock to prevent multi-writes.
    /// </summary>
    /// <param name="secret">The KeyVaultSecret to write</param>
    /// <param name="filePath">The file to write to</param>
    /// <exception cref="ArgumentNullException"></exception>
    void WriteSecretValueToFile(KeyVaultSecret secret, string filePath);

    /// <summary>
    /// Writes a byte array of a secret to a file while holding a lock to prevent multi-writes.
    /// </summary>
    /// <param name="fileWriteSecretSpecification">The specification</param>
    /// <param name="filePath">The file to write to</param>
    /// <exception cref="ArgumentNullException"></exception>
    void WriteSecretToFile(KeyVaultSecret secret, FileWriteSecretSpecification fileWriteSecretSpecification);
}