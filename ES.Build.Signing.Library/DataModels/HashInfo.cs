// <copyright file="HashInfo.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Library;

using System;
using System.Security.Cryptography;

/// <summary>
/// HashInfo class to represent the hashing information
/// </summary>
public class HashInfo: IEquatable<HashInfo>
{
    /// <summary>
    /// Gets or sets the type of the hash like SHA256, SHA512 etc.
    /// </summary>
    public string HashType { get; set; }

    /// <summary>
    /// Gets or sets the associated hash value
    /// </summary>
    public string HashValue { get; set; }

    /// <summary>
    /// Constructor for the hash info
    /// </summary>
    /// <param name="hashType">Hash algorithm</param>
    /// <param name="hashValue">Hash value</param>
    public HashInfo(string hashType, string hashValue)
    {
        HashType = hashType;
        HashValue = hashValue;
    }

    /// <summary>
    /// Get the hash code of the object
    /// </summary>
    /// <returns>HashCode of the object</returns>
    public override int GetHashCode()
    {
        string hashBase = HashType + HashValue;
        return string.IsNullOrEmpty(hashBase) ? 0 : hashBase.GetHashCode();
    }

    /// <summary>
    /// Compare the hash info
    /// </summary>
    /// <param name="other"></param>
    /// <returns></returns>
    public bool Equals(HashInfo? other)
    {
        return GetHashCode() == other?.GetHashCode();
    }

    // override object.Equals
    public override bool Equals(object obj)
    {
        if (obj == null || GetType() != obj.GetType())
        {
            return false;
        }

        return obj is HashInfo objS && Equals(objS);
    }


    /// <summary>
    /// Get the hash info of the file
    /// </summary>
    /// <param name="fileInfo">File to be hashed</param>
    /// <param name="hashAlgo">Hash Algorithm to be used</param>
    /// <returns></returns>
    public static HashInfo GetHashInfo(FileInfo fileInfo, HashAlgorithm hashAlgo)
    {
        using FileStream stream = fileInfo.OpenRead();
        byte[] fullFileHash = hashAlgo.ComputeHash(stream);
        return new HashInfo(hashAlgo.GetType().BaseType.Name, Convert.ToBase64String(fullFileHash));
    }

    /// <summary>
    /// Get the hash of the data
    /// </summary>
    /// <param name="data"> Data to be hashed</param>
    /// <param name="hashAlgo">Hash Algorithm to be used</param>
    /// <returns></returns>
    public static HashInfo GetHashInfo(string data, HashAlgorithm hashAlgo)
    {
        byte[] hash = hashAlgo.ComputeHash(System.Text.Encoding.Unicode.GetBytes(data));
        return new HashInfo(hashAlgo.GetType().BaseType.Name, Convert.ToBase64String(hash));
    }
}
