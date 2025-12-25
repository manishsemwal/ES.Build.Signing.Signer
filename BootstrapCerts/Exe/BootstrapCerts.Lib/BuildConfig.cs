// ---------------------------------------------------------------------------
// <copyright file="BuildConfig.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ---------------------------------------------------------------------------

namespace Microsoft.Internal.Windows.Build.Signing.CertInstallation;

using ES.Build.Signing.Utilities;

/// <summary>
/// Perform common operations on build config settings
/// Initially supports only reading a setting given a config file
/// </summary>
public sealed class BuildConfig
{
    private readonly string? FragmentDirectory;
    private readonly object LoadFragmentLock = new();
    private readonly ConcurrentDictionary<string, string> ConfigDictionary;

    /// <summary>
    /// Config file path location.
    /// </summary>
    public string ConfigFile { get; }

    /// <summary>
    /// Constructor loads the config file.
    /// </summary>
    /// <param name="configFile">Path to config file</param>
    public BuildConfig(string configFile)
    {
        ConfigFile = configFile;
        ConfigDictionary = new ConcurrentDictionary<string, string>();

        // TODO: See if %BUILDINGINDATT% is still in use in any of our build lines. If not, this method and the related block in GetConfig can be removed.
        FragmentDirectory = SetFragmentDirectoryIfNeeded(configFile);

        LoadConfig(ConfigFile);
    }

    /// <summary>
    /// Filters the BuildConfig values based on a predicate
    /// </summary>
    /// <param name="f">A predicate function that operates on a KeyValuePair from the underlying connection and returns a bool.</param>
    /// <returns>The set of key/value pairs that match the predicate.</returns>
    public List<KVPnn> Where(Func<KVPnn, bool> f) => ConfigDictionary.Where(k => f(k)).ToList();

    /// <summary>
    /// Load the config file into a dictionary.
    /// </summary>
    /// <param name="configPath">Path to config file</param>
    private void LoadConfig(string configPath)
    {
        ExceptionHelper.ThrowIfNotExist(configPath);
        using StreamReader sr = new(configPath);
        string? line;
        while ((line = sr.ReadLine()) is not null)
        {
            Match match = RegexGenerators.ConfigMatcher().Match(line);

            if (match.Success)
            {
                string key = match.Groups[1].Value.ToUpperInvariant();
                string value = match.Groups[2].Value;
                ConfigDictionary[key] = value;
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

        bool found = ConfigDictionary.TryGetValue(key, out string? value);

        // If %BUILDINGINDATT% is gone, this goes away
        if (FragmentDirectory is not null && !found)
        {
            lock (LoadFragmentLock)
            {
                found = ConfigDictionary.TryGetValue(key, out value);
                if (!found)
                {
                    try
                    {
                        LoadConfig(Path.Combine(FragmentDirectory, key + ".config"));

                        found = ConfigDictionary.TryGetValue(key, out value);
                    }
                    catch (FileNotFoundException)
                    {
                    }
                }
            }
        }

        return found && value is not null
            ? Environment.ExpandEnvironmentVariables(value)
            : throw new BuildConfigurationException(ConfigFile, key);
    }

    /// <summary>
    /// Gets a value from the current config if defined.
    /// </summary>
    /// <param name="key">The field to check in the config.</param>
    /// <param name="defaultValue">A default value to return if <paramref name="key"/> is not present in the configuration.</param>
    /// <returns>The value associated with <paramref name="key"/> if defined, or <paramref name="defaultValue"/> otherwise.</returns>
    public string? TryGetConfig(string key, string? defaultValue)
    {
        try
        {
            return GetConfig(key);
        }
        catch (Exception)
        {
            return defaultValue;
        }
    }

    /// <summary>
    /// Checks if the config contains a non-null, non-empty value for <paramref name="key"/>
    /// </summary>
    /// <param name="key">The config key to check for</param>
    /// <returns>True if the key is defined and has a non-empty value; false otherwise</returns>
    public bool IsDefined(string key) => !string.IsNullOrEmpty(TryGetConfig(key, string.Empty));

    /// <summary>
    /// Looks up a delimited config entry and returns it as an array of individual values, sans delimiters
    /// </summary>
    /// <param name="key">The config entry (key) to find</param>
    /// <param name="separator">The delimiter separating individual values in the key's value string (e.g., ',' or ';')</param>
    /// <returns>An array of individual values sans delimiters</returns>
    public string[] GetConfigValueSet(string key, char separator) =>
        GetConfig(key).Split(separator, StringSplitOptions.RemoveEmptyEntries).Distinct().ToArray();

    /// <summary>
    /// Sets a configuration value or adds it if not present.
    /// </summary>
    /// <param name="key">The key</param>
    /// <param name="value">The value to set</param>
    public void SetConfigValue(string key, string value)
    {
        if (string.IsNullOrEmpty(key) is false)
        {
            ConfigDictionary[key.ToUpperInvariant()] = value;
        }
    }

    /// <summary>
    /// Looks up a delimited config entry and returns it as an array of individual values, sans delimiters
    /// </summary>
    /// <param name="key">The config entry (key) to find</param>
    /// <param name="separator">The delimiter separating individual values in the key's value string (e.g., ',' or ';')</param>
    /// <returns>An array of individual values sans delimiters, or null if there is no config entry.</returns>
    public string[]? TryGetConfigValueSet(string key, char separator)
    {
        try
        {
            return GetConfigValueSet(key, separator);
        }
        catch (Exception)
        {
            return null;
        }
    }

    // Get rid of this if the BuildingInDATT environment variable goes away.
    internal static string? SetFragmentDirectoryIfNeeded(string configFile)
    {
        string? envObjectRoot = Environment.GetEnvironmentVariable("OBJECT_ROOT"),
            envBuildAlt = Environment.GetEnvironmentVariable("_BUILDALT"),
            envBuildingInDATT = Environment.GetEnvironmentVariable("BUILDINGINDATT"),
            envBuildConfigFile = Environment.GetEnvironmentVariable("BUILD_CONFIG_FILE"),
            envDisableOptimizations = Environment.GetEnvironmentVariable("BUILD_CONFIG_DISABLE_OPTIMIZATIONS"),
            fragmentDirectory = null;

        string?[] requiredVars = [envBuildingInDATT, envObjectRoot, envBuildAlt, envBuildConfigFile];

        if (envDisableOptimizations != "1"
            && !requiredVars.Any(x => string.IsNullOrEmpty(x))
            && Path.GetFullPath(configFile).Equals(Path.GetFullPath(envBuildConfigFile), StringComparison.OrdinalIgnoreCase)
            )
        {
            string? candidate = Path.Combine(envObjectRoot, envBuildAlt, "DominoBuildConfig");
            fragmentDirectory = Directory.Exists(candidate) ? candidate : null;
        }

        return fragmentDirectory;
    }
}
