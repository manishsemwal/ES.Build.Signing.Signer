// <copyright file="IBuildConfigProvider.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

using System.Collections.Generic;
using Microsoft.Internal.Windows.BuildSdk;

namespace Microsoft.Build.Signing
{
    /// <summary>
    /// An interface defining a class that provides build config entries
    /// </summary>
    public interface IBuildConfigProvider
    {
        /// <summary>
        /// Gets a specific build configuration value
        /// </summary>
        /// <param name="key">Config key name to get</param>
        /// <returns>True if the files were successfully signed, false otherwise.</returns>
        string GetConfig(string key);

        /// <summary>
        /// Get a config entry
        /// </summary>
        /// <param name="key">Config key name to get</param>
        /// <param name="defaultValue">Value to return when key not found</param>
        /// <returns>string for the key.</returns>
        string GetConfig(string key, string defaultValue);

        /// <summary>
        /// Attempts to load a build configuration from one of <paramref name="configFileLocations"/> or create a merged config using the script at <paramref name="mergeScriptLocation"/>.
        /// If that fails, it may load a default configuration.
        /// </summary>
        /// <param name="configFileLocations">The configuration files to try to load, in order of desirability</param>
        /// <returns></returns>
        BuildConfig LoadConfig(IEnumerable<string> configFileLocations);
    }
}
