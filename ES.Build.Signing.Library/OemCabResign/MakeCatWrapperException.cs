// <copyright file="MakeCatWrapperException.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Library.OemCabResign;

/// <summary>
/// MakeCat tool wrapper exception.
/// </summary>
public class MakeCatWrapperException : Exception
{
    /// <summary>
    /// Initializes a new instance of the <see cref="MakeCatWrapperException"/> class.
    /// </summary>
    public MakeCatWrapperException() { }

    /// <summary>
    /// Initializes a new instance of the <see cref="MakeCatWrapperException"/> class.
    /// </summary>
    /// <param name="message">Exception message</param>
    public MakeCatWrapperException(string message) : base(message) { }

    /// <summary>
    /// Initializes a new instance of the <see cref="MakeCatWrapperException"/> class.
    /// </summary>
    /// <param name="message">Exception message</param>
    /// <param name="inner">Type of exception</param>
    public MakeCatWrapperException(string message, Exception inner) : base(message, inner) { }
}