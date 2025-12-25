// ---------------------------------------------------------------------------
// <copyright file="CommandSettingCollectionExtensions.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ---------------------------------------------------------------------------

namespace Microsoft.Internal.Windows.Build.Signing.CertInstallation;

public static class CommandSettingCollectionExtensions
{
    /// <summary>
    /// Checks whether a given CommandSetting is present in the collection based on case-insensitive option name.
    /// </summary>
    /// <param name="settings">The collection.</param>
    /// <param name="option">The option to check for.</param>
    /// <returns>True if a matching CommandSetting is found; False otherwise.</returns>
    public static bool Defined(this List<CommandSetting> settings, string option)
        => settings.Any(c => !string.IsNullOrEmpty(c.OptionName)
            && c.OptionName.EqualsIgnoreCase(option)
            && !string.IsNullOrEmpty(c.Value));
}
