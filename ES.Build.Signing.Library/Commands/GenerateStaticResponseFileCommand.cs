// <copyright file="GenerateStaticResponseFileCommand.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

// Ignore Spelling: Valon

namespace ES.Build.Signing.Library;

using System.ComponentModel;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;

/// <summary>
/// Command to generate static response file, which will be used as input when TarValon is invoked with other commands.
/// </summary>
[Description("Generate static response file for TarValon.")]
[VerbName("GenerateStaticResponseFile")]
[SupportSpaceAsOptionValueSeparator]
public sealed class GenerateStaticResponseFileCommand : TelemetryOptionsBase
{
    /// <summary>
    /// Gets or sets the path to response file to be created.
    /// </summary>
    [DefaultValue(null)]
    [Aliases("rsp")]
    public string? ResponseFilePath { get; set; }

    /// <summary>
    /// Gets or sets the path to feature flag marker file to determine if TarValon is enabled.
    /// </summary>
    [DefaultValue(null)]
    public string? TarValonEnabledFeatureFlagPath { get; set; }

    /// <summary>
    /// Initialize the logger, telemetry and other common functionality.
    /// </summary>
    /// <param name="commandName">The command name</param>
    protected override void Initialize(string commandName)
    {
        // We don't want to write anything to stdout as this command gets called from signer.cmd and some commands
        // don't expect verbose info on stdout. Telemetry is good enough.
        LogVerboseInfoToStdOut = false;

        base.Initialize(commandName);

        ResponseFilePath ??= Utilities.GetToolCommandString(ToolDefinitionsPath, "SIGNING_STATIC_RESPONSE_FILE")
                                ?? Path.Combine(MachineDataSigning, GenericConstants.SignerResponseFileName);

        TarValonEnabledFeatureFlagPath ??= Utilities.GetToolCommandString(ToolDefinitionsPath, "TARVALON_FEATUREFLAG")
                                            ?? Path.Combine(MachineDataSigning, "tarvalon.enabled.marker");
    }

    /// <summary>
    /// This method gets called once arguments are fully parsed.
    /// </summary>
    /// <returns>Exit code for the command - zero is success.</returns>
    protected override int Run()
    {
        int returnCode = ExitCode_Success;

        try
        {
            Initialize(nameof(GenerateStaticResponseFileCommand));
            using ITelemetryWatcher w = WatchRun();

            // To indicate that the response file was passed to other commands.
            // This should be written to response file so that later commands can read and take decision.
            IsResponseFileProvided = true;

            // Write all option value pairs to the response file.
            CreateResponseFile();
        }
        catch (GenerateStaticResponseFileException ex)
        {
            Log.Error(ErrorCodes.GenerateStaticResponseFileError, $"Exception when running command {nameof(GenerateStaticResponseFileCommand)}: {ex}");
            returnCode = (int)ErrorCodes.GenerateStaticResponseFileError;
        }
        catch (CommandException ex)
        {
            Log.Error(ErrorCodes.GenerateStaticResponseFileError, $"Exception when running command {nameof(GenerateStaticResponseFileCommand)}: {ex}");
            returnCode = (int)ErrorCodes.GenerateStaticResponseFileError;
        }
        catch (Exception ex)
        {
            Log.Error(ErrorCodes.UnhandledException, $"Unhandled exception when running command {nameof(GenerateStaticResponseFileCommand)}");
            Log.Exception(ErrorCodes.UnhandledException, ex);
            returnCode = (int)ErrorCodes.UnhandledException;
        }

        return LogTelemetrySummary(nameof(GenerateStaticResponseFileCommand), exitCode: returnCode);
    }

    /// <summary>
    /// Create the response file <see cref="ResponseFilePath"/>
    /// Writes response file only if the content is different.
    /// Holds a mutex on response file path to synchronize write between process calls.
    /// This also takes care of creating the tarvalon enabled marker file. Can be removed once we deprecate OSGTools signer.
    /// </summary>
    private void CreateResponseFile()
    {
        string responseFileContent = ConstructResponseFileContent();

        // Sanitize when constructing mutex name containing file path.
        string mutexNameSuffix = ResponseFilePath!.Replace(':', '_').Replace('\\', '_').Replace(' ', '_');
        string mutexName = $"Global\\Signing_{mutexNameSuffix}";
        using Mutex mutex = new(false, mutexName);
        bool mutexAcquired = WaitOnMutex(mutex, 10000);
        try
        {
            CreateTarValonFeatureFlagMarker();

            if (RetryFileHelper.FileExists(ResponseFilePath!) is false)
            {
                RetryFileHelper.WriteAllText(ResponseFilePath!, responseFileContent, Log.InfoTelemetry);
            }
            else
            {
                // Write to response file again only if the content to be written is different.
                string newContentHash = CalculateSHA256Hash(responseFileContent);
                string existingResponseFileContentHash = CalculateSHA256Hash(RetryFileHelper.ReadAllText(ResponseFilePath!, Log.InfoTelemetry));
                if (!string.Equals(existingResponseFileContentHash, newContentHash, StringComparison.OrdinalIgnoreCase))
                {
                    // Delete and then write the file due to BXL DenyWrite ACL set.
                    RetryFileHelper.DeleteFile(ResponseFilePath!, Log.InfoTelemetry);
                    RetryFileHelper.WriteAllText(ResponseFilePath!, responseFileContent, Log.InfoTelemetry);
                }
                else
                {
                    try
                    {
                        // Make an effort to update LastWriteTime if we are not writing to the file,
                        // because the file path is used as nmake target in OS signing prebuild
                        // which uses the file modification time to determine if the target is out of date.
                        File.SetLastWriteTime(ResponseFilePath!, DateTime.Now);
                    }
                    catch (Exception)
                    {
                        // Ignore errors. Worst case the nmake target is executed again and invokes generate response file command.
                    }
                }
            }
        }
        finally
        {
            if (mutexAcquired)
            {
                mutex.ReleaseMutex();
            }
        }
    }

