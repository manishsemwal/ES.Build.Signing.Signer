// <copyright file="CertificateGenerationException.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Certificates.Exceptions;

/// <summary>
/// Exception thrown when there is an error during certificate generation.
/// </summary>
public class CertificateGenerationException : Exception
{
    /// <summary>
    /// Constructor for CertificateGenerationException.
    /// </summary>
    public CertificateGenerationException()
    {
    }

    /// <summary>
    /// Constructor for CertificateGenerationException with message.
    /// </summary>
    /// <param name="message"></param>
    public CertificateGenerationException(string? message) : base(message)
    {
    }

    /// <summary>
    /// Constructor for CertificateGenerationException with message and inner exception.
    /// </summary>
    /// <param name="message"></param>
    /// <param name="innerException"></param>
    public CertificateGenerationException(string? message, Exception? innerException) : base(message, innerException)
    {
    }
}