// <copyright file="SignatureVerificationFailedException.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Library;

using System;

/// <summary>
/// Exception thrown when a signature block is not found in the script file.
/// </summary>
public class SignatureVerificationFailedException : Exception
{
    /// <summary>
    /// Initializes a new instance of the <see cref="SignatureVerificationFailedException"/> class.
    /// </summary>
    public SignatureVerificationFailedException() { }

    /// <summary>
    /// Initializes a new instance of the <see cref="SignatureVerificationFailedException"/> class with a specified error message.
    /// </summary>
    /// <param name="message">The message that describes the error.</param>
    public SignatureVerificationFailedException(string message) : base(message) { }

    /// <summary>
    /// Initializes a new instance of the <see cref="SignatureVerificationFailedException"/> class
    /// with a specified error message and a reference to the inner exception that is the cause of this exception.
    /// </summary>
    /// <param name="message">The message that describes the error.</param>
    /// <param name="inner">The exception that is the cause of the current exception.</param>
    public SignatureVerificationFailedException(string message, Exception inner) : base(message, inner) { }
}