// <copyright file="Utilities.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

// Ignore Spelling: Appx

namespace ES.Build.Signing.Library;

using System.IO.Compression;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Xml.Linq;

/// <summary>
/// Contains utility methods.
/// </summary>
internal static class Utilities
{
    /// <summary>
    /// Generate unique temp file name
    /// </summary>
    /// <returns>The unique temp file name</returns>
    public static string GenerateUniqueTempFilePath()
    {
        string fileName = Path.GetRandomFileName();
        string machineSpecificDirectoryPath = Path.Combine(Variables.Temp ?? Path.GetTempPath(), Variables.SessionGuid.ToString("N"));
        Directory.CreateDirectory(machineSpecificDirectoryPath);
        return Path.Combine(machineSpecificDirectoryPath, fileName);
    }

    /// <summary>
    /// Generate timestamped folder under <temppath>\signing.
    /// </summary>
    /// <returns>Temp folder with timestamp under <temppath>\signing.</returns>
    public static string GenerateSigningTempTimestampedFolder()
    {
        string timestamp = DateTime.Now.ToString("yyyyMMdd-HHmmss");
        string tempFolderPath = Path.Combine(Variables.Temp ?? Path.GetTempPath(), "signing", timestamp);
        Directory.CreateDirectory(tempFolderPath);
        return tempFolderPath;
    }

