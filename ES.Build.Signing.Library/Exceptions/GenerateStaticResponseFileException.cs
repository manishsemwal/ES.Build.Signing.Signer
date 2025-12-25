// <copyright file="GenerateStaticResponseFileException.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Library;

using System;

/// <summary>
/// Exception type for <see cref="GenerateStaticResponseFileCommand"/>
/// </summary>
public class GenerateStaticResponseFileException : Exception
{
    /// <summary>
    /// Initializes a new instance of the <see cref="GenerateStaticResponseFileException"/> class.
    /// </summary>
    public GenerateStaticResponseFileException() : base() { }

    /// <summary>
    /// Initializes a new instance of the <see cref="GenerateStaticResponseFileException"/> class.
    /// </summary>
    /// <param name="message">Exception message</param>
    public GenerateStaticResponseFileException(string message) : base(message) { }

    /// <summary>
    /// Initializes a new instance of the <see cref="GenerateStaticResponseFileException"/> class.
    /// </summary>
    /// <param name="message">Exception message</param>
    /// <param name="innerException">Inner exception</param>
    public GenerateStaticResponseFileException(string message, Exception innerException) : base(message, innerException) { }
}