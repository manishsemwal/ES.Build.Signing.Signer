// <copyright file="TelemetryLogger.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

// Ignore Spelling: kvp

namespace ES.Build.Signing.Library.Telmetry;

/// <summary>
/// Class used to log to telemetry
/// </summary>
internal static class TelemetryLogger
{
    /// <summary>
    /// Log the info message
    /// </summary>
    /// <param name="message">The log message</param>
    /// <param name="kvp">Optional: The telemetry KVP variables to be logged that show up as customDimensions in telemetry</param>
    /// <param name="mvp">Optional: The telemetry metrics value pair which is the performance metrics in telemetry</param>
    public static void Info(string message, IEnumerable<KVP>? kvp = null, IEnumerable<MVP>? mvp = null)
    {
        if (!string.IsNullOrWhiteSpace(message))
        {
            TelemetryContext.Telemetry.Info(message, context: kvp, metrics: mvp);
        }
    }

    /// <summary>
    /// Log the warning message
    /// </summary>
    /// <param name="message">The log message</param>
    /// <param name="kvp">Optional: The telemetry KVP variables to be logged that show up as customDimensions in telemetry</param>
    /// <param name="mvp">Optional: The telemetry metrics value pair which is the performance metrics in telemetry</param>
    public static void Warning(string message, IEnumerable<KVP>? kvp = null, IEnumerable<MVP>? mvp = null)
    {
        if (!string.IsNullOrWhiteSpace(message))
        {
            TelemetryContext.Telemetry.Warning(message, context: kvp, metrics: mvp);
        }
    }

    /// <summary>
    /// Log the error message
    /// </summary>
    /// <param name="message">The error message</param>
    /// <param name="kvp">Optional: The telemetry KVP variables to be logged that show up as customDimensions in telemetry</param>
    /// <param name="mvp">Optional: The telemetry metrics value pair which is the performance metrics in telemetry</param>
    public static void Error(string message, IEnumerable<KVP>? kvp = null, IEnumerable<MVP>? mvp = null)
    {
        if (!string.IsNullOrWhiteSpace(message))
        {
            TelemetryContext.Telemetry.Failed(message, context: kvp, metrics: mvp);
        }
    }

    /// <summary>
    /// Log the exception message
    /// </summary>
    /// <param name="exception">The exception</param>
    /// <param name="kvp">Optional: The telemetry KVP variables to be logged that show up as customDimensions in telemetry</param>
    /// <param name="mvp">Optional: The telemetry metrics value pair which is the performance metrics in telemetry</param>
    public static void Exception(Exception exception, IEnumerable<KVP>? kvp = null, IEnumerable<MVP>? mvp = null)
    {
        if (exception is not null)
        {
            TelemetryContext.Telemetry.Failed(exception, context: kvp, metrics: mvp);
        }
    }

    /// <summary>
    /// Log the exception message
    /// </summary>
    /// <param name="message">The log message</param>
    /// <param name="exception">The exception</param>
    /// <param name="kvp">Optional: The telemetry KVP variables to be logged that show up as customDimensions in telemetry</param>
    /// <param name="mvp">Optional: The telemetry metrics value pair which is the performance metrics in telemetry</param>
    public static void Exception(string message, Exception exception, IEnumerable<KVP>? kvp = null, IEnumerable<MVP>? mvp = null)
    {
        if (exception is not null || !string.IsNullOrWhiteSpace(message))
        {
            TelemetryContext.Telemetry.Failed(message, exception, context: kvp, metrics: mvp);
        }
    }
}