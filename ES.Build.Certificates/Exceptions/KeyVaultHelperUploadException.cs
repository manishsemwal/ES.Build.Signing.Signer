// <copyright file="KeyVaultHelperUploadException.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

// Ignore Spelling: Akv

namespace ES.Build.Certificates.Exceptions;

/// <summary>
/// Represents errors that occur during upload operations to Azure Key Vault using the KeyVaultHelper.
/// </summary>
/// <remarks>This exception is typically thrown when an upload to Azure Key Vault fails due to issues such as
/// connectivity problems, authentication errors, or invalid data. Catch this exception to handle upload-specific
/// failures separately from other exceptions.</remarks>
public class KeyVaultHelperUploadException : Exception
{
    /// <summary>
    /// Initializes a new instance of the <see cref="KeyVaultHelperUploadException"/> class.
    /// </summary>
    public KeyVaultHelperUploadException()
    {
    }

    /// <summary>
    /// Initializes a new instance of the KeyVaultHelperUploadException class with a specified error message.
    /// </summary>
    /// <param name="message"></param>
    public KeyVaultHelperUploadException(string? message) : base(message)
    {
    }

    /// <summary>
    /// Initializes a new instance of the KeyVaultHelperUploadException class with a specified error message and a
    /// reference to the inner exception that is the cause of this exception.
    /// </summary>
    /// <param name="message">The error message that explains the reason for the exception, or null to use the default message.</param>
    /// <param name="innerException">The exception that is the cause of the current exception, or null if no inner exception is specified.</param>
    public KeyVaultHelperUploadException(string? message, Exception? innerException) : base(message, innerException)
    {
    }
}