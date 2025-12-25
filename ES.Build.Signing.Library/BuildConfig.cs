// <copyright file="BuildConfig.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Library;

using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using ES.Build.Signing.Utilities;

/// <summary>
/// Build configuration data.
/// </summary>
public sealed class BuildConfig
{
    private readonly Dictionary<string, string?> BuildConfigurationMap = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Gets a boolean value indicating whether the build configuration map is empty.
    /// </summary>
    public bool IsEmpty => BuildConfigurationMap.Count == 0;

    /// <summary>
    /// Constructor
    /// </summary>
    /// <param name="configs"></param>
    public BuildConfig(string[]? configs)
    {
        LoadConfigs(configs);
    }

    /// <summary>
    /// Get the value of the build configuration key.
    /// </summary>
    /// <param name="key">Build config key.</param>
    /// <param name="defaultValue">Default value to return if the build config key doesn't exist.</param>
    /// <returns>Value of the provided build config key if it exists; else returns defaultValue if provided.</returns>
    public string? TryGetConfig(string? key, string? defaultValue = null)
    {
        return string.IsNullOrWhiteSpace(key)
            ? null
            : BuildConfigurationMap.TryGetValue(key, out string? value) && value != null ? value : defaultValue;
    }

    /// <summary>
    /// Gets signing config entries from build configuration.
    /// </summary>
    /// <returns>Signing config entries from build configuration.</returns>
    public IEnumerable<KVP> GetSigningConfigs() => BuildConfigurationMap.Where(e => e.Key.StartsWith("signing.", StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// Load the provided configurations into dictionary.
    /// </summary>
    /// <param name="configs">Config files to parse.</param>
    private void LoadConfigs(string[]? configs)
    {
        if (configs.IsNullOrEmpty())
        {
            Log.Info("Not reading build config as config file is not passed.");
            return;
        }

        foreach (string buildConfig in configs!)
        {
            if (buildConfig == null || RetryFileHelper.FileExists(buildConfig) is false)
            {
                Log.Info($"Not reading {buildConfig} as config file does not exist.");
                continue;
            }

            string[] configEntries = RetryFileHelper.ReadAllLines(buildConfig, Log.InfoTelemetry);
            foreach (string configEntry in configEntries)
            {
                Match match = RegexGenerators.ConfigMatcher().Match(configEntry);
                if (match.Success)
                {
                    string key = match.Groups[RegexGenerators.ConfigMatcherCaptureGroupConfigKey].Value;
                    string value = match.Groups[RegexGenerators.ConfigMatcherCaptureGroupConfigValue].Value;
                    BuildConfigurationMap[key] = value;
                }
            }
        }
    }
}