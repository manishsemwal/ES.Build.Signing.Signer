// <copyright file="PackageSignToolWrapperException.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Library.OemCabResign;

/// <summary>
/// PackageSignTool wrapper exception.
/// </summary>
public class PackageSignToolWrapperException : Exception
{
    /// <summary>
    /// Initializes a new instance of the <see cref="PackageSignToolWrapperException"/> class.
    /// </summary>
    public PackageSignToolWrapperException() { }

    /// <summary>
    /// Initializes a new instance of the <see cref="PackageSignToolWrapperException"/> class.
    /// </summary>
    /// <param name="message">Exception message</param>
    public PackageSignToolWrapperException(string message) : base(message) { }

    /// <summary>
    /// Initializes a new instance of the <see cref="PackageSignToolWrapperException"/> class.
    /// </summary>
    /// <param name="message">Exception message</param>
    /// <param name="inner">Type of exception</param>
    public PackageSignToolWrapperException(string message, Exception inner) : base(message, inner) { }
}