// <copyright file="SigningLogLevel.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Library;

/// <summary>
/// Log levels used in signer.
/// </summary>
public enum SigningLogLevel
{
    /// <summary>
    /// No tracing and debugging messages.
    /// </summary>
    Off = 0,

    /// <summary>
    /// Error-handling messages.
    /// </summary>
    Error = 1,

    /// <summary>
    /// Warnings and error-handling messages.
    /// </summary>
    Warning = 2,

    /// <summary>
    /// Informational messages, warnings, and error-handling messages.
    /// </summary>
    Info = 3,

    /// <summary>
    /// All debugging and tracing messages.
    /// </summary>
    Verbose = 4,

    /// <summary>
    /// Log primary output of the command.
    /// </summary>
    CommandOutput = 5
}