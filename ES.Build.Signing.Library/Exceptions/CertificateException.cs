// <copyright file="CertificateException.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Library;

using System;

/// <summary>
/// A common exception for certificates
/// </summary>
public class CertificateException : Exception
{
    /// <summary>
    /// Initializes a new instance of the <see cref="CertificateException"/> class.
    /// </summary>
    public CertificateException() : base()
    {
        // Intentionally left blank
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="CertificateException"/> class.
    /// </summary>
    /// <param name="message">The message</param>
    public CertificateException(string message) : base(message)
    {
        // Intentionally left blank
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="CertificateException"/> class.
    /// </summary>
    /// <param name="inner">Inner exception</param>
    /// <param name="message">The message</param>
    public CertificateException(string message, Exception inner) : base(message, inner)
    {
        // Intentionally left blank
    }
}