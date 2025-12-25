// <copyright file="SignerWrapperException.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Library.OemCabResign;

/// <summary>
/// SignerWrapper tool wrapper exception.
/// </summary>
public class SignerWrapperException : Exception
{
    /// <summary>
    /// Initializes a new instance of the <see cref="SignerWrapperException"/> class.
    /// </summary>
    public SignerWrapperException() { }

    /// <summary>
    /// Initializes a new instance of the <see cref="SignerWrapperException"/> class.
    /// </summary>
    /// <param name="message">Exception message</param>
    public SignerWrapperException(string message) : base(message) { }

    /// <summary>
    /// Initializes a new instance of the <see cref="SignerWrapperException"/> class.
    /// </summary>
    /// <param name="message">Exception message</param>
    /// <param name="inner">Type of exception</param>
    public SignerWrapperException(string message, Exception inner) : base(message, inner) { }
}