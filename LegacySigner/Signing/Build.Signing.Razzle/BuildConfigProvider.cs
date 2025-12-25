// ----------------------------------------------------------------------------------------
// <copyright file="BuildConfigImpl.cs" company="Microsoft">
//      Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Signing.Razzle
{
    using Microsoft.Build.Signing.Razzle.Properties;
    using Microsoft.Internal.Windows.BuildSdk;
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.IO;

    /// <summary>
    /// A class that provides build config entries
    /// </summary>
    public sealed class BuildConfigProvider : PathProviderBase, IBuildConfigProvider
    {
        private BuildConfig buildConfig;

        /// <summary>
        /// Creates a BuildConfigProvider object that provides access to build configuration values.
        /// </summary>
        /// <param name="configFileLocations">One or more files to try loading a complete/merged build configuration from.
        /// These are usually taken from Settings.BuildConfigs.</param>
        public BuildConfigProvider(IEnumerable<string> configFileLocations)
        {
            buildConfig = LoadConfig(configFileLocations);
        }

        /// <summary>
        /// Attempts to load a build configuration from one of <paramref name="configFileLocations"/> if available.
        /// If that fails, it loads a default configuration from settings.
        /// </summary>
        /// <param name="configFileLocations">The configuration files to try to load, in order of desirability</param>
        /// <returns>A BuildConfig object representing the build configuration.</returns>
        public BuildConfig LoadConfig(IEnumerable<string> configFileLocations)
        {
            // First try the config files passed in -- these are usually from Settings.BuildConfigs
            foreach (string configFile in configFileLocations)
            {
                try
                {
                    var config = new BuildConfig(configFile);
                    Trace.TraceInformation(FormattableString.Invariant($"Signing infra using config file: {configFile}"));
                    return config;
                }
                catch (FileNotFoundException)
                {
                    continue;
                }
            }

            // We couldn't find a merged config, so use the default.
            Trace.TraceInformation($"Unable to load any of these config files: {string.Join(", ", configFileLocations)}");
            Trace.TraceInformation("Falling back to default build config from settings.");
            return new BuildConfig(Environment.ExpandEnvironmentVariables(Settings.Default.DefaultBuildConfig));
        }

        /// <summary>
        /// Gets a specific build configuration value
        /// </summary>
        /// <param name="key">Config key name to get</param>
        /// <returns>String for the key</returns>
        public string GetConfig(string key)
        {
            return buildConfig.GetConfig(key);
        }

        /// <summary>
        /// Get a config entry
        /// </summary>
        /// <param name="key">Config key name to get</param>
        /// <param name="defaultValue">Value to return when key not found</param>
        /// <returns>String for the key.</returns>
        public string GetConfig(string key, string defaultValue)
        {
            try
            {
                return buildConfig.GetConfig(key) ?? defaultValue;
            }
            catch (Exception)
            {
                // ignored as any failure to load returns the default
            }

            return defaultValue;
        }
    }
}