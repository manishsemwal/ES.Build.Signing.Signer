// <copyright file="OptionsInitializeHelper.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Library;

using System;
using System.Collections.Generic;
using System.Reflection;
using System.Xml;
using ES.Build.Signing.Data.DataModels;

/// <summary>
/// Initialize command options using tool definitions, build config, directory search etc which can be written to response file if required.
/// The same code path is used for generating response file using <see cref="GenerateStaticResponseFileCommand"/>.
/// </summary>
internal sealed class OptionsInitializeHelper
{
    private readonly OptionsBase Command;
    private readonly PropertyInfo[] PropertiesCache;

    /// <summary>
    /// Constructor
    /// </summary>
    /// <param name="command">The command whose options need to be initialized.</param>
    public OptionsInitializeHelper(OptionsBase command)
    {
        Command = command;
        PropertiesCache = Command.PropertiesCache ?? Command.GetType().GetProperties();
    }

    /// <summary>
    /// Initialize all command options.
    /// </summary>
    /// <returns>Parsed build configs used for initializing options.</returns>
    public BuildConfig InitializeOptionsFromDifferentSources()
    {
        BuildConfig config = InitializeOptionsFromBuildConfigAndToolDefinitions();

        // Ensure TheWaysDir is set to valid path before expanding variables.
        // This is useful in media creation environment, where TLT may not be executed to generate tool definitions.
        if (Utilities.ToolDefinitionFileExists(Command.ToolDefinitionsPath, OptionsConstants.TheWaysDirToolSymbolicName) is false &&
            Command.TheWaysDir is not null && Directory.Exists(Variables.ExpandVariables(Command.TheWaysDir!)) is false)
        {
            Command.TheWaysDir = Path.Combine(Command.OSBuildToolsRoot, "TheWays");
        }

        Variables.ExpandAllStringVariables();

        // Initialize options that require additional processing.
        // Make sure that such options are marked with WriteToResponseFileAttribute so that they are written to response file
        // and future signer commands would read the correct value if response file is passed.
        InitializeFileAllowListPathsOption();
        InitializeEsrpCopsOverrideFilesOption();

        // TODO: Uncomment once we handle flight and release signing scenarios in WriteExpirationDateCommand.
        InitializeCacheConfigOptions(config);

        ConvertFilePathsToResourcePathsAndUpdateStaticOptions();
        ConvertEsrpAuthFilePathsToDataPathAndUpdateStaticOptions();

        return config;
    }

    /// <summary>
    /// Initialize options from build config entries.
    /// </summary>
    private BuildConfig InitializeOptionsFromBuildConfigAndToolDefinitions()
    {
        BuildConfig config = new(Command.InputBuildConfigs);
        bool hasToolDefinitions = Utilities.HasToolDefinitions(Command.ToolDefinitionsPath);

        if (config.IsEmpty)
        {
            if (hasToolDefinitions)
            {
                foreach (PropertyInfo propertyInfo in PropertiesCache)
                {
                    SetToolPathOptionValue(propertyInfo);
                }
            }
        }
        else
        {
            foreach (PropertyInfo propertyInfo in PropertiesCache)
            {
                // Preference is given to value from build configuration if it exists.
                string? signingOptionAlias = propertyInfo.GetSigningOptionAliasFromPropertyAttribute();
                string? configValue = config.TryGetConfig(signingOptionAlias);
                if (configValue is not null)
                {
                    SetConfigOptionValue(propertyInfo, configValue);
                }
                else if (hasToolDefinitions)
                {
                    SetToolPathOptionValue(propertyInfo);
                }
            }
        }

        return config;
    }

