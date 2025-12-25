// <copyright file="TelemetryOptionsBase.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Library;

using System.ComponentModel;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.Json;
using AutoMapper.Internal;
using ES.Build.Signing.Library.Telmetry;
using TDK;

/// <summary>
/// Extends <see cref="OptionsBase"/> to provide common support for verbs that emit telemetry.
/// </summary>
/// <seealso cref="OptionsParser"/>
public abstract class TelemetryOptionsBase : OptionsBase
{
    /// <summary>
    /// Used to store the telemetry instance
    /// </summary>
    private ITelemetryContext? TelemetryInstance;

    /// <summary>
    /// To detect redundant calls to Dispose.
    /// </summary>
    private bool Disposed;

    /// <summary>
    /// Gets or sets the Application Insights instrumentation key override
    /// Optional: An empty key will not log telemetry to AppInsights.
    /// </summary>
    [Description("The Application Insights Instrumentation Key override.")]
    [DefaultValue(null)]
    public string? InstrumentationKey { get; set; }

    /// <summary>
    /// Initialize the logger, telemetry and other common functionality.
    /// </summary>
    /// <param name="commandName">The command name</param>
    protected override void Initialize(string commandName)
    {
        base.Initialize(commandName);

        // SessionID is very important to look up a log like file for this run in Telemetry
        Variables.WorkflowId = $"{Variables.WBABuildGuid?.Trim("{}".ToCharArray())}_{Variables.SessionGuid:D}";

        // Initialize the Telemetry Context to start telemetry listeners
        TelemetryInstance ??= TelemetryContext.Telemetry;

        Log.Info($"[STARTING]: {commandName}");

        // Add to telemetry any options passed in that we do not handle so we can fix in future
        ReadOnlySpan<string> unknownOptions = UnknownOptions;
        if (unknownOptions.Length > 0)
        {
            string delimitedOptions = string.Join(", ", unknownOptions.ToArray());
            Log.UpsertToSummary(new KVP(LogConstants.UnknownOptionsTelemetryKey, delimitedOptions));
            Log.Info($"Unknown options: {delimitedOptions}. Please define C# properties in the command to read its value.");
        }
    }

    /// <summary>
    /// Logs telemetry summary.
    /// If an error is observed, will [LogTelemetryError]; otherwise [LogTelemetrySuccessSummary]
    /// </summary>
    /// <param name="commandName">The command name</param>
    /// <returns>The exit code</returns>
    protected int LogTelemetrySummary(string commandName, int exitCode)
    {
        string formattedSessionID = $"SessionId: {Variables.SessionGuid:D}";
        if (Log.LoggedError)
        {
            //If latest Error code is present assign that to the exitcode
            if (Log.LastErrorCode != ErrorCodes.None)
            {
                exitCode = (int)Log.LastErrorCode;
            }
            // Else default error, change the exit code so callers of our tool know there was a failure
            else if (exitCode is default(int))
            {
                exitCode = ExitCode_UnknownFailure;
            }

            //Error code is passed again, as the other overload of Log.Error defaults the error code.
            Log.Error(Log.LastErrorCode, $"[FAILED]: {commandName} with {formattedSessionID}",
            [
                new KVP(nameof(commandName), commandName),
                new KVP(nameof(exitCode), exitCode.ToString())
            ]);
        }
        else if (exitCode is default(int))
        {
            Log.Info($"[COMPLETED]: {commandName} successfully with {formattedSessionID}",
            [
                new KVP(nameof(exitCode), exitCode.ToString())
            ]);
        }
        else
        {
            Log.Warning($"[COMPLETED]: Unexpected exit code found for '{commandName}' with {formattedSessionID}",
            [
                new KVP(nameof(commandName), commandName),
                new KVP(nameof(exitCode), exitCode.ToString())
            ]);
        }

        TelemetryContext.Telemetry.Summary(new TelemetrySummary(exitCode));

        return exitCode;
    }

