// <copyright file="ISCILogger.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.SignCertInstaller.Interfaces;

using Microsoft.Extensions.Logging;
using Microsoft.Internal.Windows.Tools.Build.Utilities;

public interface ISCILogger : ILogger
{
    /// <summary>
    /// A log file to write console output to
    /// </summary>
    LongFileInfo? LogFile { get; set; }

    /// <summary>
    /// Sets whether the application is in verbose mode or not. If true, verbose messages will be sent. Otherwise they will be ignored.
    /// </summary>
    bool VerboseMode { get; set; }

    /// <summary>
    /// If VerboseMode is set to "true", writes an informational message to standard error and log file if defined. Does nothing otherwise.
    /// </summary>
    /// <param name="message">The text to write.</param>
    public void Verbose(string message);

    /// <summary>
    /// Writes an informational message to standard error and log file if defined.
    /// </summary>
    /// <param name="message">The text to write.</param>
    public void Write(string message);

    /// <summary>
    /// Writes an error message to the standard error and log file if defined.
    /// </summary>
    /// <param name="message">The text to write.</param>
#pragma warning disable CA1716 // Identifiers should not match keywords
    public void Error(string message);
#pragma warning restore CA1716 // Identifiers should not match keywords
}
