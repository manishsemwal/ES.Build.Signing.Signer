// <copyright file="ResourceHelper.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Data;

using System;
using System.Reflection;

/// <summary>
/// Class used to access SigningData resources
/// </summary>
public static class ResourceHelper
{
    /// <summary>
    /// The assembly name prefix for the resource files.
    /// </summary>
    private const string AssemblyNamePrefix = "ES.Build.Signing.Data.";

    /// <summary>
    /// Collection of prefixes for embedded resources in ES.Build.Signing.Data assembly.
    /// </summary>
    private static readonly string[] ResourcePrefixes = { "Policy.", "Scenarios.", "Scenarios.CertificateInfo.", "ESRPConfig.cops.", "ESRPConfig.authcerts.", string.Empty };

    /// <summary>
    /// The executing assembly
    /// </summary>
    private static readonly Assembly ExecutingAssembly = Assembly.GetExecutingAssembly();

    /// <summary>
    /// Used to cache the manifest resource names
    /// </summary>
    private static HashSet<string>? ManifestResourceNameCache;

    /// <summary>
    /// True if a manifest resource exists; otherwise false
    /// </summary>
    /// <param name="resourcePath">The resource path which is the same name as found in the ES.Build.Signing.Data csproj</param>
    /// <exception cref="ArgumentException"></exception>
    public static bool Exists(string? resourcePath)
    {
        if (string.IsNullOrWhiteSpace(resourcePath))
        {
            throw new ArgumentException($"Invalid resource path '{resourcePath}'", nameof(resourcePath));
        }

        ManifestResourceNameCache ??= CreateManifestResourceNameCache();
        string formattedResourceName = FormatResourcePath(resourcePath);

        return ManifestResourceNameCache.Contains(formattedResourceName);
    }

    /// <summary>
    /// Gets the file name of the manifest resource
    /// </summary>
    /// <param name="resourceName">The resource name</param>
    /// <returns>The file name of the resource; null if the associated resource doesn't exist.</returns>
    /// <exception cref="ArgumentException" />
    public static string? GetFileName(string? resourceName)
    {
        if (string.IsNullOrWhiteSpace(resourceName))
        {
            throw new ArgumentException($"Invalid resource name '{resourceName}'", nameof(resourceName));
        }

        string? result = null;

        // This is a full path and not the resource path like d:\os\temp\3rdParty.xml
        string formattedResourceName = Environment.ExpandEnvironmentVariables(resourceName);
        if (Path.IsPathRooted(formattedResourceName))
        {
            return Path.GetFileName(formattedResourceName);
        }

        // Format the resource name in case it has slashes instead of dots
        // and make it fully qualified name so we can do an exists check
        // Example Scenarios.CertificateInfo.3rdParty.xml or Scenarios\CertificateInfo\3rdParty.xml
        formattedResourceName = FormatResourcePath(resourceName);
        if (Exists(formattedResourceName))
        {
            // Split the resource name up into parts
            string[] splitResourceName = formattedResourceName.Split('.');
            if (splitResourceName.Length > 2)
            {
                // Get the last two parts of the resource name, this should be the [filename].[extension]
                result = string.Join('.', splitResourceName.TakeLast(2));
            }
        }

        // This might just be the file name like 3rdParty.xml
        result ??= Path.GetFileName(resourceName);

        return result;
    }

    /// <summary>
    /// Gets the names of all the resources in this assembly
    /// </summary>
    /// <returns>The names of all the resources in this assembly</returns>
    public static string[] GetManifestResourceNames()
    {
        ManifestResourceNameCache ??= CreateManifestResourceNameCache();
        return [.. ManifestResourceNameCache];
    }

    /// <summary>
    /// Read all text for a given resource path
    /// </summary>
    /// <param name="resourcePath">The case sensitive resource path. This is the projects EmbeddedResource item in the
    /// csproj after marking a file as embeddedResource, example Data\Scenarios\3rdParty.xml</param>
    /// <returns>The embedded resources file contents</returns>
    public static string? ReadAllText(string? resourcePath)
    {
        if (string.IsNullOrWhiteSpace(resourcePath))
        {
            throw new ArgumentException($"Invalid resource path '{resourcePath}'", nameof(resourcePath));
        }

        using Stream stream = GetResourceStream(resourcePath);
        using StreamReader streamReader = new(stream);
        return streamReader.ReadToEnd();
    }

