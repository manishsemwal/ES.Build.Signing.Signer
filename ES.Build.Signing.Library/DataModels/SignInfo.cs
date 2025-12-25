// <copyright file="SignInfo.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Library;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;
using System.Text.Json;
using System.Text.Json.Serialization;

/// <summary>
/// SignInfo class and data file
/// </summary>
public class SignInfo : IEquatable<SignInfo>
{
    /// <summary>
    /// Gets or sets the BinaryId of the file.
    /// </summary>
    public string? BinaryId { get; set; }

    /// <summary>
    /// Gets or sets the Hash of the BinaryId.
    /// </summary>
    public string? BinaryHash { get; set; }

    /// <summary>
    /// Gets or sets the authorization code used in signing.
    /// </summary>
    public string? CodeAuthorization { get; set; }

    /// <summary>
    /// Gets or sets the detached signature attribute.
    /// </summary>
    public bool? DetachedSignature { get; set; }

    /// <summary>
    // Gets or sets the signed file's metadata.
    /// </summary>
    public FileMetadata FileMetadata { get; set; }

    /// <summary>
    /// Gets or sets the list of Hashes of the signed file.
    /// </summary>
    public List<HashInfo>? Hash { get; set; }

    /// <summary>
    /// Gets the path to the file that is signed.
    /// </summary>
    [JsonIgnore]
    public string FileName => FileMetadata.FileName;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        //Ignore null values
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        WriteIndented = true
    };

    /// <summary>
    /// Gets or sets the command used for signing.
    /// </summary>
    public string? SigningCommand { get; set; }

    /// <summary>
    /// Gets or sets the signing type used.
    /// </summary>
    [DataMember]
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public SigningType SigningType { get; set; }

    /// <summary>
    /// Gets or sets the scenario used for signing.
    /// </summary>
    public string? SigningScenario { get; set; }

    /// <summary>
    /// Gets or sets the path to the signinfo file.
    /// </summary>
    [JsonIgnore]
    public string? SignInfoFilePath { get; set; }

    /// <summary>
    /// Gets or sets the serial number of the certificates used for signing.
    /// </summary>
    public List<string>? SerialNumber { get; set; }

    /// <summary>
    /// Constructor for SignInfo for deserialization
    /// </summary>
    public SignInfo()
    {
        FileMetadata = new FileMetadata(string.Empty);
    }

    /// <summary>
    /// Constructor for SignInfo
    /// </summary>
    /// <param name="signedFilePath">Path to the signed file</param>
    /// <exception cref="ArgumentNullException"></exception>
    public SignInfo(string signedFilePath)
    {
        ArgumentNullException.ThrowIfNull(signedFilePath);
        FileMetadata = new FileMetadata(signedFilePath);
    }

    /// <summary>
    /// Constructor for SignInfo
    /// </summary>
    /// <param name="fileMetadata">Metadata of the signed file</param>
    /// <exception cref="ArgumentNullException"></exception>
    public SignInfo(FileMetadata fileMetadata)
    {
        ArgumentNullException.ThrowIfNull(fileMetadata);
        FileMetadata = fileMetadata;
    }

    /// <summary>
    /// Constructor for unit tests
    /// </summary>
    /// <param name="signedFilePath">The file name.</param>
    /// <param name="binaryIdHash">A placeholder string to set the BinaryIdHash value with.</param>
    public SignInfo(string signedFilePath, string binaryIdHash) : this(signedFilePath)
    {
        BinaryHash = binaryIdHash;
    }

    /// <summary>
    /// Serializes SignInfo to a file as JSON.
    /// Retries with a new file path if there are any issues writing to the given path.
    /// original_path\file.signinfo -> original_path\GUID\file.signinfo
    /// </summary>
    /// <param name="signInfo">SignInfo obj to be serialized</param>
    /// <param name="fileInfo">Filepath to the save the serialized data</param>
    /// <exception cref="ArgumentNullException"></exception>
    public static void SerializeWithRetry(SignInfo signInfo, FileInfo fileInfo)
    {
        try
        {
            Serialize(signInfo, fileInfo);
        }
        catch (IOException)
        {
            // Append the GUID to the existing directory path
            string newPath = Path.Combine(fileInfo.DirectoryName, Guid.NewGuid().ToString(), fileInfo.Name);
            Serialize(signInfo, new FileInfo(newPath));
        }
    }

    /// <summary>
    /// Serializes SignInfo to a file as JSON
    /// </summary>
    /// <param name="signInfo">SignInfo obj to be serialized</param>
    /// <param name="fileInfo">Filepath to the save the serialized data</param>
    /// <exception cref="ArgumentNullException"></exception>
    public static void Serialize(SignInfo signInfo, FileInfo fileInfo)
    {
        ArgumentNullException.ThrowIfNull(signInfo);
        ArgumentNullException.ThrowIfNull(fileInfo);

        //creates directory if it doesn't exist
        fileInfo.Directory.Create();

        using FileStream writer = RetryFileHelper.OpenWrite(fileInfo.FullName, Log.InfoTelemetry);
        // Truncate the file stream before writing new content to avoid stale data.
        writer.SetLength(0);

        // Use JSON Serializer
        JsonSerializer.Serialize(writer, signInfo, JsonOptions);
    }

    /// <summary>
    /// Serializes SignInfo to a string as JSON
    /// </summary>
    /// <param name="signInfo">SignInfo obj to be serialized</param>
    /// <returns>JSON string of SignInfo</returns>
    /// <exception cref="ArgumentNullException"></exception>
    public static string Serialize(SignInfo signInfo)
    {
        ArgumentNullException.ThrowIfNull(signInfo);

        // Use JSON Serializer
        return JsonSerializer.Serialize(signInfo, JsonOptions);
    }

    /// <summary>
    /// Deserializes SignInfo from a JSON string
    /// </summary>
    /// <param name="jsonString">JSON string representation of SignInfo</param>
    /// <returns>Deserialized SignInfo object on Success</returns>
    /// <exception cref="ArgumentNullException"></exception>
    public static SignInfo? Deserialize(string jsonString)
    {
        return string.IsNullOrWhiteSpace(jsonString)
            ? throw new ArgumentNullException(nameof(jsonString))
            : JsonSerializer.Deserialize<SignInfo>(jsonString);
    }

    /// <summary>
    /// Deserializes SignInfo from a file
    /// </summary>
    /// <param name="fileInfo">File containing the JSON representation of SignInfo</param>
    /// <returns>Deserialized SignInfo object on Success</returns>
    public static SignInfo? Deserialize(FileInfo fileInfo)
    {
        string? jsonString = ResourceHelper.Exists(fileInfo.FullName) ? ResourceHelper.ReadAllText(fileInfo.FullName) : RetryFileHelper.ReadAllText(fileInfo.FullName);

        return string.IsNullOrWhiteSpace(jsonString) ? null : JsonSerializer.Deserialize<SignInfo>(jsonString);
    }

    public override bool Equals(object? obj)
    {
        return obj is not null and SignInfo && Equals((SignInfo)obj);
    }

    /// <summary>
    /// Compares SignInfo for equality
    /// </summary>
    /// <param name="other">SignInfo obj to compare</param>
    /// <returns>True if equal</returns>
    public bool Equals(SignInfo? other)
    {
        if (other is null)
        {
            return false;
        }

        // Compare the properties
        bool result =
            FileMetadata.Equals(other.FileMetadata) &&
            SigningScenario == other.SigningScenario &&
            SigningCommand == other.SigningCommand &&
            DetachedSignature == other.DetachedSignature &&
            BinaryId == other.BinaryId &&
            BinaryHash == other.BinaryHash &&
            CodeAuthorization == other.CodeAuthorization &&
            SigningType == other.SigningType &&
            AreListsEqual(SerialNumber, other.SerialNumber) &&
            AreListsEqual(Hash, other.Hash);

        return result;
    }

    /// <summary>
    /// Gets the hash code for the SignInfo.
    /// </summary>
    /// <returns>Hash code of the object</returns>
    public override int GetHashCode()
    {
        int hashCode = HashCode.Combine(FileMetadata.FileName, SigningScenario, SigningCommand, DetachedSignature, BinaryId, BinaryHash, CodeAuthorization, SigningType);
        hashCode = HashCode.Combine(hashCode, FileMetadata, SerialNumber, Hash);
        return hashCode;
    }

    /// <summary>
    /// Compares two lists for equality
    /// </summary>
    /// <typeparam name="T"></typeparam>
    /// <param name="list1">First List</param>
    /// <param name="list2">Second List</param>
    /// <returns>true if equal; otherwise false</returns>
    private static bool AreListsEqual<T>(List<T>? list1, List<T>? list2)
    {
        return (list1 is null && list2 is null) || (list1 is not null && list2 is not null && Enumerable.SequenceEqual(list1, list2));
    }

}