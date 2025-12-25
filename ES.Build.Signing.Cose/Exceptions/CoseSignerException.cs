// <copyright file="CoseSignerException.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Cose.Exceptions;

/// <summary>
/// Common exception type for signing with an ICoseSigner
/// </summary>
public class CoseSignerException : Exception
{
    /// <summary>
    /// Creates a new <see cref="CoseSignerException"/>.
    /// </summary>
    public CoseSignerException() : base() { }

    /// <summary>
    /// Creates a new <see cref="CoseSignerException"/>.
    /// </summary>
    /// <param name="message">The intended message.</param>
    public CoseSignerException(string message) : base(message) { }

    /// <summary>
    /// Creates a new <see cref="CoseSignerException"/>.
    /// </summary>
    /// <param name="message">The intended message.</param>
    /// <param name="inner">The inner <see cref="Exception"/> which is the underlying cause for this exception.</param>
    public CoseSignerException(string message, Exception inner) : base(message, inner) { }
}