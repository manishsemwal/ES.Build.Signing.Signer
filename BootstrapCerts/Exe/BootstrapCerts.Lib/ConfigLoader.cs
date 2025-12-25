// ---------------------------------------------------------------------------
// <copyright file="ConfigLoader.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ---------------------------------------------------------------------------
using System.Runtime.CompilerServices;

[assembly: InternalsVisibleTo("BootstrapCerts.Tests")]
namespace Microsoft.Internal.Windows.Build.Signing.CertInstallation;

/// <summary>
/// Provides functions to monitor for the existence of files and specific text within files, and read and write updates to a status file.
/// </summary>
public static class ConfigLoader
{
    /// <summary>
    /// Loads the first valid config file found from <paramref name="configFiles"/> into a BuildConfig object. If none are found before <paramref name="maxWait"/> expires, loads <paramref name="defaultConfig"/>
    /// </summary>
    /// <param name="configFiles">The set of merged build configuration files to look for.</param>
    /// <param name="defaultConfig">The default build configuration file to use if others cannot be found.</param>
    /// <param name="maxWait">The maximum number of seconds to wait before reverting to <paramref name="defaultConfig"/></param>
    /// <param name="telemetry">The caller's telemetry context.</param>
    /// <param name="warning">Warning text that is passed to the caller if a valid merged config is not found.</param>
    /// <returns>A BuildConfig object that represents the contents of the found file.</returns>
    public static BuildConfig GetBuildConfig(string[] configFiles, string defaultConfig, int maxWait, ITelemetryContext? telemetry, out List<KVP> warning)
    {
        using ITelemetryWatcher? _ = telemetry?.WatchMethod(
        [
            new KVP("ConfigFiles", string.Join(", ", configFiles)),
            new KVP("DefaultConfig", defaultConfig),
            new KVP("MaxWaitTime", maxWait.ToString())
        ]);

        List<string> filesToCheck = [.. configFiles], filesNotFound = [], invalidFiles = [], missingValues = [], lockedFiles = [];
        warning = [];

        // get the end time
        DateTimeOffset endTime = DateTimeOffset.UtcNow.AddSeconds(maxWait);
        do
        {
            // Try to find a merged config file
            for (int i = 0; i < filesToCheck.Count; i++)
            {
                string fileToCheck = filesToCheck[i];
                try
                {
                    // If we find a good one, return it.
                    var config = LoadIfValid(fileToCheck);
                    telemetry.Info("ConfigLoaded", "FoundAt", fileToCheck);
                    return config;
                }
                catch (IOException ex)
                {
                    // File not found, or still locked, so take a note and try the next one.
                    if (ex.Message.Contains("The process cannot access the file"))
                    {
                        lockedFiles.Add(fileToCheck);
                    }
                    else
                    {
                        filesNotFound.Add(fileToCheck);
                    }
                }
                catch (BuildConfigurationException ex)
                {
                    // This file is invalid, take it out of the pool
                    invalidFiles.Add(fileToCheck);
                    missingValues.Add(ex.Message);
                    filesToCheck.Remove(fileToCheck);
                    i--;
                }
            }

            // Wait between checks so we're not wasting compute resources
            if (maxWait > 0)
            {
                Console.Write(".");
                Thread.Sleep(1000);
            }
        }
        while (DateTimeOffset.UtcNow < endTime);

        // We couldn't get a valid merged config, so give a warning...
        KVP[] warnings =
        [
            // Have to use Distinct due to occasional race conditions causing duplicate entries
            new KVP("ConfigFilesLocked", string.Join(", ", lockedFiles.Distinct())),
            new KVP("ConfigFilesNotFound", string.Join(", ", filesNotFound.Distinct())),
            new KVP("ConfigFilesNotValid", string.Join(", ", invalidFiles.Distinct())),
            new KVP("MissingConfigValues", string.Join(", ", missingValues.Distinct()))
        ];

        telemetry?.Verbose(warnings);
        warning = [.. warning, .. warnings.Where(w => w.Value?.Length > 0)];

        //...and load the default config.
        try
        {
            var config = LoadIfValid(defaultConfig);
            telemetry.Info("ConfigLoaded", "Default", defaultConfig);
            return config;
        }
        catch (Exception ex)
        {
            throw new BuildConfigurationException($"Could not load build configuration from default config file at {defaultConfig}", ex);
        }
    }

    /// <summary>
    /// Returns a BuildConfig object that represents the given file if it is a valid config file. Throws a BuildConfigurationException otherwise.
    /// </summary>
    /// <param name="file">A build configuration file.</param>
    /// <returns>A BuildConfig object if valid.</returns>
    /// <exception cref="BuildConfigurationException">The file was missing one or more required fields.</exception>
    internal static BuildConfig LoadIfValid(string file)
    {
        var config = new BuildConfig(Environment.ExpandEnvironmentVariables(file));
        const string akvConfigurationKey = "SIGNING.POLICY.AKVCONFIGURATION";

        if (!config.IsDefined(akvConfigurationKey))
        {
            throw new BuildConfigurationException(file, akvConfigurationKey);
        }

        if (config.IsDefined("UseAzureARC") && !config.IsDefined("TenantID"))
        {
            throw new BuildConfigurationException(config.ConfigFile, ["UseAzureARC"], ["TenantID"]);
        }

        // Make sure that if we have any of the fields for cert auth, we have all of them.
        string[] authcertvars = ["signing.policy.akvcertinstall.AuthCertSubjectName", "signing.policy.akvcertinstall.AuthCertStoreName", "signing.policy.akvcertinstall.AuthCertStoreLocation"];
        List<string> defined = authcertvars.Where(a => config.IsDefined(a)).ToList();
        List<string> undefined = authcertvars.Except(defined).ToList();

        bool isOverrideAuthSettingsDefined = config.IsDefined("signing.policy.akvcertinstall.overrideRequestConfigAuthSettings");
        if (isOverrideAuthSettingsDefined && defined.Count != authcertvars.Length)
        {
            throw new BuildConfigurationException(config.ConfigFile, [.. defined], [.. undefined]);
        }

        return defined.Count == 0 || undefined.Count == 0
            ? config
            : throw new BuildConfigurationException(config.ConfigFile, [.. defined], [.. undefined]);
    }

    internal static string GetAkvConfigurationValue(string configValue)
    {
        const string secretsServiceListFileExt = ".list";
        try
        {
            configValue = Environment.ExpandEnvironmentVariables(configValue);

            List<string> configPaths = [];
            if (!File.Exists(configValue))
            {
                throw new BuildConfigurationException($"{configValue} does not exist");
            }

            List<string> configLists = [];
            if (configValue.EndsWith(secretsServiceListFileExt, StringComparison.OrdinalIgnoreCase))
            {
                bool any = false;
                foreach (string configFileLine in File.ReadAllLines(configValue))
                {
                    if (string.IsNullOrWhiteSpace(configFileLine) is true)
                    {
                        continue;
                    }

                    configLists.Add(Environment.ExpandEnvironmentVariables(configFileLine));
                    any = true;
                }

                if(any is false)
                {
                    throw new BuildConfigurationException($"{configValue} is a list type, but doesn't contain any paths");
                }
            }
            else
            {
                configLists.Add(configValue);
            }

            return string.Join(",", configLists);
        }
        catch (Exception ex) when (
            ex is IOException
            || ex is ArgumentException
            || ex is NotSupportedException
            || ex is UnauthorizedAccessException
        )
        {
            throw new BuildConfigurationException($"Could not load request config list file", ex);
        }
    }
}
