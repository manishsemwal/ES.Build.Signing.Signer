// <copyright file="TestHelper.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.CatalogHelper.Tests;

using System;
using System.Security.Cryptography;

/// <summary>
/// Helper class for tests.
/// </summary>
internal static class TestHelper
{
    /// <summary>
    /// Computes the SHA1 hash of a file and returns it as a hexadecimal string.
    /// </summary>
    /// <param name="filePath">The path to the file.</param>
    /// <returns>The SHA1 hash of the file as a hexadecimal string.</returns>
    internal static string ComputeSha1Hex(string filePath)
    {
        byte[] inputBytes = File.ReadAllBytes(filePath);
        byte[] hashBytes = SHA1.HashData(inputBytes);
        return BitConverter.ToString(hashBytes).Replace("-", string.Empty);
    }

    /// <summary>
    /// Computes the SHA256 hash of a file and returns it as a hexadecimal string.
    /// </summary>
    /// <param name="filePath">The path to the file.</param>
    /// <returns>The SHA256 hash of the file as a hexadecimal string.</returns>
    internal static string ComputeSha256Hex(string filePath)
    {
        byte[] inputBytes = File.ReadAllBytes(filePath);
        byte[] hashBytes = SHA256.HashData(inputBytes);
        return BitConverter.ToString(hashBytes).Replace("-", string.Empty);
    }
}
