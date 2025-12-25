// ----------------------------------------------------------------------------------------
// <copyright file="BuildConfig.cs" company="Microsoft">
//      Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Internal.Windows.BuildSdk
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.Globalization;
    using System.IO;
    using System.Linq;
    using System.Text.RegularExpressions;

    /// <summary>
    /// Perform common operations on build config settings
    /// Initially supports only reading a setting given a config file
    /// </summary>
    public class BuildConfig
    {
        // This regular expression is taken directly from the Perl MS::BuildConfig.
        // Reuse it as it has been proven stable. On the other hand, it is not
        // very performant. Maybe change to split() later if performance is a concern.
        private static readonly Regex configRegex = new Regex(@"^([a-z0-9A-Z\._\-]+)\s*=\s*(.*?)\s*$", RegexOptions.Compiled);

        private readonly string errorMessage;
        private readonly IDictionary<string, string> configDictionary;

        private readonly object loadFragmentLock = new object();
        private readonly string fragmentDirectory;

        /// <summary>
        /// Constructor loads the config file.
        /// </summary>
        /// <param name="configFile">Path to config file</param>
        public BuildConfig(string configFile)
        {
            this.errorMessage = string.Format(CultureInfo.InvariantCulture, "{0} : error :", nameof(BuildConfig));

            this.ConfigFile = configFile;
            this.configDictionary = new ConcurrentDictionary<string, string>();

            string envObjectRoot = Environment.GetEnvironmentVariable("OBJECT_ROOT");
            string envBuildAlt = Environment.GetEnvironmentVariable("_BUILDALT");
            string envBuildingInDATT = Environment.GetEnvironmentVariable("BUILDINGINDATT");
            string envBuildConfigFile = Environment.GetEnvironmentVariable("BUILD_CONFIG_FILE");
            string envDisableOptimizations = Environment.GetEnvironmentVariable("BUILD_CONFIG_DISABLE_OPTIMIZATIONS");

            if (!string.IsNullOrEmpty(envBuildingInDATT)
                && envDisableOptimizations != "1"
                && !string.IsNullOrEmpty(envObjectRoot) && !string.IsNullOrEmpty(envBuildAlt)
                && string.Equals(
                    Path.GetFullPath(configFile),
                    Path.GetFullPath(envBuildConfigFile),
                    StringComparison.OrdinalIgnoreCase))
            {
                string fragmentDirectory = Path.Combine(envObjectRoot, envBuildAlt, "DominoBuildConfig");

                if (Directory.Exists(fragmentDirectory))
                {
                    this.fragmentDirectory = fragmentDirectory;
                    return;
                }
            }

            this.fragmentDirectory = null;
            this.LoadConfig(this.ConfigFile);
        }

        /// <summary>
        /// Config file path location.
        /// </summary>
        public string ConfigFile { get; set; }

        /// <summary>
        /// Load the config file into a dictionary.
        /// </summary>
        /// <param name="configPath">Path to config file</param>
        private void LoadConfig(string configPath)
        {
            if (!File.Exists(configPath))
            {
                throw new FileNotFoundException(
                    string.Format(CultureInfo.InvariantCulture, "{0} Unable to find file at path '{1}'", errorMessage, configPath),
                    configPath);
            }

            using (StreamReader sr = new StreamReader(configPath))
            {
                string line;
                while ((line = sr.ReadLine()) != null)
                {
                    Match match = configRegex.Match(line);

                    if (match.Success)
                    {
                        string key = match.Groups[1].Value.ToUpperInvariant();
                        string value = match.Groups[2].Value;
                        this.configDictionary[key] = value;
                    }
                }
            }

        }

        /// <summary>
        /// Takes a config key and returns the value.
        /// </summary>
        /// <returns>Value of the config key</returns>
        /// <param name="key">Config key</param>
        public string GetConfig(string key)
        {
            key = key.ToUpperInvariant();

            string value = null;
            bool found = this.configDictionary.TryGetValue(key, out value);

            if (fragmentDirectory != null && !found)
            {
                lock (loadFragmentLock)
                {
                    found = this.configDictionary.TryGetValue(key, out value);
                    if (!found)
                    {
                        try
                        {
                            this.LoadConfig(Path.Combine(fragmentDirectory, key + ".config"));

                            found = this.configDictionary.TryGetValue(key, out value);
                        }
                        catch (FileNotFoundException)
                        {
                        }
                    }
                }
            }

            if (!found)
            {
                throw new ArgumentException(key, string.Format(CultureInfo.InvariantCulture, "{0} Key [{1}] not found in '{2}'", errorMessage, key, this.ConfigFile));
            }

            return Environment.ExpandEnvironmentVariables(value);
        }

        /// <summary>
        /// Looks up a delimited config entry and returns it as an array of individual values, sans delimiters
        /// </summary>
        /// <param name="key">The config entry (key) to find</param>
        /// <param name="separator">The delimiter separating individual values in the key's value string (e.g., ',' or ';')</param>
        /// <returns>An array of individual values sans delimiters</returns>
        public string[] GetConfigValueSet(string key, char separator)
        {
            var set = new HashSet<string>();
            var value = GetConfig(key);

            value.Split(new char[] { separator }, StringSplitOptions.RemoveEmptyEntries)
                .ToList()
                .ForEach(x => set.Add(x));

            return set.ToArray();
        }
    }
}
