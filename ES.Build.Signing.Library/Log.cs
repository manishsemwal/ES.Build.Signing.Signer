// <copyright file="Log.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

// Ignore Spelling: kvp Upsert

namespace ES.Build.Signing.Library;

using System.Collections;
using System.Runtime.CompilerServices;
using ES.Build.Signing.Library.Telmetry;

/// <summary>
/// Class used to log to console and telemetry
/// </summary>
public static class Log
{
    /// <summary>
    /// Prefix pattern that build.exe will match on and promote a message to an error and write to build{fre/chk}.err file.
    /// https://www.osgwiki.com/wiki/Build.exe_tool_stdout_parsing
    /// Note that spaces are important for the message to be included in the build{fre/chk}.err file.
    /// </summary>
    public const string SigningErrorPrefix = "SIGNING : error : ";

    /// <summary>
    /// Callback used for processing log messages in tools that takes a dependency on this library
    /// </summary>
    public static Action<SigningLogLevel, string>? Callback { get; set; }

    /// <summary>
    /// True if logged and error, otherwise false
    /// </summary>
    public static bool LoggedError { get; set; }

    /// <summary>
    /// Contains the latest error code
    /// </summary>
    public static ErrorCodes LastErrorCode { get; set; }

    /// <summary>
    /// Logs an error message in a build friendly manner.
    /// <para/>
    /// Example Output: SIGNING: error SGNR0001 : Something failed. You should fix it.
    /// </summary>
    /// <remarks>This is intended for errors that should not immediately halt execution,
    /// but should be reported to the user so they can fix something. Build tools are
    /// expected to make as much valid forward progress as possible and report ALL errors
    /// to the user, not just the first one. This allows the user to see all of their errors
    /// at once, and fix them all at once. The error code is appended to ErrorCodesSeen.
    /// Exceptions should be used for any issues that are "exceptional" and should halt
    /// the flow of execution.
    /// </remarks>
    /// <param name="errorCode">The error code</param>
    /// <param name="message">The error message</param>
    /// <param name="kvp">Optional: The telemetry KVP variables to be logged that show up as customDimensions in telemetry</param>
    /// <param name="mvp">Optional: The telemetry metrics value pair which is the performance metrics in telemetry</param>
    public static void Error(ErrorCodes errorCode, string message, IEnumerable<KVP>? kvp = null, IEnumerable<MVP>? mvp = null)
    {
        ArgumentNullException.ThrowIfNull(message);

        string formattedMessage = $"SGNR{(int)errorCode}: {message}; {nameof(Variables.WorkflowId)}:{Variables.WorkflowId}";

        // Add error to telemetry
        // Get the error code and any other additional information the caller wants to add to the telemetry's custom dimensions key value pairs
        List<KVP> newTelemetryKVP = [new KVP(nameof(errorCode), errorCode.ToString())];

        if (kvp is not null)
        {
            newTelemetryKVP.AddRange(kvp);
        }

        TelemetryLogger.Error(message, kvp: newTelemetryKVP, mvp: mvp);

        TraceMessage(SigningLogLevel.Error, formattedMessage);

        if (kvp is not null)
        {
            foreach (KVP k in kvp)
            {
                TraceMessage(SigningLogLevel.Error, $"{k.Key}:{k.Value}");
            }
        }

        LastErrorCode = errorCode;
    }

    /// <summary>
    /// Logs an exception in a build friendly manner.
    /// <para/>
    /// Example Output: SIGNING: error SGNR0001 : Something failed. You should fix it.
    /// </summary>
    /// <remarks>This is intended for errors that should not immediately halt execution,
    /// but should be reported to the user so they can fix something. Build tools are
    /// expected to make as much valid forward progress as possible and report ALL errors
    /// to the user, not just the first one. This allows the user to see all of their errors
    /// at once, and fix them all at once. The error code is appended to ErrorCodesSeen.
    /// Exceptions should be used for any issues that are "exceptional" and should halt
    /// the flow of execution.
    /// </remarks>
    /// <param name="errorCode">The error code</param>
    /// <param name="exception">The exception message</param>
    /// <param name="message">Optional: A custom log message for this exception</param>
    /// <param name="kvp">Optional: The telemetry KVP variables to be logged that show up as customDimensions in telemetry</param>
    /// <param name="mvp">Optional: The telemetry metrics value pair which is the performance metrics in telemetry</param>
    public static void Exception(ErrorCodes errorCode, Exception exception, string message = null, IEnumerable<KVP>? kvp = null, IEnumerable<MVP>? mvp = null)
    {
        ArgumentNullException.ThrowIfNull(exception);

		string formattedMessage = (message is not null)
            ? $"SGNR{(int)errorCode}: {message}; {exception}; {nameof(Variables.WorkflowId)}:{Variables.WorkflowId}"
            : $"SGNR{(int)errorCode}: {exception}; {nameof(Variables.WorkflowId)}:{Variables.WorkflowId}";

        // Add error to telemetry
        // Get the error code and any other additional information the caller wants to add to the telemetry's custom dimensions key value pairs
        List<KVP> newTelemetryKVP = [new KVP(nameof(errorCode), errorCode.ToString())];

        // TODO: Add to TDK instead
        // Add exception data to telemetry key value pairs
        if (exception.Data is not null && exception.Data.Count != 0)
        {
            foreach (DictionaryEntry entry in exception.Data)
            {
                newTelemetryKVP.Add(new KVP($"{entry.Key}", $"{entry.Value}"));
            }
        }

        if (kvp is not null)
        {
            newTelemetryKVP.AddRange(kvp);
        }

        TelemetryLogger.Exception(message, exception, kvp: newTelemetryKVP, mvp: mvp);

        TraceMessage(SigningLogLevel.Error, formattedMessage);

        if (kvp is not null)
        {
            foreach (KVP k in kvp)
            {
                TraceMessage(SigningLogLevel.Error, $"{k.Key}:{k.Value}");
            }
        }

        LastErrorCode = errorCode;
    }