    /// <summary>
    /// Gathers all public property names and values from this object instance
    /// along with the <see cref="VerbNameAttribute"/> (if set) and uses this
    /// context to initialize an <see cref="ITelemetryWatcher"/>.
    /// </summary>
    /// <param name="methodName">The name of the calling method (inferred automatically; this is provided as an override)</param>
    /// <remarks>Should be invoked with using as the returned object implements <see cref="IDisposable"/></remarks>
    /// <returns>A telemetry watcher</returns>
    protected ITelemetryWatcher WatchRun([CallerMemberName] string? methodName = null)
    {
        // get the type of the verb
        Type t = GetType();

        // get the name of the verb
        string? verbName = t.GetCustomAttributes<VerbNameAttribute>()
            .FirstOrDefault()
            ?.Name
            ?? string.Empty;

        List<KVP> kvpSummaryCollection = [new KVP(nameof(verbName), verbName)];
        List<KVP> kvpDelayLogSummaryCollection =
        [
            new KVP(nameof(verbName), verbName),
            new KVP(nameof(Environment.ProcessId), Environment.ProcessId.ToString()),
        ];

        PropertyInfo[] properties = PropertiesCache ?? t.GetProperties();
        foreach (PropertyInfo p in properties)
        {
            string? propertyValue = p.GetValue(this)?.ToString();
            if (!string.IsNullOrWhiteSpace(propertyValue))
            {
                KVP kvpToAdd;

                // When we output the files to sign, there is duplication in path between the BuildDirectory and the Files
                // We want to remove the BuildDirectory from the path to reduce the size of the telemetry
                if (p.Name == nameof(AuthenticodeSignCommand.Files))
                {
                    string buildDir = Variables.MakeDir ??= Environment.CurrentDirectory;
                    string[] files = p.GetValue(this) as string[] ?? [];
                    List<string> trimmedFiles = new(files.Length);
                    foreach(string file in files)
                    {
                        if(file.StartsWith(buildDir))
                        {
                            trimmedFiles.Add(file.Substring(buildDir.Length));
                        }
                        else
                        {
                            trimmedFiles.Add(file);
                        }
                    }

                    kvpToAdd = new(p.Name, JsonSerializer.Serialize(trimmedFiles));
                }
                else
                {
                    kvpToAdd = new(p.Name, p.GetMemberType() switch
                    {
                        { Name: "String[]" } => JsonSerializer.Serialize(p.GetValue(this)),
                        _ => propertyValue
                    });
                }

                if (IsSummaryEventProperty(p))
                {
                    kvpSummaryCollection.Add(kvpToAdd);
                }
                else
                {
                    kvpDelayLogSummaryCollection.Add(kvpToAdd);
                }
            }
        }

        Log.InfoTelemetry("DelayLogSummary", kvp: kvpDelayLogSummaryCollection);
        kvpSummaryCollection.ForEach(k => Log.UpsertToSummary(k));
        Log.UpsertToSummary(new KVP(nameof(Environment.CommandLine), Environment.CommandLine));

        return TelemetryContext.Telemetry.WatchMethod(null, methodName);
    }

    /// <summary>
    /// Dispose resources
    /// </summary>
    /// <param name="disposing">true if disposing</param>
    protected override void Dispose(bool disposing)
    {
        if (Disposed)
        {
            return;
        }

        if (disposing)
        {
            // If we do not call dispose on telemetry, we will not flush the summary event
            TelemetryInstance?.Dispose();
            TelemetryInstance = null;
        }

        Disposed = true;
        base.Dispose(disposing);
    }

    /// <summary>
    /// Determines whether property has [OptionsConstants.SummaryEvent] category attribute
    /// </summary>
    /// <param name="propertyInfo">The property info</param>
    /// <returns>True if property has [OptionsConstants.SummaryEvent] category attribute; otherwise false</returns>
    private static bool IsSummaryEventProperty(PropertyInfo propertyInfo)
    {
        Attribute? attribute = propertyInfo?.GetCustomAttributes(typeof(CategoryAttribute)).FirstOrDefault();
        if (attribute is not null and CategoryAttribute categoryAttribute)
        {
            if (categoryAttribute.Category is not null and OptionsConstants.SummaryEvent)
            {
                return true;
            }
        }

        return false;
    }
}