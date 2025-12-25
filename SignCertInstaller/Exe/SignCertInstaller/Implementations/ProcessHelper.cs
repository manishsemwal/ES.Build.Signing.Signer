// <copyright file="ProcessHelper.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.SignCertInstaller.Implementations;

using System;
using ES.Build.Signing.Utilities;
using LibraryProcessHelper = ES.Build.Signing.Library.ProcessHelper;

/// <summary>
/// Helper class for process execution.
/// </summary>
internal class ProcessHelper : IProcessHelper
{
    /// <summary>
    /// Telemetry context for the app.
    /// </summary>
    private readonly ITelemetryContext? Telemetry;

    /// <summary>
    /// Shared implementation to avoid duplication across projects.
    /// </summary>
    private readonly LibraryProcessHelper Inner = new();

    /// <summary>
    /// Constructor
    /// </summary>
    /// <param name="telemetry">Telemetry context.</param>
    public ProcessHelper(ITelemetryContext? telemetry)
    {
        Telemetry = telemetry;
    }

    /// <summary>
    /// Start a process
    /// </summary>
    /// <param name="command">The command</param>
    /// <param name="arguments">The args</param>
    /// <returns>The [ProcessHelperResult] which contains information about how the process was run and the results</returns>
    public ProcessHelperResult Execute(string command, string? arguments)
    {
        Telemetry?.Info($"Execute: {command} {arguments}".Trim());
        return Inner.Execute(command, arguments);
    }

    /// <summary>
    /// Start process as an admin.
    /// Requires user to address the elevation prompt.
    /// </summary>
    /// <param name="timeout">Process timeout</param>
    /// <param name="command">The command to execute.</param>
    /// <param name="arguments">The arguments</param>
    /// <returns>The [ProcessHelperResult] which contains information about how the process was run and the results</returns>
    public ProcessHelperResult ExecuteAsAdmin(TimeSpan timeout, string command, string arguments)
    {
        Telemetry?.Info($"Execute (admin): {command} {arguments}".Trim());
        return Inner.Execute(timeout, command, arguments, runAsAdmin: true);
    }

    /// <summary>
    /// Start a process
    /// </summary>
    /// <param name="timeout">The timeout</param>
    /// <param name="command">The command</param>
    /// <param name="arguments">The args</param>
    /// <returns>The [ProcessHelperResult] which contains information about how the process was run and the results</returns>
    public ProcessHelperResult Execute(TimeSpan timeout, string command, string? arguments)
    {
        Telemetry?.Info($"Execute: {command} {arguments}".Trim());
        return Inner.Execute(timeout, command, arguments);
    }

    /// <summary>
    /// Start a process
    /// </summary>
    /// <param name="timeout">The timeout</param>
    /// <param name="command">The command</param>
    /// <param name="arguments">The args</param>
    /// <param name="traceMethod">The trace method</param>
    /// <returns>The [ProcessHelperResult] which contains information about how the process was run and the results</returns>
    public ProcessHelperResult Execute(TimeSpan timeout, string command, string? arguments, Action<string> traceMethod)
    {
        return Inner.Execute(timeout, command, arguments, traceMethod);
    }

    /// <summary>
    /// Start a process
    /// </summary>
    /// <param name="timeout">The timeout</param>
    /// <param name="executablePath">The executable path</param>
    /// <param name="arguments">The arguments</param>
    /// <param name="traceMethod">The trace method callback</param>
    /// <param name="saveStandardOutput">Set to false to not save output to [ProcessHelperResult], this will save time and memory</param>
    /// <param name="logTimeoutAsError">set to false to not log errors on process timeout</param>
    /// <param name="runAsAdmin">If true, shows an elevation prompt and enables use to run the process as an admin.</param>
    /// <returns>The [ProcessHelperResult] which contains information about how the process was run and the results</returns>
    public ProcessHelperResult Execute(
        TimeSpan timeout,
        string executablePath,
        string? arguments = null,
        Action<string>? traceMethod = null,
        bool saveStandardOutput = true,
        bool logTimeoutAsError = true,
        bool runAsAdmin = false)
    {
        Telemetry?.Info($"Execute: {executablePath} {arguments}".Trim());
        return Inner.Execute(timeout, executablePath, arguments, traceMethod, saveStandardOutput, logTimeoutAsError, runAsAdmin);
    }
}
