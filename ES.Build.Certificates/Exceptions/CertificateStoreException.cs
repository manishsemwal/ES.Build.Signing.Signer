// <copyright file="CertificateStoreException.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Certificates.Exceptions;

/// <summary>
/// Represents errors that occur when accessing or managing a certificate store.
/// </summary>
/// <remarks>This exception is typically thrown when an operation on a certificate store fails due to issues such
/// as invalid store location, access permissions, or corrupted store data. Catch this exception to handle certificate
/// store-specific errors separately from other exceptions.</remarks>
public class CertificateStoreException : Exception
{
    /// <summary>
    /// Initializes a new instance of the <see cref="CertificateStoreException"/> class.
    /// </summary>
    public CertificateStoreException()
    {
    }

    /// <summary>
    /// Initializes a new instance of the CertificateStoreException class with a specified error message.
    /// </summary>
    /// <param name="message">The message that describes the error. This value can be null.</param>
    public CertificateStoreException(string? message) : base(message)
    {
    }

    /// <summary>
    /// Initializes a new instance of the CertificateStoreException class with a specified error message and a reference
    /// to the inner exception that is the cause of this exception.
    /// </summary>
    /// <param name="message">The error message that explains the reason for the exception, or null to use the default message.</param>
    /// <param name="innerException">The exception that is the cause of the current exception, or null if no inner exception is specified.</param>
    public CertificateStoreException(string? message, Exception? innerException) : base(message, innerException)
    {
    }
}