// <copyright file="PkitaCertificateSubmissionException.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Certificates.Exceptions;

/// <summary>
/// Custom exception for errors that occur during PKITA certificate submission.
/// </summary>
public class PkitaCertificateSubmissionException : Exception
{
    /// <summary>
    /// Initializes a new instance of the <see cref="PkitaCertificateSubmissionException"/> class.
    /// </summary>
    public PkitaCertificateSubmissionException()
    {
    }

    /// <summary>
    /// Initializes a new instance of the PkitaCertificateSubmissionException class with a specified error message.
    /// </summary>
    /// <param name="message">The message that describes the error, or null to use the default error message.</param>
    public PkitaCertificateSubmissionException(string? message) : base(message)
    {
    }

    /// <summary>
    /// Initializes a new instance of the PkitaCertificateSubmissionException class with a specified error message and a
    /// reference to the inner exception that is the cause of this exception.
    /// </summary>
    /// <param name="message">The message that describes the error, or null to use the default error message.</param>
    /// <param name="innerException">The exception that is the cause of the current exception, or null if no inner exception is specified.</param>
    public PkitaCertificateSubmissionException(string? message, Exception? innerException) : base(message, innerException)
    {
    }
}
