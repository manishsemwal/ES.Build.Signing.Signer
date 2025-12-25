// ---------------------------------------------------------------------------
// <copyright file="CommandSetting.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ---------------------------------------------------------------------------

namespace Microsoft.Internal.Windows.Build.Signing.CertInstallation;

/// <summary>
/// Represents a build configuration setting that corresponds to a SignCertInstaller command line option.
/// </summary>
public sealed class CommandSetting
{
    /// <summary>
    /// The name of the key in the build config file that controls this setting.
    /// </summary>
    public string Key { get; }

    /// <summary>
    /// The value set in the build config file.
    /// </summary>
    public string? Value { get; }

    /// <summary>
    /// The name of the command line option in SignCertInstaller that the setting corresponds to.
    /// </summary>
    public string? OptionName { get; }

    /// <summary>
    /// True if the setting is a boolean value.
    /// </summary>
    private bool IsBoolean { get; }

    /// <summary>
    /// True if the setting is a flag value.
    /// </summary>
    private bool IsFlag { get; }

    /// <summary>
    /// Creates a CommandSetting object to convert between build config values and SignCertInstaller command line options.
    /// </summary>
    /// <param name="key">The name of a key in the build config file.</param>
    /// <param name="value">The value as set in the build config file.</param>
    /// <param name="optionName">The name of the corresponding SignCertInstaller command line option.</param>
    /// <param name="isBoolean">True if the setting is boolean.</param>
    /// <param name="isBoolean">True if the setting is a flag.</param>
    public CommandSetting(string key, string? value, string? optionName, bool isBoolean = false, bool isFlag = false)
    {
        Key = key;
        Value = value;
        OptionName = optionName;
        IsBoolean = isBoolean;
        IsFlag = isFlag;
    }

    /// <summary>
    /// Gets the command setting and its value, properly formatted to pass as a command line argument to SignCertInstaller.
    /// </summary>
    /// <returns>
    /// empty string when Value is null or empty.
    /// A / character and the option name if the option is a boolean and is set to true 0r 1. When set to 0 or false adds =false as option value.
    /// Otherwise, adds an = sign and the option value at the end. 
    /// </returns>
    public string GetOption()
    {
        if (string.IsNullOrEmpty(Value))
        {
            return string.Empty;
        }

        if (IsBoolean)
        {
            bool isTrue = Value.Equals("1") || Value.EqualsIgnoreCase("true");
            return isTrue ? @$" /{OptionName}" : $@" /{OptionName}=false";
        }

        if (IsFlag)
        {
            return $"--Flags:{OptionName}={Value}";
        }

        return $@" /{OptionName}={Value}";
    }
}
