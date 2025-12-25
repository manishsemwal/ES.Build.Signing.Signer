// <copyright file="RequestConfigExtensions.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.SignCertInstaller.Library.Types.Extensions;

public static class RequestConfigExtensions
{
    /// <summary>
    /// Upgrades the config to the latest version.
    /// </summary>
    /// <param name="config">The RequestConfig object to upgrade</param>
    /// <returns>A fully upgraded config</returns>
    public static (string oldVersion, string newVersion) Upgrade(this RequestConfig config)
    {
        ArgumentNullException.ThrowIfNull(config, nameof(config));

        string oldVersion = config.Version;

        // Current Version is found at: RequestConfig.Version

        Version version = null;
        if (config.Version is not null)
        {
            version = new Version(config.Version);
        }

        if (version is null || version == new Version("0.0.0"))
        {
            // This was the old [] format, which is handled above, but we owned them in general so lets add our info
            config.Owner = "ft_signing_hot";
            config.AreaPath = "OS\\Core\\ES\\BLD-Build\\IDEAS\\Signing";
            config.IncidentTeam = "Windows Build Signing";

            config.Version = "1.0.0";
            Upgrade(config);
        }
        else if (version <= new Version("2.0.1"))
        {
            // This version does not have array based auth cert look up, we need to convert the single array loop up into array based lookup
            foreach (Scenario scenario in config.GetAllScenarios())
            {
                if (scenario.AuthenticationSettings?.Type == AuthenticationType.Certificate)
                {
                    if (scenario.AuthenticationSettings.AuthCertLocations is null)
                    {
                        scenario.AuthenticationSettings.AuthCertLocations =
                        [
                            new AuthCertLocation
                            {
                                AuthCertStoreName = scenario.AuthenticationSettings.AuthCertStoreName,
                                AuthCertStoreLocation = scenario.AuthenticationSettings.AuthCertStoreLocation,
                            }
                        ];
                        scenario.AuthenticationSettings.AuthCertStoreName = null;
                        scenario.AuthenticationSettings.AuthCertStoreLocation = null;
                    }

                }
            }

            config.Version = "2.0.2";
            Upgrade(config);
        }

        return (oldVersion, config.Version);
    }

    /// <summary>
    /// Validates that the required combinations of properties are set in the RequestConfig object.
    /// </summary>
    /// <param name="config">The RequestConfig object to validate</param>
    public static List<string> Validate(this RequestConfig config)
    {
        ArgumentNullException.ThrowIfNull(config, nameof(config));

        List<string> errors = [];

        if (config.AzureKeyVaultToCertStore?.Length > 0)
        {
            // @TODO validate that the install scenarios are valid
        }

        if (config.AzureKeyVaultToFile?.Length > 0)
        {
            foreach (AzureKeyVaultToFile scenario in config.AzureKeyVaultToFile)
            {
                if (scenario.Secrets?.Count > 0)
                {
                    errors.AddRange(scenario.Secrets
                        .Where(s => string.IsNullOrWhiteSpace(s.Name) && s.Ids?.Length > 0 is false)
                        .Select(s => $"The secret to write to {s.FullPath} has neither a Name or Id property."));

                    if (scenario.KeyVaultURLs?.Count > 0 is false)
                    {
                        errors.AddRange(scenario.Secrets
                            .Where(s => s.Ids?.Length > 0 is false)
                            .Select(s => $"Secret '{s.Name}' in scenario '{scenario.Name}' has no Id property, and there are no key vault URLs defined for the scenario."));
                    }
                }
            }
        }

        return errors;
    }

    /// <summary>
    /// Gets all scenarios.
    /// </summary>
    /// <param name="config">The requiest config.</param>
    /// <returns>All scenarios in one flat list.</returns>
    public static List<Scenario> GetAllScenarios(this RequestConfig config)
    {
        List<Scenario> scenarios = new();
        if(config.AzureKeyVaultToCertStore?.Length > 0)
        {
            scenarios.AddRange(config.AzureKeyVaultToCertStore);
        }
        if(config.AzureKeyVaultToFile?.Length > 0)
        {
            scenarios.AddRange(config.AzureKeyVaultToFile);
        }
        if(config.FileToCertStore?.Length > 0)
        {
            scenarios.AddRange (config.FileToCertStore);
        }
        if(config.SelfSignedToCertStore?.Length > 0)
        {
            scenarios.AddRange(config.SelfSignedToCertStore);
        }

        return scenarios;
    }
}