    /// <summary>
    /// Set option value coming from build config.
    /// </summary>
    /// <param name="propertyInfo">Property to set.</param>
    /// <param name="configValue">Config value set in the configuration files.</param>
    private void SetConfigOptionValue(PropertyInfo propertyInfo, string configValue)
    {
        if (propertyInfo.PropertyType == typeof(string))
        {
            propertyInfo.SetValue(Command, configValue);
        }
        else if (propertyInfo.PropertyType == typeof(bool))
        {
            if (bool.TryParse(configValue, out bool value))
            {
                propertyInfo.SetValue(Command, value);
            }
        }
        else if (propertyInfo.PropertyType == typeof(int))
        {
            if (int.TryParse(configValue, out int value))
            {
                propertyInfo.SetValue(Command, value);
            }
        }
        else if (propertyInfo.PropertyType == typeof(string[]))
        {
            SplitOnAttribute? splitOnAttribute = propertyInfo.GetCustomAttribute<SplitOnAttribute>();
            string? separator = splitOnAttribute?.SplitOn.FirstOrDefault();

            string[] values = configValue.Split(separator, StringSplitOptions.RemoveEmptyEntries);
            propertyInfo.SetValue(Command, values);
        }
    }

    /// <summary>
    /// Update properties marked with ToolPathOptionAttribute to values coming from tool definition files, if it exists.
    /// </summary>
    /// <param name="propertyInfo">Property to set.</param>
    private void SetToolPathOptionValue(PropertyInfo propertyInfo)
    {
        ToolPathOptionAttribute? toolPathOptionAttribute = propertyInfo.GetCustomAttribute<ToolPathOptionAttribute>();
        string? toolPath = toolPathOptionAttribute?.GetToolCommandString(Command.ToolDefinitionsPath);
        if (toolPath is not null)
        {
            propertyInfo.SetValue(Command, toolPath);
        }
    }

    /// <summary>
    /// Create list of xml files that have FileAllowList filter data. These files are owned by feature teams and stay in the OS repo.
    /// </summary>
    private void InitializeFileAllowListPathsOption()
    {
        if (Command.FileAllowListPaths is null &&
            !string.IsNullOrWhiteSpace(Command.SigningFileAllowListDir) && Directory.Exists(Command.SigningFileAllowListDir))
        {
            List<string> fileAllowListPaths = [];
            bool hasXmlErrors = false;
            string[] certificateXmlFiles = Directory.GetFiles(Command.SigningFileAllowListDir, "*.xml");
            foreach (string certificateXmlFile in certificateXmlFiles)
            {
                try
                {
                    XmlDocument xmlDocument = new();
                    xmlDocument.Load(certificateXmlFile);
                    XmlNodeList fileAllowListElements = xmlDocument.GetElementsByTagName(nameof(CertificateInfo.FileAllowList));
                    if (fileAllowListElements.Count > 0)
                    {
                        fileAllowListPaths.Add(certificateXmlFile);
                    }
                }
                catch (XmlException ex)
                {
                    Log.Error(ErrorCodes.AllowListError, $"File {certificateXmlFile} cannot be parsed in the build due to exception {ex}.");
                    hasXmlErrors = true;
                }
            }

            if (hasXmlErrors)
            {
                throw new CommandException($"Unable to add FileAllowList due to xml parse errors.");
            }

            Command.FileAllowListPaths = [.. fileAllowListPaths];
        }
    }

    /// <summary>
    /// Get a list of ESRP COPS files to be read from OS repo and initialize the option.
    /// Ex: 755021502.json, 855021502.json - both are related to DRTM scenario.
    /// </summary>
    /// <exception cref="CommandException">Throw exception to fail command.</exception>
    private void InitializeEsrpCopsOverrideFilesOption()
    {
        if (!string.IsNullOrWhiteSpace(Command.SigningEsrpCopsOverrideListFilePath) &&
            File.Exists(Command.SigningEsrpCopsOverrideListFilePath))
        {
            string[] copsFiles = RetryFileHelper.ReadAllLines(Command.SigningEsrpCopsOverrideListFilePath, Log.InfoTelemetry)
                                 .Where(line => !string.IsNullOrWhiteSpace(line) && !line.TrimStart().StartsWith('#')).ToArray();
            if (copsFiles.Length == 0)
            {
                throw new CommandException(
                            $"Failed to add ESRP COPS override files to response file as {Command.SigningEsrpCopsOverrideListFilePath} doesn't have cops filenames.");
            }

            for (int i = 0; i < copsFiles.Length; i++)
            {
                string copsFilePath = Path.Combine(Command.SigningEsrpConfigDir, copsFiles[i].Trim());
                copsFiles[i] = RetryFileHelper.FileExists(copsFilePath)
                                ? copsFilePath
                                : throw new CommandException(
                                    "Failed to add ESRP COPS override files to response file.",
                                    new FileNotFoundException("ESRP COPS override file not found.", copsFilePath));
            }

            Command.SigningEsrpCopsOverrideFiles = copsFiles;
        }
    }

