// <copyright file="RequestConfig.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

// Ignore Spelling: Deserialize Ic

namespace ES.Build.Signing.SignCertInstaller.Library.Types;

using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

/// <summary>
/// Represents a set of scenarios for downloading secrets to files for a specific team.
/// This object is read from a Directory Configuration JSON file.
/// </summary>
public sealed class RequestConfig
{
    /// <summary>
    /// Gets the latest version string
    /// </summary>
    public static readonly string CurrentVersion = "1.0.2";

    /// <summary>
    /// Gets or sets the ADO area path of the team that owns this directory configuration
    /// </summary>
    [JsonProperty]
    public string? AreaPath { get; set; }

    /// <summary>
    /// Gets or sets the DocLink of the current configuration
    /// </summary>
    [JsonProperty]
    public string? DocLink { get; set; }

    /// <summary>
    /// Gets or sets the IcMLink of the current configuration
    /// </summary>
    [JsonProperty]
    public string? IcMLink { get; set; }

    /// <summary>
    /// Gets or sets the alias of the team that owns this directory configuration
    /// </summary>
    [JsonProperty]
    public string? Owner { get; set; }

    /// <summary>
    /// Gets or sets the scenarios to download specific secrets from a install scenario and write them to file.
    /// </summary>
    [JsonProperty]
    [Obsolete("FileWriteScenarios is deprecated and used for backwards compatibility, please use AzureKeyVaultToFile instead.")]
    public FileWriteScenario[]? FileWriteScenarios
    {
        get => AzureKeyVaultToFile as FileWriteScenario[];
        set => AzureKeyVaultToFile = value;
    }

    /// <summary>
    /// Gets or sets the ICM team path to file ICMs to.
    /// </summary>
    [JsonProperty]
    public string? IncidentTeam { get; set; }

    /// <summary>
    /// Gets or sets the scenarios to download secrets from a install scenario and install to a local store.
    /// </summary>
    [JsonProperty]
    [Obsolete("InstallScenario is deprecated and used for backwards compatibility, please use AzureKeyVaultToCertStore instead.")]
    public InstallScenario[]? InstallScenarios
    {
        get => AzureKeyVaultToCertStore as InstallScenario[];
        set => AzureKeyVaultToCertStore = value;
    }

    /// <summary>
    /// Gets or sets the azure key vault to cert store install scenarios configuration
    /// </summary>
    [JsonProperty]
    public AzureKeyVaultToCertStore[]? AzureKeyVaultToCertStore { get; set; }

    /// <summary>
    /// Gets or sets the azure key vault to file install scenarios configuration
    /// </summary>
    [JsonProperty]
    public AzureKeyVaultToFile[]? AzureKeyVaultToFile { get; set; }

    /// <summary>
    /// Gets or sets the file to cert store install scenarios configuration
    /// </summary>
    [JsonProperty]
    public FileToCertStore[]? FileToCertStore { get; set; }

    /// <summary>
    /// Gets or sets the generate to cert store install scenarios configuration
    /// </summary>
    [JsonProperty]
    public SelfSignedToCertStore[]? SelfSignedToCertStore { get; set; }

    /// <summary>
    /// Gets or sets the version of the current configuration
    /// </summary>
    [JsonProperty]
    public string? Version { get; set; } = "0.0.0";

    /// <summary>
    /// Deserialize the json to a Request object
    /// </summary>
    /// <param name="json">The json content</param>
    /// <returns>The Request if parsed; otherwise null</returns>
    public static RequestConfig Deserialize(string json)
    {
        RequestConfig? result = null;
        if (json.StartsWith("[", StringComparison.Ordinal))
        {
            // This is for backwards compatibility with old KeyVaultSetsConfig files
            JArray a = JArray.Parse(json);
            AzureKeyVaultToCertStore[] scenarios = a.ToObject<AzureKeyVaultToCertStore[]>() ?? [];
            result = new RequestConfig() { AzureKeyVaultToCertStore = scenarios };
        }
        else
        {
            result = JsonConvert.DeserializeObject<RequestConfig>(json);
        }

        // To normalize the scenarios, we need to do some of the property checks here instead of simply putting required on the json property
        const string errorPrefix = "Invalid object in RequestConfig json; required field ";

        if (result?.AzureKeyVaultToCertStore != null)
        {
            foreach (AzureKeyVaultToCertStore azureKeyVaultToCertStore in result.AzureKeyVaultToCertStore)
            {
                if (string.IsNullOrWhiteSpace(azureKeyVaultToCertStore.StoreName))
                {
                    throw new ArgumentException($"{errorPrefix} {nameof(azureKeyVaultToCertStore.StoreName)} is null or empty");
                }

                if (azureKeyVaultToCertStore.StoreLocation is null)
                {
                    throw new ArgumentNullException($"{errorPrefix} {nameof(azureKeyVaultToCertStore.StoreLocation)} is null");
                }
            }
        }

        if (result?.FileToCertStore != null)
        {
            foreach (FileToCertStore fileToCertStore in result.FileToCertStore)
            {
                if (string.IsNullOrWhiteSpace(fileToCertStore.StoreName))
                {
                    throw new ArgumentException($"{errorPrefix} {nameof(fileToCertStore.StoreName)} is null or empty");
                }

                if (fileToCertStore.StoreLocation is null)
                {
                    throw new ArgumentNullException($"{errorPrefix} {nameof(fileToCertStore.StoreLocation)} is null");
                }
            }
        }

        return result;
    }
}