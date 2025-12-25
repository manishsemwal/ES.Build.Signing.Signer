// <copyright file="SignerInitializationException.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace SigningContractsCommon;

/// <summary>
/// Common exception type for issues involving initialization of an ICoseSigner
/// </summary>
public class SignerInitializationException : Exception
{
    /// <summary>
    /// Creates a new <see cref="SignerInitializationException"/>.
    /// </summary>
    public SignerInitializationException() : base() { }

    /// <summary>
    /// Creates a new <see cref="SignerInitializationException"/>.
    /// </summary>
    /// <param name="message">The intended message.</param>
    public SignerInitializationException(string message) : base(message) { }

    /// <summary>
    /// Creates a new <see cref="SignerInitializationException"/>.
    /// </summary>
    /// <param name="message">The intended message.</param>
    /// <param name="inner">The inner <see cref="Exception"/> which is the underlying cause for this exception.</param>
    public SignerInitializationException(string message, Exception inner) : base(message, inner) { }
}

