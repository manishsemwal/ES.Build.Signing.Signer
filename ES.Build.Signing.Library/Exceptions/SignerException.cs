// <copyright file="SignerException.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Library;

using System;

/// <summary>
/// Common exception type for signing
/// </summary>
public class SignerException : Exception
{
    public SignerException() : base() { }
    public SignerException(string message) : base(message) { }
    public SignerException(string message, Exception inner) : base(message, inner) { }
}

