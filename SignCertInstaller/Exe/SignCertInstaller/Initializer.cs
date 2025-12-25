// <copyright file="Initializer.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.SignCertInstaller;

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Reflection;
using ES.Build.Signing.SignCertInstaller.Types;
using ES.Build.Signing.Utilities;
using Microsoft.Extensions.Configuration;

/// <summary>
/// The <see cref="ContainerBuilder"/>s for each operation
/// </summary>
public static class Initializer
{
    /// <summary>
    /// The print help option
    /// </summary>
    public const string PrintHelp = "PRINT_HELP";

    /// <summary>
    /// Validates the command line arguments
    /// </summary>
    /// <param name="args">The command line arguments</param>
    /// <returns>The error message if something unexpected; otherwise null</returns>
    public static string? ValidateArgs(string[] args)
    {
        if (args is null)
        {
            return $"Cannot {nameof(ValidateArgs)}. {nameof(args)} is null.";
        }

        string[] validNames = typeof(AppSettings).GetProperties()
            .Select(p => p.Name)
            .ToArray();

        // Exit on /help or invalid arguments
        foreach (string arg in args)
        {
            string varName = arg.Split('=', ':')[0].TrimStart('/', '-');

            if (arg[0] is '?' ||
                (arg.Length > 1 && arg[1] is '?') ||
                (arg.Length >= 4 && arg.ToUpperInvariant().Contains("HELP", StringComparison.Ordinal)))
            {
                return PrintHelp;
            }

            if (arg[0] is not '/' and not '-')
            {
                return $"Invalid argument: '{varName}' -- Arguments must start with '/' or '-'.";
            }

            if (validNames.Contains(varName, StringComparer.OrdinalIgnoreCase) is false)
            {
                return $"Argument '{varName}' not recognized by SignCertInstaller";
            }
        }

        return null;
    }

    /// <summary>
    /// Parses the command line arguments and sets the AppSettings properties
    /// </summary>
    /// <param name="args">The command line arguments</param>
    [RequiresUnreferencedCode("configuration.Get<T>() has this tag, so we need this tag (annoyingly)")]
    public static void SetAppSettings(string[] args)
    {
        PropertyInfo[] appSettingsPropertyInfoCollection = typeof(AppSettings).GetProperties();

        // Workarounds for formatting args to supported ConfigurationBuilder command line format
        string[] expandedArgs = PopulateBooleans(args, appSettingsPropertyInfoCollection);
        expandedArgs = PopulateArrays(expandedArgs, appSettingsPropertyInfoCollection);

        IConfigurationRoot configuration = new ConfigurationBuilder()
            .AddCommandLine(expandedArgs)
            .Build();

        AppSettings.Instance = configuration.Get<AppSettings>() ?? AppSettings.Instance;

        RetryFileHelper.RetryCount = 3;
        RetryFileHelper.RetryDelayMilliseconds = 1000;
    }

    /// <summary>
    /// Formats array arguments to work with ConfigurationBuilder.AddCommandLine parsers.
    /// Expected format is {name}:{index}, but that is not natural to pass in from a user perspective,
    /// so we allow comma or semicolon delimited list and will do the conversion here
    /// </summary>
    /// <param name="args">The command line args</param>
    /// <param name="appSettingsPropertyInfoCollection">The AppSettings property info collection</param>
    /// <returns>The formatted args</returns>
    public static string[] PopulateArrays(string[]? args, PropertyInfo[] appSettingsPropertyInfoCollection)
    {
        ArgumentNullException.ThrowIfNull(args, nameof(args));
        ArgumentNullException.ThrowIfNull(appSettingsPropertyInfoCollection, nameof(appSettingsPropertyInfoCollection));

        List<string> formattedArgs = [];

        // Get all the array property names
        HashSet<string> arrayPropertyNames = appSettingsPropertyInfoCollection.Where(p => p.PropertyType == typeof(string[])).Select(p => p.Name).ToHashSet();

        for (int i = 0; i < args?.Length; i++)
        {
            bool argUpdated = false;

            string argName = args[i].TrimStart('/');

            int indexOfEqualsCharacter = argName.IndexOf('=', StringComparison.Ordinal);
            if (indexOfEqualsCharacter != -1)
            {
                string paramName = argName[..indexOfEqualsCharacter];
                string paramValue = argName[(indexOfEqualsCharacter + 1)..];

                if (IsSwitchPrefix(args[i]) &&
                    arrayPropertyNames.Contains(paramName, StringComparer.OrdinalIgnoreCase))
                {
                    string[] arrayValues = paramValue.Split(',', ';');
                    for (int j = 0; j < arrayValues.Length; ++j)
                    {
#pragma warning disable CS0618 // Type or member is obsolete
                        // Replace legacy name for new name so we have backwards compatibility
                        paramName = paramName.EqualsIgnoreCase(nameof(AppSettings.Instance.KeyVaultSetsConfiguration))
                            ? paramName.Replace(nameof(AppSettings.Instance.KeyVaultSetsConfiguration), nameof(AppSettings.Instance.Request), StringComparison.OrdinalIgnoreCase)
                            : paramName;
#pragma warning restore CS0618 // Type or member is obsolete

                        formattedArgs.Add($"/{paramName}:{j}={arrayValues[j]}");
                        argUpdated = true;
                    }
                }
            }

            if (argUpdated is false)
            {
                formattedArgs.Add(args[i]);
            }
        }

        return [.. formattedArgs];
    }

    /// <summary>
    /// Enables boolean arguments to be added to AppSettings without having to specify "true"
    /// </summary>
    /// <param name="args">The command line args</param>
    /// <param name="appSettingsPropertyInfoCollection">The AppSettings property info collection</param>
    /// <returns>The formatted args</returns>
    public static string[] PopulateBooleans(string[]? args, PropertyInfo[] appSettingsPropertyInfoCollection)
    {
        ArgumentNullException.ThrowIfNull(args, nameof(args));
        ArgumentNullException.ThrowIfNull(appSettingsPropertyInfoCollection, nameof(appSettingsPropertyInfoCollection));

        List<string> formattedArgs = [];
        HashSet<string> booleanPropertyNames = appSettingsPropertyInfoCollection.Where(p => p.PropertyType == typeof(bool)).Select(p => p.Name).ToHashSet();

        for (int i = 0; i < args?.Length; i++)
        {
            formattedArgs.Add(args[i]);
            string argName = args[i].TrimStart('/');

            if (IsSwitchPrefix(args[i]) &&
                booleanPropertyNames.Any(p => argName.EqualsIgnoreCase(p)) &&
                (i + 1 == args.Length || IsSwitchPrefix(args[i + 1])))
            {
                formattedArgs.Add("true");
            }
        }
        return [.. formattedArgs];
    }

    /// <summary>
    /// Determines if the switch starts with / or -
    /// </summary>
    /// <param name="arg">The argument to check</param>
    /// <returns>True if the string starts with / or -; otherwise false</returns>
    private static bool IsSwitchPrefix(string arg) => arg.StartsWith("/", StringComparison.Ordinal) || arg.StartsWith("-", StringComparison.Ordinal);
}