    /// <summary>
    /// Get the alias for signing option with "signing." prefix from the aliases property attribute.
    /// </summary>
    /// <param name="propertyInfo">The property info whose attribute is read.</param>
    /// <returns>Alias starting with "signing."</returns>
    public static string? GetSigningOptionAliasFromPropertyAttribute(this PropertyInfo propertyInfo)
    {
        AliasesAttribute? aliasesAttribute = propertyInfo.GetCustomAttribute<AliasesAttribute>();
        return aliasesAttribute?.Names.FirstOrDefault(n => n.StartsWith("signing.", StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Read tool definition files and return command string for the given symbolic name.
    /// </summary>
    /// <param name="toolDefinitionsPath">Path to the tool definition files.</param>
    /// <param name="symbolicName">Symbolic name of the tool.</param>
    /// <returns>Command string for the given symbolic name.</returns>
    public static string? GetToolCommandString(string? toolDefinitionsPath, string? symbolicName)
    {
        string? toolDefinitionPath = GetToolDefinitionFile(toolDefinitionsPath, symbolicName);
        return toolDefinitionPath is not null ?
                Environment.ExpandEnvironmentVariables(RetryFileHelper.ReadAllText(toolDefinitionPath, Log.InfoTelemetry)) :
                null;
    }

    /// <summary>
    /// Check if the tool definition file exists.
    /// </summary>
    /// <param name="toolDefinitionsPath">Path to the tool definition files.</param>
    /// <param name="symbolicName">Symbolic name of the tool.</param>
    /// <returns>true if the tool definition file exists; false otherwise.</returns>
    public static bool ToolDefinitionFileExists(string? toolDefinitionsPath, string? symbolicName)
    {
        return GetToolDefinitionFile(toolDefinitionsPath, symbolicName) is not null;
    }

    /// <summary>
    /// Check if the tool definitions path is valid.
    /// </summary>
    /// <param name="toolDefinitionsPath">Path where the tool definition files are placed.</param>
    /// <returns>true if the toolDefinitionsPath is valid; false otherwise.</returns>
    public static bool HasToolDefinitions(string? toolDefinitionsPath)
    {
        return !string.IsNullOrWhiteSpace(toolDefinitionsPath) && Directory.Exists(toolDefinitionsPath);
    }

    private static string? GetToolDefinitionFile(string? toolDefinitionsPath, string? symbolicName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(symbolicName, nameof(symbolicName));

        if (HasToolDefinitions(toolDefinitionsPath) is false)
        {
            return null;
        }

        string toolDefinitionPath = Path.Combine(toolDefinitionsPath, $"{symbolicName}.txt");
        return RetryFileHelper.FileExists(toolDefinitionPath) ? toolDefinitionPath : null;
    }

    /// <summary>
    /// Map of supported hash methods in appx files.
    /// </summary>
    public static Dictionary<string, HashAlgorithmName> AppxSupportedHashIdMap = new(StringComparer.InvariantCultureIgnoreCase)
    {
        [@"http://www.w3.org/2001/04/xmlenc#sha256"] = HashAlgorithmName.SHA256,
        [@"http://www.w3.org/2001/04/xmldsig-more#sha384"] = HashAlgorithmName.SHA384,
        [@"http://www.w3.org/2001/04/xmlenc#sha512"] = HashAlgorithmName.SHA512
    };

    private static HashSet<string> IxPackageExtensions { get; } = new()
    {
        ".appx",
        ".appxbundle",
        ".msix",
        ".msixbundle"
    };

    private static string AppxBlockMapFileName { get; } = "AppxBlockMap.xml";
    private static string AppxHashMethodAttributeName { get; } = "HashMethod";

    /// <summary>
    /// Returns true if the file has an appx/msix extension.
    /// </summary>
    /// <param name="filePath"></param>
    /// <returns></returns>
    public static bool HasIxPackageExtension(string filePath)
        => IxPackageExtensions.TryGetValue(Path.GetExtension(filePath).ToLower(), out _);

    /// <summary>
    /// Attempts to get the hash method used in an appx/msix-style package.
    /// </summary>
    /// <param name="file"></param>
    /// <param name="hashMethod"></param>
    /// <returns>True if successfully extracted appx hash method</returns>
    public static bool TryGetIxPackageHash(string file, out HashAlgorithmName? hashMethod)
    {
        hashMethod = null;

        // return false if not an appx file
        if (!HasIxPackageExtension(file))
        {
            return false;
        }

        try
        {
            // See for schema:
            // https://learn.microsoft.com/en-us/uwp/schemas/blockmapschema/element-blockmap#remarks
            using ZipArchive archive = ZipFile.OpenRead(file);
            ZipArchiveEntry? manifest = archive.GetEntry(AppxBlockMapFileName);
            if (manifest == null)
            {
                throw new InvalidDataException($"Could not find {AppxBlockMapFileName} in the appx file.");
            }
            using var stream = manifest.Open();
            XDocument doc = XDocument.Load(stream);
            XAttribute hashMethodAttribute =
                doc.Root.Attributes()
                    .FirstOrDefault(e => e.Name.LocalName.EqualsIgnoreCase(AppxHashMethodAttributeName));

            if (hashMethodAttribute != null)
            {
                hashMethod = AppxSupportedHashIdMap[hashMethodAttribute.Value];
                return true;
            }
            else
            {
                throw new InvalidDataException($"Could not find {AppxHashMethodAttributeName} attribute in {AppxBlockMapFileName}");
            }
        }
        catch (Exception ex)
        {
            Log.Warning($"Could not extract hash information from {file}, defaulting to {hashMethod}\n{ex}");
            return false;
        }
    }

    /// <summary>
    /// Compute a SHA-256 hash and return it as a hexadecimal string.
    /// </summary>
    /// <param name="input">Input string to compute hash.</param>
    /// <returns>Hash of input string as hexadecimal string.</returns>
    public static string ComputeSha256HashHex(string input)
    {
        byte[] hash = SHA256.HashData(Encoding.Unicode.GetBytes(input.ToLowerInvariant()));
        return hash.ToStringWithoutDashes();
    }

    /// <summary>
    /// Get relative path from level in a dir path.
    /// </summary>
    /// <param name="fullPath">Full path.</param>
    /// <param name="rootPath">Root path that needs to be trimmed.</param>
    /// <returns>Extracted relative path.</returns>
    public static string? GetRelativePath(string? fullPath, string? rootPath)
    {
        return !string.IsNullOrWhiteSpace(fullPath) && !string.IsNullOrWhiteSpace(rootPath) && fullPath.StartsWith(rootPath, StringComparison.OrdinalIgnoreCase)
            ? fullPath.Substring(rootPath.Length).Trim(Path.DirectorySeparatorChar)
            : null;
    }
}