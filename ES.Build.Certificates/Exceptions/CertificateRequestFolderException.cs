// <copyright file="CertificateRequestFolderException.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Certificates.Exceptions;

/// <summary>
/// Represents errors that occur when accessing or processing a certificate request folder.
/// </summary>
/// <remarks>This exception is typically thrown when an operation involving a certificate request folder fails due
/// to invalid paths, missing files, or access issues. Catch this exception to handle errors specific to certificate
/// request folder operations separately from other exceptions.</remarks>
public class CertificateRequestFolderException : Exception
{
    /// <summary>
    /// Constructor for CertificateRequestFolderException.
    /// </summary>
    public CertificateRequestFolderException()
    {
    }

    /// <summary>
    /// Initializes a new instance of the CertificateRequestFolderException class with a specified error message.
    /// </summary>
    /// <param name="message">The message that describes the error. This value can be null.</param>
    public CertificateRequestFolderException(string? message) : base(message)
    {
    }

    /// <summary>
    /// Initializes a new instance of the CertificateRequestFolderException class with a specified error message
    /// </summary>
    /// <param name="message"></param>
    /// <param name="innerException"></param>
    public CertificateRequestFolderException(string? message, Exception? innerException) : base(message, innerException)
    {
    }
}