    /// <summary>
    /// Logs warning message to STDOUT and telemetry.
    /// </summary>
    /// <param name="message">The message to log.</param>
    public static void Warning(string message)
    {
        Warning(message, kvp: null, mvp: null);
    }

    /// <summary>
    /// Logs warning message to STDOUT and telemetry.
    /// </summary>
    /// <param name="message">The message</param>
    /// <param name="kvp">Optional: The telemetry KVP variables to be logged that show up as customDimensions in telemetry</param>
    /// <param name="mvp">Optional: The telemetry metrics value pair which is the performance metrics in telemetry</param>
    public static void Warning(string message, IEnumerable<KVP>? kvp = null, IEnumerable<MVP>? mvp = null)
    {
        ArgumentNullException.ThrowIfNull(message);

        WarningTelemetry(message, kvp, mvp);
        TraceMessage(SigningLogLevel.Warning, $"W! : {message}");

        if (kvp is not null)
        {
            foreach (KVP k in kvp)
            {
                TraceMessage(SigningLogLevel.Warning, $"{k.Key}:{k.Value}");
            }
        }
    }

    /// <summary>
    /// Log the message to STDOUT and telemetry.
    /// Use this method when we want to write verbose info to STDOUT and the command does not
    /// produce any primary output to be used by other programs.
    /// Some callers expect to see only primary output from a command on STDOUT which can then be
    /// read and/or piped to another program.
    /// https://www.osgwiki.com/wiki/Build_Tools_Coding_Standards_and_Best_Practices#Console_output
    /// <see cref="InfoCommandOutput(string, IEnumerable{KVP}?, IEnumerable{MVP}?)"/> to write primary output to STDOUT.
    /// </summary>
    /// <param name="message">The message</param>
    public static void Info(string message)
    {
        Info(message, kvp: null, mvp: null);
    }

    /// <summary>
    /// Log the message to STDOUT and telemetry.
    /// Use this method when we want to write verbose info to STDOUT and the command does not
    /// produce any primary output to be used by other programs.
    /// Some callers expect to see only primary output from a command on STDOUT which can then be
    /// read and/or piped to another program.
    /// https://www.osgwiki.com/wiki/Build_Tools_Coding_Standards_and_Best_Practices#Console_output
    /// <see cref="InfoCommandOutput(string, IEnumerable{KVP}?, IEnumerable{MVP}?)"/> to write primary output to STDOUT.
    /// </summary>
    /// <param name="message">The message</param>
    /// <param name="kvp">Optional: The telemetry KVP variables to be logged that show up as customDimensions in telemetry</param>
    /// <param name="mvp">Optional: The telemetry metrics value pair which is the performance metrics in telemetry</param>
    public static void Info(string message, IEnumerable<KVP>? kvp = null, IEnumerable<MVP>? mvp = null)
    {
        ArgumentNullException.ThrowIfNull(message);

        InfoTelemetry(message, kvp, mvp);
        TraceMessage(SigningLogLevel.Info, message);

        if (kvp is not null)
        {
            foreach (KVP k in kvp)
            {
                TraceMessage(SigningLogLevel.Info, $"{k.Key}:{k.Value}");
            }
        }
    }

    /// <summary>
    /// Writes primary output of a command to STDOUT and telemetry.
    /// Use this method only when 'message' is the primary output of a command on STDOUT,
    /// and we also want the message to be written to telemetry for debugging.
    /// Some callers expect to see only primary output from a command on STDOUT which can then be
    /// read and/or piped to another program.
    /// https://www.osgwiki.com/wiki/Build_Tools_Coding_Standards_and_Best_Practices#Console_output
    /// Don't use this method if we don't have anything specific to write to STDOUT and instead use
    /// <see cref="Info(string)" or <see cref="Info(string, IEnumerable{KVP}?, IEnumerable{MVP}?)"/>/>.
    /// </summary>
    /// <param name="message"></param>
    /// <param name="kvp"></param>
    /// <param name="mvp"></param>
    public static void InfoCommandOutput(string message, IEnumerable<KVP>? kvp = null, IEnumerable<MVP>? mvp = null)
    {
        ArgumentNullException.ThrowIfNull(message);

        InfoTelemetry(message, kvp, mvp);
        TraceMessage(SigningLogLevel.CommandOutput, message);

        if (kvp is not null)
        {
            foreach (KVP k in kvp)
            {
                TraceMessage(SigningLogLevel.CommandOutput, $"{k.Key}:{k.Value}");
            }
        }
    }

