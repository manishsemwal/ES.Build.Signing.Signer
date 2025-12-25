// <copyright file="Inf2CatWrapperException.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Library.OemCabResign;

/// <summary>
/// Inf2Cat tool wrapper exception.
/// </summary>
public class Inf2CatWrapperException : Exception
{
    /// <summary>
    /// Initializes a new instance of the <see cref="Inf2CatWrapperException"/> class.
    /// </summary>
    public Inf2CatWrapperException() { }

    /// <summary>
    /// Initializes a new instance of the <see cref="Inf2CatWrapperException"/> class.
    /// </summary>
    /// <param name="message">Exception message</param>
    public Inf2CatWrapperException(string message) : base(message) { }

    /// <summary>
    /// Initializes a new instance of the <see cref="Inf2CatWrapperException"/> class.
    /// </summary>
    /// <param name="message">Exception message</param>
    /// <param name="inner">Type of exception</param>
    public Inf2CatWrapperException(string message, Exception inner) : base(message, inner) { }
}