    /// <summary>
    /// Construct the string content to be written to response file from the key value pairs.
    /// Each key value pair is written in format: /option=value
    /// </summary>
    /// <returns>Response file content.</returns>
    private string ConstructResponseFileContent()
    {
        Dictionary<string, string> optionsToWrite = new(StringComparer.OrdinalIgnoreCase);
        AddSigningConfigEntriesToStaticOptions(optionsToWrite);

        // Finally add the options with values initialized in OptionsBase to the options map.
        AddOptionsToStaticOptionsMap(optionsToWrite);

        StringBuilder responseFileContentBuilder = new();
        foreach (KeyValuePair<string, string> option in optionsToWrite.OrderBy(o => o.Key))
        {
            string optionValue = $"/{option.Key}={option.Value}";
            responseFileContentBuilder.AppendLine(optionValue);
        }

        string responseFileContent = responseFileContentBuilder.ToString();
        Log.UpsertToSummary(new KVP("ResponseFileContent", responseFileContent));

        return responseFileContent;
    }

    /// <summary>
    /// Add all signing related build config entries to static options map which will be written to the response file.
    /// </summary>
    private void AddSigningConfigEntriesToStaticOptions(Dictionary<string, string> optionsToWrite)
    {
        BuildConfig config = ConfigData ?? new(InputBuildConfigs);
        IEnumerable<KVP> signingConfigEntries = config.GetSigningConfigs();

        // Skip the unknown options.
        foreach (KVP signingConfigEntry in signingConfigEntries.Where(entry => !OptionsConstants.UnknownArgumentsToIgnore.ContainsIgnoreCase($"/{entry.Key}")))
        {
            string configValue = signingConfigEntry.Value is not null ? Variables.ExpandVariables(signingConfigEntry.Value) : string.Empty;
            optionsToWrite[signingConfigEntry.Key.ToLowerInvariant()] = configValue.ToLowerInvariant();
        }
    }

    /// <summary>
    /// Add options marked with WriteOptionToResponseFileAttribute to the static options map which will be written to the response file.
    /// </summary>
    /// <param name="optionsToWrite"></param>
    private void AddOptionsToStaticOptionsMap(Dictionary<string, string> optionsToWrite)
    {
        PropertyInfo[] properties = PropertiesCache ?? GetType().GetProperties();
        foreach (PropertyInfo propertyInfo in properties.Where(p => p.GetCustomAttribute<WriteOptionToResponseFileAttribute>() is not null))
        {
            object? value = propertyInfo.GetValue(this);
            if (value is not null)
            {
                string optionValue = string.Empty;
                if (value is Array a)
                {
                    SplitOnAttribute? splitOnAttribute = propertyInfo.GetCustomAttribute<SplitOnAttribute>();
                    string? separator = splitOnAttribute?.SplitOn.FirstOrDefault();
                    optionValue = separator is not null
                        ? string.Join(separator, a.Cast<object>().Select(o => o.ToString()))
                        : string.Join(",", a.Cast<object>().Select(o => o.ToString()));
                }
                else
                {
                    optionValue = value.ToString();
                }

                string optionName = propertyInfo.GetSigningOptionAliasFromPropertyAttribute() ?? propertyInfo.Name;
                optionsToWrite[optionName.ToLowerInvariant()] = optionValue.ToLowerInvariant();
            }
        }
    }

    /// <summary>
    /// Waits to acquire the mutex for the specified time.
    /// </summary>
    /// <param name="mutex">Mutex on which the app will wait.</param>
    /// <param name="timeout">Amount of time to wait.</param>
    /// <returns>true if mutex was acquired; otherwise false</returns>
    private static bool WaitOnMutex(Mutex mutex, int timeout)
    {
        try
        {
            return mutex.WaitOne(timeout);
        }
        // The process holding the named mutex could crash without releasing it, leading to AbandonedMutexException for other waiting processes.
        // Return true since whichever process gets the exception, gets ownership of the mutex as well.
        catch (AbandonedMutexException)
        {
            return true;
        }
    }

    /// <summary>
    /// Calculate SHA256 hash of the input.
    /// </summary>
    /// <param name="input">Input content whose SHA256 hash should be calculated.</param>
    /// <returns>SHA256 hash string of the passed input.</returns>
    private static string CalculateSHA256Hash(string input)
    {
        byte[] inputBytes = Encoding.UTF8.GetBytes(input);
        byte[] hashBytes = SHA256.HashData(inputBytes);

        return BitConverter.ToString(hashBytes);
    }

    /// <summary>
    /// Always write marker file since we don't want to read from config anymore and TarValon is always enabled.
    /// This is kept for backward compatibility with previous version of TarValon so that we don't break IC branch switch scenarios.
    /// </summary>
    private void CreateTarValonFeatureFlagMarker()
    {
        if (RetryFileHelper.FileExists(TarValonEnabledFeatureFlagPath!) is false)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(TarValonEnabledFeatureFlagPath));
            using FileStream _ = RetryFileHelper.CreateFile(TarValonEnabledFeatureFlagPath!, Log.InfoTelemetry);
        }
    }
}