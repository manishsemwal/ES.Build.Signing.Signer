// <copyright file="SignResult.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Cose;
using System;

/// <summary>
/// Represents the result of a signing operation.
/// </summary>
/// <remarks>TODO: We should create a dedicated types lib and put this in there</remarks>
/// <param name="signedData"></param>
public class SignResult(ReadOnlyMemory<byte>? signedData = null)
{
    /// <summary>
    /// The signed data.
    /// </summary>
    public ReadOnlyMemory<byte>? SignedData { get; } = signedData;

    /// <summary>
    /// Indicates whether the signing operation was successful.
    /// </summary>
    public bool IsSuccess { get; set; }

    /// <summary>
    /// The exception that occurred during the signing operation, if any.
    /// </summary>
    public Exception? Exception { get; set; }
}
