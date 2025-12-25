// <copyright file="Utilities.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

// Ignore Spelling: Appx

namespace Microsoft.Build.Signing
{
    using System.Collections.Generic;
    using System.IO;
    using System;
    using System.IO.Compression;
    using System.Linq;
    using System.Security.Cryptography;
    using System.Xml.Linq;

    /// <summary>
    /// Contains utility methods.
    /// </summary>
    public static class Utilities
    {
        /// <summary>
        /// Map of supported hash methods in appx files.
        /// </summary>
        public static Dictionary<string, HashAlgorithmName> AppxSupportedHashIdMap = new Dictionary<string, HashAlgorithmName>(StringComparer.InvariantCultureIgnoreCase)
        {
            [@"http://www.w3.org/2001/04/xmlenc#sha256"] = HashAlgorithmName.SHA256,
            [@"http://www.w3.org/2001/04/xmldsig-more#sha384"] = HashAlgorithmName.SHA384,
            [@"http://www.w3.org/2001/04/xmlenc#sha512"] = HashAlgorithmName.SHA512
        };

        private static HashSet<string> IxPackageExtensions { get; } = new HashSet<string>()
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
                using (ZipArchive archive = ZipFile.OpenRead(file))
                {

                    ZipArchiveEntry manifest = archive.GetEntry(AppxBlockMapFileName);
                    if (manifest == null)
                    {
                        throw new InvalidDataException($"Could not find {AppxBlockMapFileName} in the appx file.");
                    }
                    using (Stream stream = manifest.Open())
                    {
                        XDocument doc = XDocument.Load(stream);
                        XAttribute hashMethodAttribute =
                        doc.Root.Attributes()
                            .FirstOrDefault(e => e.Name.LocalName.Equals(AppxHashMethodAttributeName, StringComparison.InvariantCultureIgnoreCase));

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
                }
            }
            catch (Exception ex)
            {
                //Log.Warning($"Could not extract hash information from {file}, defaulting to {hashMethod}\n{ex}");
                return false;
            }
        }
    }
}