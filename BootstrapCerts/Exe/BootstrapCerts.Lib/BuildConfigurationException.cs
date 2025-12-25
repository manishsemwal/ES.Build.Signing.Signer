// ---------------------------------------------------------------------------
// <copyright file="BuildConfigurationException.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ---------------------------------------------------------------------------

namespace Microsoft.Internal.Windows.Build.Signing.CertInstallation;

/// <summary>
/// An exception class for problems relating to build configurations.
/// </summary>
public sealed class BuildConfigurationException : Exception
{
    /// <summary>
    /// The configuration file.
    /// </summary>
    public string? ConfigFile { get; }

    /// <summary>
    /// Expected fields that are missing from the configuration file, or are present with no assigned value when a value is expected.
    /// </summary>
    public string[]? MissingValues { get; }

    /// <summary>
    /// Fields or values that are found in the configuration file which may imply additional requirements that are not met.
    /// </summary>
    public string[]? FoundValues { get; }

    /// <summary>
    /// Creates a new BuildConfigurationException instance when required values are missing from a configuration file.
    /// </summary>
    /// <param name="filePath">The full path to the config file that was read.</param>
    /// <param name="missingValues">The expected config values that are missing.</param>
    public BuildConfigurationException(string filePath, string[] missingValues)
        : base($"Build configuration file {filePath} is missing one or more required values: {missingValues.ToListString()}.")
    {
        ConfigFile = filePath;
        MissingValues = missingValues;
    }

    /// <summary>
    /// Creates a new BuildConfigurationException instance when a required value is missing from a configuration file.
    /// </summary>
    /// <param name="filePath">The full path to the config file that was read.</param>
    /// <param name="missingValue">The expected config value that is missing.</param>
    public BuildConfigurationException(string filePath, string missingValue)
        : base($"Build configuration file {filePath} is missing required value {missingValue}.")
    {
        ConfigFile = filePath;
        MissingValues = [missingValue];
    }

    /// <summary>
    /// Creates a new BuildConfigurationException instance when a configuration file contains an incompatible set of values.
    /// </summary>
    /// <param name="filePath">The full path to the config file that was read.</param>
    /// <param name="foundValues">The values that were found that require the presence of missing values.</param>
    /// <param name="missingValues">The expected config values that are missing.</param>
    public BuildConfigurationException(string filePath, string[] foundValues, string[] missingValues)
        : base($"Build configuration file {filePath} contains values for {foundValues.ToListString()} but not {missingValues.ToListString()}.")
    {
        ConfigFile = filePath;
        FoundValues = foundValues;
        MissingValues = missingValues;
    }

    #region pass-through overloads
    public BuildConfigurationException(string message, Exception innerException) : base(message, innerException) { }

    public BuildConfigurationException(string message) : base(message) { }
    #endregion
}
