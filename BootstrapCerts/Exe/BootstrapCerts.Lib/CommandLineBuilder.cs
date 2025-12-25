// ---------------------------------------------------------------------------
// <copyright file="CommandLineBuilder.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ---------------------------------------------------------------------------

// Ignore Spelling: Akv keyvault

namespace Microsoft.Internal.Windows.Build.Signing.CertInstallation;

/// <summary>
/// A class to build command lines for SignCertInstaller based on values from a BuildConfiguration object.
/// </summary>
public class CommandLineBuilder
{
    public const string DefaultKeyVaultSetsConfigurationName = "signing.policy.akvconfiguration";

    private readonly BuildConfig Config;
    private readonly List<CommandSetting> Options;
    private readonly List<CommandSetting> Flags;
    private const string SignCertInstallerPrefix = "signing.policy.akvcertinstall";
    private const string ContainmentSignCertInstallerPrefix = "es.containment.signcertinstaller";
    private const string KeyVaultSetsConfigurationOption = "KeyVaultSetsConfiguration";

    /// <summary>
    /// Creates a CommandLineBuilder object which generates a command string based on the passed in config and tool path.
    /// </summary>
    /// <param name="config">The build config</param>
    public CommandLineBuilder(BuildConfig config, string keyvaultSetsConfigurationName = DefaultKeyVaultSetsConfigurationName, string[] buildAkvConfigurationNames = null)
    {
        Config = config;
        Options =
            [
                (buildAkvConfigurationNames is null || buildAkvConfigurationNames.Length == 0) ?
                    GetSetting(keyvaultSetsConfigurationName, KeyVaultSetsConfigurationOption) :
                    GetSetting(buildAkvConfigurationNames, KeyVaultSetsConfigurationOption),
                GetSetting($"{SignCertInstallerPrefix}.authcertsubjectname", "AuthCertSubjectName"),
                GetSetting($"{SignCertInstallerPrefix}.authcertstorename", "AuthCertStoreName"),
                GetSetting($"{SignCertInstallerPrefix}.authcertstorelocation", "AuthCertStoreLocation"),
                GetSetting($"{SignCertInstallerPrefix}.azuretenantid", "TenantID"),
                GetSetting($"{SignCertInstallerPrefix}.azuretenantname", "TenantName"),
                GetSetting($"{SignCertInstallerPrefix}.clean", "Clean", true),
                GetSetting($"{SignCertInstallerPrefix}.clientid", "ClientId"),
                GetSetting($"{SignCertInstallerPrefix}.deepclean", "DeepClean", true),
                GetSetting($"{SignCertInstallerPrefix}.overrideRequestConfigAuthSettings", "OverrideRequestConfigAuthSettings", true),
                GetSetting($"{SignCertInstallerPrefix}.reinstallcerts", "ReinstallCerts", true),
                GetSetting($"{SignCertInstallerPrefix}.updatecertinfosinplace", "UpdateTestCertificatesInPlace", true),
                GetSetting($"{SignCertInstallerPrefix}.useazurearc", "UseAzureARC", true),
                GetSetting($"{SignCertInstallerPrefix}.verbose", "Verbose", true),
                GetSetting($"{SignCertInstallerPrefix}.autoelevate", "AutoElevate", true),
                GetSetting("signing.policy.akvnoninteractive",  "OfficialBuild", true),
                GetSetting("signing.policy.blobstoragetoken", "BlobStorageToken"),
            ];
        Flags = GetContainmentFlags(ContainmentSignCertInstallerPrefix);
    }

    /// <summary>
    /// Gets the command line options to pass to SignCertInstaller.
    /// </summary>
    /// <returns>The complete set of command line options and values, on a single line, not including the path to the executable.</returns>
    public string GetOptions()
        => string.Join(" ", Options.Concat(Flags).Where(o => !string.IsNullOrEmpty(o.Value)).Select(o => o.GetOption()));

    /// <summary>
    /// Gets a CommandSetting object representing the passed in values based on the loaded build config.
    /// </summary>
    /// <param name="key">The key from the build config.</param>
    /// <param name="option">The name of the command line option for SignCertInstaller.</param>
    /// <param name="isBoolean">True if the setting is boolean.</param>
    /// <returns></returns>
    public CommandSetting GetSetting(string key, string option, bool isBoolean = false)
    {
        string configValue = Config?.TryGetConfig(key, string.Empty);
        if (string.Equals(option, KeyVaultSetsConfigurationOption, StringComparison.OrdinalIgnoreCase))
        {
            configValue = ConfigLoader.GetAkvConfigurationValue(configValue);
        }

        return new(key, configValue, option, isBoolean);
    }

    /// <summary>
    /// Gets a CommandSetting object representing the passed in values based on the loaded build config.
    /// </summary>
    /// <param name="buildAkvConfigurationNames">The akv configuration keys from the build config.</param>
    /// <param name="option">The name of the command line option for SignCertInstaller.</param>
    /// <param name="isBoolean">True if the setting is boolean.</param>
    /// <returns>SignCertInstaller CommandSetting</returns>
    public CommandSetting GetSetting(string[] buildAkvConfigurationNames, string option, bool isBoolean = false)
    {
        List<string> configValues = [];

        foreach (string configName in buildAkvConfigurationNames)
        {
            string configValue = Config?.TryGetConfig(configName, string.Empty);
            if(string.IsNullOrEmpty(configValue))
            {
                throw new BuildConfigurationException($"{configName} does not exist");
            }
            configValue = ConfigLoader.GetAkvConfigurationValue(configValue);
            configValues.Add(configValue);
        }

        string combinedValue = string.Join(",", configValues);

        return new CommandSetting(nameof(buildAkvConfigurationNames), combinedValue, option, isBoolean);
    }

    /// <summary>
    /// Gets the containment flags
    /// </summary>
    /// <param name="prefix"></param>
    /// <returns></returns>
    public List<CommandSetting> GetContainmentFlags(string prefix)
    {
        List<KVP> configValues = Config?.Where(kvp => kvp.Key.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));

        if (configValues is not null)
        {
            return configValues
                .Select(kvp => new CommandSetting(kvp.Key, kvp.Value, kvp.Key.Split('.').Last(), isFlag: true))
                .ToList();
        }

        return [];
    }
}