    /// <summary>
    /// Logs to [TelemetryLogger.Info]. Use this to log only to telemetry and not the console.
    /// </summary>
    /// <param name="message">The message</param>
    /// <param name="kvp">Optional: The telemetry KVP variables to be logged that show up as customDimensions in telemetry</param>
    /// <param name="mvp">Optional: The telemetry metrics value pair which is the performance metrics in telemetry</param>
    public static void InfoTelemetry(string message, IEnumerable<KVP>? kvp = null, IEnumerable<MVP>? mvp = null)
    {
        TelemetryLogger.Info(message, kvp, mvp);
    }

    /// <summary>
    /// Logs to [TelemetryLogger.Warning]. Use this to log only to telemetry and not the console.
    /// </summary>
    /// <param name="message">The message</param>
    /// <param name="kvp">Optional: The telemetry KVP variables to be logged that show up as customDimensions in telemetry</param>
    /// <param name="mvp">Optional: The telemetry metrics value pair which is the performance metrics in telemetry</param>
    public static void WarningTelemetry(string message, IEnumerable<KVP>? kvp = null, IEnumerable<MVP>? mvp = null)
    {
        TelemetryLogger.Warning(message, kvp, mvp);
    }

    /// <summary>
    /// Appends data to summary events.
    /// Will overwrite a keys value in the key value pair if already written by a previous call.
    /// Last one always wins.
    /// </summary>
    /// <param name="kvp">The telemetry key value pair to be logged that show up as customDimensions in telemetry</param>
    public static void UpsertToSummary(KVP kvp)
    {
        TelemetrySummary.UpsertKVP(kvp);
    }

    /// <summary>
    /// Appends data to summary events.
    /// Will append value to existing keys value in the key value pair if already written by a previous call, separated by newline.
    /// </summary>
    /// <param name="kvp">The telemetry key value pair to be logged that show up as customDimensions in telemetry</param>
    public static void UpsertToSummaryWithAppend(KVP kvp)
    {
        TelemetrySummary.UpsertKVPWithAppend(kvp);
    }

    /// <summary>
    /// Appends data to summary events.
    /// Will overwrite a keys value in the key value pair if already written by a previous call.
    /// Last one always wins.
    /// </summary>
    /// <param name="kvp">The telemetry metric value pair to be logged that show up as customDimensions in telemetry</param>
    public static void UpsertToSummary(MVP mvp)
    {
        TelemetrySummary.UpsertMVP(mvp);
    }

    /// <summary>
    /// Add message to the trace messages. Adds timestamp, class, and method name to the message.
    /// </summary>
    /// <param name="traceLevel">The trace level</param>
    /// <param name="message">The message or string format</param>
    /// <param name="fileName">The filename, that will be used as the "class".</param>
    /// <param name="methodName">The caller method name.</param>
    /// <param name="lineNumber">The caller line number.</param>
    private static void TraceMessage(SigningLogLevel traceLevel, string message, [CallerMemberName] string methodName = null, [CallerFilePath] string fileName = null, [CallerLineNumber] int lineNumber = -1)
    {
        string @class = Path.GetFileNameWithoutExtension(fileName);

        // Errors are always logged to STDERR irrespective of verbosity.
        if (traceLevel == SigningLogLevel.Error)
        {
            string[] errorLines = message.Split(Environment.NewLine);
            foreach (string line in errorLines.Where(l => !string.IsNullOrWhiteSpace(l)))
            {
                string formattedErrorLine = $"{SigningErrorPrefix}{line}";
                Console.Error.WriteLine(formattedErrorLine);
                Callback?.Invoke(traceLevel, formattedErrorLine);
            }
            
            LoggedError = true;
        }
        else
        {
            // STDOUT channel is used for all other log levels, including primary output of the command.
            // If verbosity is desired, always write the formatted message to STDOUT.
            if (Variables.LogVerboseInfoToStdOut)
            {
                string formattedMessage = $"{DateTime.Now:MM-dd H:mm:ss.ff}: {@class}.{methodName}():{lineNumber} {message}";
                Console.WriteLine(formattedMessage);
                Callback?.Invoke(traceLevel, formattedMessage);
            }
            // If verbosity is not desired and log level is CommandOutput, that means the command does not want anything written
            // to STDOUT except for its primary output.
            else if (traceLevel == SigningLogLevel.CommandOutput)
            {
                Console.Write(message);
                Callback?.Invoke(traceLevel, message);
            }
        }
    }
}