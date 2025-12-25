// <copyright file="CommandTraceListener.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.SignCertInstaller;

using System.Diagnostics;
using System.Globalization;
using System.IO;

/// <summary>
/// A trace listener for the .NET command line parser class.
/// </summary>
public sealed class CommandTraceListener : TraceListener
{
    /// <summary>
    /// Holds the name of the tool to prefix onto output in TraceEvent
    /// </summary>
    private string ToolName { get; set; }

    /// <summary>
    /// Initializes a new instance of the <see cref="CommandTraceListener"/> class.
    /// </summary>
    public CommandTraceListener(TextWriter output, TextWriter error)
    {
        Output = output;
        Error = error;
        ToolName = Process.GetCurrentProcess().ProcessName;
    }

    /// <summary>
    /// Gets the command output stream.
    /// </summary>
    public TextWriter Output { get; private set; }

    /// <summary>
    /// Gets the command error stream.
    /// </summary>
    public TextWriter Error { get; private set; }

    /// <summary>
    /// Writes the specified message to the listener.
    /// </summary>
    public override void Write(string? message)
    {
        Output.Write(message);
    }

    /// <summary>
    /// Writes a message followed by a line terminator.
    /// </summary>
    public override void WriteLine(string? message)
    {
        Output.WriteLine(message);
    }

    /// <summary>
    /// Writes trace information, a message, and event information to the listener specific output.
    /// </summary>
    public override void TraceEvent(TraceEventCache? eventCache, string source, TraceEventType eventType, int id, string? message)
    {
        switch (eventType)
        {
            /* This would be useful if the tool was a top level build tool used by build.exe
             * but its not so we're disabling this code.
            case TraceEventType.Critical:
            case TraceEventType.Error:
                this.Error.WriteLine(this.ToolName + " : error: " + message);
                break;
            case TraceEventType.Warning:
                this.Error.WriteLine(this.ToolName + " : warning: " + message);
                break;
            */
            default:
                WriteLine(message);
                break;
        }
    }

    /// <summary>
    /// Writes trace information, a formatted array of objects and event information to the listener specific output.
    /// </summary>
    public override void TraceEvent(TraceEventCache? eventCache, string source, TraceEventType eventType, int id, string? format, params object?[]? args)
    {
        string message = string.Format(CultureInfo.InvariantCulture, format ?? string.Empty, args ?? []);
        TraceEvent(eventCache, source, eventType, id, message);
    }
}
