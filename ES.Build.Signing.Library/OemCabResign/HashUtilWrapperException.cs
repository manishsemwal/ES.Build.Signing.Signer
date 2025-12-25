// <copyright file="HashUtilWrapperException.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Library.OemCabResign;

/// <summary>
/// HashUtil tool wrapper exception.
/// </summary>
public class HashUtilWrapperException : Exception
{
    /// <summary>
    /// Initializes a new instance of the <see cref="HashUtilWrapperException"/> class.
    /// </summary>
    public HashUtilWrapperException() { }

    /// <summary>
    /// Initializes a new instance of the <see cref="HashUtilWrapperException"/> class.
    /// </summary>
    /// <param name="message">Exception message</param>
    public HashUtilWrapperException(string message) : base(message) { }

    /// <summary>
    /// Initializes a new instance of the <see cref="HashUtilWrapperException"/> class.
    /// </summary>
    /// <param name="message">Exception message</param>
    /// <param name="inner">Type of exception</param>
    public HashUtilWrapperException(string message, Exception inner) : base(message, inner) { }
}