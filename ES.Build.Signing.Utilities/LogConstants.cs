// <copyright file="LogConstants.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Utilities;

/// <summary>
/// Constants for messages.
/// </summary>
public static class LogConstants
{
    /// <summary>
    /// The max telemetry message length we should use so we do not get data loss when logging to telemetry
    /// </summary>
    public const int MaxTelemetryMessageLength = 4096;

    /// <summary>
    /// Troubleshooting guide wiki link.
    /// </summary>
    public const string SigningSelfhelpWiki = "https://osgwiki.com/wiki/Signing_Error_Troubleshooting";

    /// <summary>
    /// Windows code signing wiki link.
    /// </summary>
    public const string SigningWiki = "https://www.osgwiki.com/wiki/Windows_Code_Signing";

    /// <summary>
    /// Unknown value
    /// </summary>
    public const string Unknown = "Unknown";

    /// <summary>
    /// Constant for telemetry key for reporting unknown options to a command.
    /// </summary>
    public const string UnknownOptionsTelemetryKey = Unknown + "Options";
}