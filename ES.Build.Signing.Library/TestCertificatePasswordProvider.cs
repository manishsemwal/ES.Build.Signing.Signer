// <copyright file="TestCertificatePasswordProvider.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Library;

using System;
using System.Security.Cryptography;

/// <summary>
/// A class defining a TestCertificatePasswordProvider
/// </summary>
public sealed class TestCertificatePasswordProvider
{
    private const int RawPasswordByteArraySize = 64;

    /// <summary>
    /// Generates a cryptographically randomized password string
    /// </summary>
    /// <returns>A password string</returns>
    public static string GeneratePasswordString()
    {
        using RandomNumberGenerator rngCrypto = RandomNumberGenerator.Create();
        byte[] rawPassword = new byte[RawPasswordByteArraySize];
        rngCrypto.GetBytes(rawPassword);
        string passwordString = Convert.ToBase64String(rawPassword);

        return passwordString;
    }
}