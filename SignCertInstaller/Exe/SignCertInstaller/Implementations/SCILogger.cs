// <copyright file="SCILogger.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.SignCertInstaller.Implementations;

using System;
using System.IO;
using System.Text;
using ES.Build.Signing.SignCertInstaller.Interfaces;
using ES.Build.Signing.SignCertInstaller.Types;
using ES.Build.Signing.Utilities;
using Microsoft.Extensions.Logging;
using Microsoft.Internal.Windows.Tools.Build.Utilities;

/// <summary>
/// A helper class to copy console output to a log file and enable verbose output options.
/// </summary>
internal sealed class SCILogger : ISCILogger
{
    internal sealed class EmptyScope : IDisposable
    {
        public void Dispose()
        {
            // do nothing
        }
    }

    /// <summary>
    /// Singleton self-building instance.
    /// </summary>
    public static SCILogger Instance = new();

    /// <summary>
    /// Lock to ensure single access to the file.
    /// </summary>
    private readonly object FileLock = new();

    /// <summary>
    /// Gets the telemetry context.
    /// </summary>
    private ITelemetryContext TelemetryContext { get; }

    /// <summary>
    /// Sets whether the application is in verbose mode or not. If true, verbose messages will be sent. Otherwise they will be ignored.
    /// </summary>
    public bool VerboseMode { get; set; }

    /// <summary>
    /// A log file to write console output to
    /// </summary>
    public LongFileInfo? LogFile { get; set; }

    /// <summary>
    /// Initializes a new instance of the <see cref="SCILogger"/> class.
    /// </summary>
    /// <param name="appSettings">The global app settings</param>
    /// <param name="telemetryContext">The telemetry context</param>
    public SCILogger(
        AppSettings? appSettings = null,
        ITelemetryContext? telemetryContext = null)
    {
        appSettings ??= AppSettings.Instance;
        TelemetryContext = telemetryContext ?? Telemetry.TelemetryContext.Instance;

        if (string.IsNullOrWhiteSpace(appSettings.LogPath) is false)
        {
            // Expand to full path
            string basePath = LongPath.GetFullPath(Environment.ExpandEnvironmentVariables(appSettings.LogPath));
            if (basePath is not null)
            {
                // Use basePath if it's a .txt or .log file, basePath\SignCertInstaller.log if it's a folder
                string logPath =
                    basePath.EndsWith(".txt", StringComparison.OrdinalIgnoreCase) || basePath.EndsWith(".log", StringComparison.OrdinalIgnoreCase) ? basePath :
                    LongPath.Combine(basePath, "SignCertInstaller.log");

                // Create the folder if it doesn't exist
                string parentPath = LongPath.GetDirectoryName(logPath);
                if (!RetryFileHelper.DirectoryExists(parentPath))
                {
                    RetryFileHelper.CreateDirectory(parentPath, TelemetryContext.Warning);
                }

                LogFile = new LongFileInfo(logPath);
                Write($"Log file created at {logPath}");
            }
        }

        VerboseMode = appSettings.Verbose;
    }

    /// <summary>
    /// If VerboseMode is set to "true", writes an informational message to standard error and log file if defined. Does nothing otherwise.
    /// </summary>
    /// <param name="message">The text to write.</param>
    public void Verbose(string message)
    {
        if (VerboseMode)
        {
            Write(message);
        }
    }

    /// <summary>
    /// Writes an informational message to standard error and log file if defined.
    /// </summary>
    /// <param name="message">The text to write.</param>
    public void Write(string message)
    {
        Console.Error.WriteLine(message);
        WriteToFileIfDefined(message);
    }

    /// <summary>
    /// Writes an error message to the standard error and log file if defined.
    /// </summary>
    /// <param name="message">The text to write.</param>
    public void Error(string message)
    {
        Console.Error.WriteLine(message);
        WriteToFileIfDefined(message);
    }

    private void WriteToFileIfDefined(string message)
    {
        if (LogFile != null)
        {
            lock (FileLock)
            {
                if (LogFile != null)
                {
                    try
                    {
                        using FileStream writer = RetryFileHelper.OpenAppend(LogFile.FullName, TelemetryContext.Warning);
                        byte[] buffer = Encoding.UTF8.GetBytes(message);
                        writer.Write(buffer, 0, buffer.Length);
                    }
#pragma warning disable CA1031 // Do not catch general exception types
                    catch (Exception)
                    {
                        Console.Error.WriteLine("⚠️ Failed to write last message to file.");
                    }
#pragma warning restore CA1031 // Do not catch general exception types
                }
            }
        }
    }

    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => new EmptyScope();

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(
        LogLevel logLevel,
        EventId eventId,
        TState state,
        Exception? exception,
        Func<TState, Exception?, string> formatter)
    {
        ArgumentNullException.ThrowIfNull(formatter, nameof(formatter));

        switch (logLevel)
        {
            case LogLevel.None:
                // don't log none messages
                break;

            case LogLevel.Critical:
            case LogLevel.Error:
                Error(formatter(state, exception));
                break;

            case LogLevel.Trace:
                // only write traces in verbose mode
                if(VerboseMode)
                {
                    Write(formatter(state, exception));
                }
                break;

            default:
                Write(formatter(state, exception));
                break;
        }
    }
}