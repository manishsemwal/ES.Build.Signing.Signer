// ----------------------------------------------------------------------------------------
// <copyright file="RazzleKeyPathProvider.cs" company="Microsoft">
//      Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Signing.Razzle
{
    using Microsoft.Internal.Windows.Tools.Build.Utilities;
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    //using System.IO; Use Long versions of Path, Directory, and File
    using System.Linq;
    using System.Runtime.Serialization;
    using System.Xml.Linq;

    /// <summary>
    /// A razzle implementation of a key path provider.
    /// </summary>
    public sealed class RazzleKeyPathProvider : PathProviderBase, IKeyPathProvider
    {
        /// <summary>
        /// The windows key name.
        /// </summary>
        /// <remarks>
        /// This needs to be special cased to use a different key file, as windows.snk is used by csc.exe for delay signing, but will fail test signing as it has no private key.
        /// </remarks>
        private const string WindowsKey = "windows";

        /// <summary>
        /// Initializes a new instance of the <see cref="RazzleKeyPathProvider" /> class.
        /// </summary>
        /// <param name="versionsFilePath">The versions file path.</param>
        /// <param name="keySearchPaths">The key files root directory.</param>
        /// <param name="windowsAlternateKey">The windows alternate key.</param>
        public RazzleKeyPathProvider(string versionsFilePath, IEnumerable<string> keySearchPaths, string windowsAlternateKey)
        {
            if(keySearchPaths == null)
            {
                throw new ArgumentNullException(nameof(keySearchPaths));
            }

            if (string.IsNullOrWhiteSpace(versionsFilePath))
            {
                throw new ArgumentException("Path is null or whitespace.", "versionsFilePath");
            }

            this.VersionsFilePath = Environment.ExpandEnvironmentVariables(versionsFilePath);
            this.KeyFileSearchPaths = keySearchPaths.Select(t => Environment.ExpandEnvironmentVariables(t));
            this.WindowsAlternateKey = windowsAlternateKey; // Do not null check, as in this case, maybe windows is an acceptable key.
        }

        /// <summary>
        /// Gets the versions file path.
        /// </summary>
        public string VersionsFilePath { get; private set; }

        /// <summary>
        /// Get alternative keyfile paths
        /// Per https://osgwiki.com/wiki/OSLayering_IDK
        /// Keyfiles published from onecore depots need to be refactored to layered location
        /// onecore\private:
        ///     wtt21.snk
        ///     winstore.mshtml.snk
        /// onecore\internal:
        ///     wtt22.snk
        ///     wttlog20.snk
        /// onecoreuap\internal:
        ///     insecure.snk
        ///     windows.snk
        ///     windowsclienttesttrusted.snk
        ///     windowsclienttestuntrusted.snk
        /// </summary>
        private IEnumerable<string> KeyFileSearchPaths { get; }

        /// <summary>
        /// Gets the windows alternate key.
        /// </summary>
        /// <value>
        /// The windows key needs to be special cased to use a different key file, as windows.snk is used by csc.exe for delay signing, but will fail test signing as it has no private key.
        /// If this is null or whitespace, it will retrieve the windows.snk file, as it may be an acceptable key for that environment.
        /// </value>
        public string WindowsAlternateKey { get; private set; }

        /// <summary>
        /// Gets the path to the key file based off the key name.
        /// </summary>
        /// <param name="key">The key name.</param>
        /// <returns>
        /// The name of the key to get the file for.
        /// </returns>
        public string GetKeyPath(string key)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                throw new ArgumentException("Key is null or whitespace. If signing is not required, use none.", "key");
            }

            string keyFileName = string.Empty;
            string keyFileFullPathName = string.Empty;
            if (this.TryGetKeyFileName(WindowsKey.EqualsIgnoreCase(key) && !string.IsNullOrWhiteSpace(WindowsAlternateKey) ? WindowsAlternateKey : key, out keyFileName))
            {
                foreach(var keySearchPath in KeyFileSearchPaths)
                {
                    keyFileFullPathName = LongPath.Combine(keySearchPath, keyFileName);
                    if (LongFile.Exists(keyFileFullPathName))
                    {
                        return keyFileFullPathName;
                    }
                }
            }

            throw new ArgumentException(string.Format(CultureInfo.InvariantCulture, "Unable to find key '{0}.", keyFileName), "key");
        }

        /// <summary>
        /// Gets the name of the key file associated with the key name.
        /// </summary>
        /// <param name="key">The key name.</param>
        /// <param name="keyFileName">Name of the key file.</param>
        /// <returns>True if the key file was found, false otherwise.</returns>
        private bool TryGetKeyFileName(string key, out string keyFileName)
        {
            if (!LongFile.Exists(this.VersionsFilePath))
            {
                throw new System.IO.FileNotFoundException("Unable to find versions file.", this.VersionsFilePath);
            }

            bool foundKey = false;
            keyFileName = string.Empty;
            try
            {
                XDocument versions = XDocument.Load(this.VersionsFilePath);

                IEnumerable<XElement> publicKeyTokens = versions.Element("root").Element("publicKeyTokens").Elements("publicKeyToken");
                XElement matchingToken = publicKeyTokens.SingleOrDefault(element => element.Attribute("name").Value.EqualsIgnoreCase(key));
                if (matchingToken != null)
                {
                    keyFileName = matchingToken.Attribute("keyFileName").Value;
                    foundKey = true;
                }
            }
            catch (NullReferenceException exception)
            {
                throw new SerializationException(string.Format(CultureInfo.InvariantCulture, "Versions file '{0}' does not match expected format.", this.VersionsFilePath), exception);
            }

            return foundKey;
        }
    }
}