    /// <summary>
    /// Initialize cache related options from cache.config.
    /// Gives preference to value from build configuration entry if it exists.
    /// </summary>
    /// <param name="config">Parsed build configuration data.</param>
    private void InitializeCacheConfigOptions(BuildConfig config)
    {
        // Keep CacheEnabled value from build config if it exists; else re-assign it from cache.config.
        string? cacheEnabledBuildConfigValue = config.TryGetConfig(OptionsConstants.CacheEnabled);
        if (cacheEnabledBuildConfigValue is null &&
            string.IsNullOrWhiteSpace(Command.CacheConfigPath) is false &&
            File.Exists(Command.CacheConfigPath))
        {
            BuildConfig cacheConfig = new([Command.CacheConfigPath]);
            string? cacheEnabledConfigValue = cacheConfig.TryGetConfig(OptionsConstants.CacheEnabled);
            Command.CacheEnabled = bool.TryParse(cacheEnabledConfigValue, out bool cacheEnabled) ? cacheEnabled : Command.CacheEnabled;
        }
    }

    /// <summary>
    /// Converts signing config entry file path in build config to embedded resource in signing data library
    /// and updates the static options dictionary before writing to response file.
    /// Ex: signing.policy.file points to the file in OS repo "d:\os\src\tools\builddata\policy\windows_signing_policy.xml",
    ///     which will be converted to "policy.windows_signing_policy.xml" pointing to the resource in signing data library.
    /// Helps us in validating policy file changes in TarValon without changing the file in OS repo and affecting OSGTools signer.
    /// </summary>
    private void ConvertFilePathsToResourcePathsAndUpdateStaticOptions()
    {
        string? signingPolicyFilePath = Command.SigningPolicyFile;
        if (signingPolicyFilePath is not null)
        {
            string? resourcePath = ResourceHelper.ConvertFilePathToResourcePath(signingPolicyFilePath);
            if (!string.IsNullOrWhiteSpace(resourcePath))
            {
                Command.SigningPolicyFile = resourcePath;
            }
            else
            {
                // If the conversion failed, log to telemetry and continue to use the value from build config.
                Log.WarningTelemetry("Failed to convert signing policy file path to signing data policy resource path.",
                    [new(OptionsConstants.SigningPolicyFileOption, signingPolicyFilePath)]);
            }
        }
    }

    /// <summary>
    /// Convert ESRP client auth json file path, if it's deployed as of TheWays package, from OS repo to TheWays\TarValon\ESRPConfig path.
    /// "signing.prss.esrpclientauthjson" config is mentioned in build config and buildsvc options and points to the file in OS repo
    /// Example: %sdxroot%\build\config\signing\esrp\auth_csd_flight.json
    /// Some auth json files are now added to data library, deployed as part of TheWays package and removed from OS src.
    /// Hence the above config value should be updated to point the file path in TheWays package so that we can ring deploy any changes to such files.
    /// However some files like xbox auth files and auth_mc are maintained in the OS repo and will not be part of TheWays package.
    /// This method checks if the given file (value of "signing.prss.esrpclientauthjson") exists in TheWays package path:
    /// - If yes, updates the config value to point to the file in TheWays package.
    /// - else, continues to use the config path.
    /// </summary>
    private void ConvertEsrpAuthFilePathsToDataPathAndUpdateStaticOptions()
    {
        string? authFilePathFromConfig = Command.SigningPrssEsrpClientAuthJson;
        if (authFilePathFromConfig is not null)
        {
            string authFileName = Path.GetFileName(authFilePathFromConfig);
            string esrpClientAuthJsonPath = Path.Combine(Command.EsrpClientAuthCertsDir, authFileName);
            if (RetryFileHelper.FileExists(esrpClientAuthJsonPath))
            {
                Command.SigningPrssEsrpClientAuthJson = esrpClientAuthJsonPath;
            }
        }
    }
}