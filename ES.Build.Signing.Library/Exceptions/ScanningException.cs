// <copyright file="ScanningException.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Library;

using System;

/// <summary>
/// Common exception type for signing
/// </summary>
public class ScanningException : Exception
{
    /// <summary>
    /// Error code for the exception
    /// </summary>
    public ErrorCodes ErrorCodes { get; set; }

    public ScanningException() : base() { }
    public ScanningException(string message) : base(message) { }
    public ScanningException(string message, Exception inner) : base(message, inner) { }

    public ScanningException(string message, ErrorCodes errorCode) : base(message)
    {
        ErrorCodes = errorCode;
    }
}