    /// <summary>
    /// Reads all the text from the resource if it exists first, otherwise it tries to read from the file.
    /// </summary>
    /// <param name="path">The path to the resource or file</param>
    /// <returns>The content of the resource or file, or null if none exist</returns>
    public static string? ReadAllTextFromResourceOrFile(string? path)
    {
        if (Exists(path) is true)
        {
            return ReadAllText(path);
        }

        if(RetryFileHelper.FileExists(path) is true)
        {
            return RetryFileHelper.ReadAllText(path);
        }

        throw new FileNotFoundException($"Resource or file not found: '{path}'", path);
    }

    /// <summary>
    /// Converts file path to embedded resource path.
    /// </summary>
    /// <param name="filePath">File path to be converted.</param>
    /// <returns>resource path if successful; null otherwise.</returns>
    public static string? ConvertFilePathToResourcePath(string? filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            return null;
        }

        string? fileName = GetFileName(filePath);
        if (!string.IsNullOrWhiteSpace(fileName))
        {
            foreach (string resourcePrefix in ResourcePrefixes)
            {
                string resourcePath = $"{resourcePrefix}{fileName}";
                if (Exists(resourcePath))
                {
                    return resourcePath;
                }
            }
        }

        return null;
    }

    /// <summary>
    /// Read all content of the file as System.IO.Stream for a given resource path.
    /// </summary>
    /// <param name="resourcePath">The resource path. This is the projects EmbeddedResource item in the
    /// csproj after marking a file as embeddedResource, example Data\Scenarios\3rdParty.xml</param>
    /// <returns>The embedded resources file contents as stream.</returns>
    /// <exception cref="FileNotFoundException">Throws FileNotFoundException if the given resource is not found</exception>
    private static Stream GetResourceStream(string resourcePath)
    {
        ManifestResourceNameCache ??= CreateManifestResourceNameCache();
        string formattedPath = FormatResourcePath(resourcePath);
        Stream? stream = null;
        if (ManifestResourceNameCache.TryGetValue(formattedPath, out string caseSensitiveResourcePath))
        {
            stream = ExecutingAssembly.GetManifestResourceStream(caseSensitiveResourcePath);
        }

        return stream ??
            throw new FileNotFoundException($"{ExecutingAssembly.GetName().Name}: Unable to load resource, verify the path to the resource '{resourcePath}' is correct and property EmbeddedResource is set");
    }

    /// <summary>
    /// Get resource names and initialize the cache with OrdinalIgnoreCase string comparer.
    /// </summary>
    /// <returns>Set of embedded resource names.</returns>
    private static HashSet<string> CreateManifestResourceNameCache() =>
        new(ExecutingAssembly.GetManifestResourceNames(), StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Formats the resource path
    /// Replaces \ with . which is the native resource format
    /// Adds namespace to the prefix if missing
    /// </summary>
    /// <param name="resourcePath">The resource path to format</param>
    /// <returns>The formatted resource path</returns>
    private static string FormatResourcePath(string resourcePath)
    {
        string formattedPath = resourcePath.StartsWith(AssemblyNamePrefix, StringComparison.InvariantCultureIgnoreCase)
            ? resourcePath
            : $"{AssemblyNamePrefix}{resourcePath}";

        return formattedPath.Replace('\\', '.');
    }

    /// <summary>
    /// Filters the list of file name with the given extension in the given resource path
    /// </summary>
    /// <param name="folderPath">The folder path in which the given file extension containing files needs to be searched</param>
    /// <param name="fileExtension">The file extension to be searched for</param>
    /// <returns></returns>
    public static List<string> GetFilteredFileList(string folderPath, string fileExtension)
    {
        string resourceFolderPath = FormatResourcePath(folderPath);

        List<string> list = GetManifestResourceNames()
            .Where(FileItem => FileItem.StartsWith($"{resourceFolderPath}.") && FileItem.EndsWith(fileExtension))
            .Select(FileItem => GetFileName(FileItem))
            .ToList();

        return list;
    }
}