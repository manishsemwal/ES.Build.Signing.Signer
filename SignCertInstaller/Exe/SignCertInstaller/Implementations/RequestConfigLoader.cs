// <copyright file="RequestConfigLoader.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.SignCertInstaller.Implementations;

using System;
using System.Collections.Generic;
using System.IO;
using System.Security;
using ES.Build.Signing.SignCertInstaller.Extensions;
using ES.Build.Signing.SignCertInstaller.Interfaces;
using ES.Build.Signing.SignCertInstaller.Types;
using ES.Build.Signing.Utilities;
using Microsoft.Internal.Windows.Tools.Build.Utilities;
using Newtonsoft.Json;
using TDK;

/// <summary>
/// A class for getting information about the environment
/// </summary>
/// <remarks>
/// Initializes a new instance of the <see cref="RequestConfigLoader"/> class.
/// </remarks>
#pragma warning disable CA1801 // Review unused parameters - used by unit tests
internal sealed class RequestConfigLoader(
    AppSettings? appSettings = null,
    ISCILogger? logger = null,
    ITelemetryContext? telemetryContext = null) : IRequestConfigLoader
{
    private AppSettings AppSettings { get; } = appSettings ?? AppSettings.Instance;

    private ISCILogger Log { get; } = logger ?? SCILogger.Instance;
    private ITelemetryContext TelemetryContext { get; } = telemetryContext ?? Telemetry.TelemetryContext.Instance;

    /// <summary>
    /// Gets the RequestConfig object from json
    /// </summary>
    /// <returns>A collection that represents the contents of the request configuration files.</returns>
    public List<RequestConfig> GetRequestConfig()
    {
        List<RequestConfig> result = [];

        string[] filePaths = AppSettings.Request ?? [];
        bool filePathsIsNullOrEmpty = filePaths.Length == 0;

        using var w = TelemetryContext.WatchMethod(
        [
            new KVP(
                nameof(AppSettings.Request),
                filePathsIsNullOrEmpty ? $"No {nameof(filePaths)}" : string.Join(';', filePaths))
        ]);

        if (filePathsIsNullOrEmpty)
        {
            throw new InvalidDataException("You must specify at least one request configuration file.");
        }

        // TODO this is os repo dependent, which we really shouldn't have
        string[] fallbackPaths =
        [
            @"%OSBuildToolsRoot%\SignCertInstaller",
            @"%OSBuildToolsRoot%\Ringed\SignCertInstaller"
        ];

        foreach (string filePath in filePaths)
        {
            string? expandedFilePath = null;
            string requestFileName = LongPath.GetFileName(filePath);

            // build file potential file paths
            string[] potentialFilePaths = new string[fallbackPaths.Length + 1];
            potentialFilePaths[0] = filePath;
            for (int i = 0; i < fallbackPaths.Length; i++)
            {
                potentialFilePaths[i + 1] = LongPath.Combine(fallbackPaths[i], requestFileName);
            }

            // look through each potential path, first one is the passed one, the remainder are fallbacks
            foreach (string potentialFilePath in potentialFilePaths)
            {
                string testFilePath = Environment.ExpandEnvironmentVariables(potentialFilePath);
                if (RetryFileHelper.FileExists(testFilePath))
                {
                    // success we found one!
                    expandedFilePath = testFilePath;

                    TelemetryContext.Verbose("Request file found expanded at path",
                    [
                        new KVP(nameof(filePath), filePath),
                        new KVP(nameof(testFilePath), testFilePath),
                    ]);

                    break;
                }

                TelemetryContext.Info("Request file not found at expanded path, trying fallbacks",
                [
                    new KVP(nameof(filePath), filePath),
                    new KVP(nameof(testFilePath), testFilePath),
                ]);
            }

            // we failed to find a file
            if (expandedFilePath is null)
            {
                TelemetryContext.FailedAndThrow(
                    new FileNotFoundException(FormattableString.Invariant($"Request scenario '{filePath}' does not exist or is not accessible"))
                );
            }

            // try and parse the file
            try
            {
                string rawJson = RetryFileHelper.ReadAllText(expandedFilePath, TelemetryContext.Warning).Trim();
                RequestConfig? config = RequestConfig.Deserialize(rawJson)
                    ?? throw new JsonException($"Could not parse the request as a {nameof(RequestConfig)}");

                // Upgrade the config if needed
                (string oldVersion, string newVersion) = config.Upgrade();
                if (oldVersion != newVersion)
                {
                    TelemetryContext.Verbose("Config Upgraded",
                    [
                        new KVP("OldVersion", oldVersion),
                        new KVP("NewVersion", newVersion)
                    ]);
                }

                // validate the config
                List<string> validationErrors = config.Validate();
                if (validationErrors.Count > 0)
                {
                    Log.Error($"🛑 There were errors in the request config file:");
                    foreach (var error in validationErrors)
                    {
                        Log.Error($"🛑 {error}");
                    }
                    Log.Error("🛑 Every Secret in a File Write Scenario must include a Name or one or more Ids, and named secrets must have one or more Key Vault URLs in the parent Scenario.");

                    string msg =
                        $"There were errors in the request config file:{Environment.NewLine}" +
                        $"{string.Join(Environment.NewLine, validationErrors)}{Environment.NewLine}" +
                        "Every Secret in a File Write Scenario must include a Name or one or more Ids, and named secrets must have one or more Key Vault URLs in the parent Scenario.";
                    TelemetryContext.FailedAndThrow(new InvalidDataException(msg));
                }

                TelemetryContext.Info("Request config loaded",
                [
                    new KVP("Path", filePath),
                    new KVP("RequestOwner", config.Owner ?? string.Empty),
                    new KVP("RequestorAreaPath", config.AreaPath ?? string.Empty),
                    new KVP("RequestorDocLink", config.DocLink ?? string.Empty),
                    new KVP("RequestorIcMLink", config.IcMLink ?? string.Empty),
                    new KVP("RequestorIncidentTeam", config.IncidentTeam ?? string.Empty)
                ]);

                result.Add(config);
            }
            catch (Exception e) when (e is IOException or SecurityException)
            {
                TelemetryContext.FailedAndThrow(
                    new InvalidDataException($"Failed to read from '{filePath}'", e)
                );
                return result; // not reachable code
            }
            catch (JsonException e)
            {
                TelemetryContext.FailedAndThrow(
                    new InvalidDataException($"Failed to parse file at '{filePath}'", e)
                );
                return result; // not reachable code
            }
        }

        return result;
    }
}