// <copyright file="IProcessHelper.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Utilities;

public interface IProcessHelper
{
    /// <summary>
    /// Start a process
    /// </summary>
    /// <param name="executablePath">The executable path</param>
    /// <param name="arguments">The arguments</param>
    /// <returns>The [ProcessHelperResult] which contains information about how the process was run and the results</returns>
    ProcessHelperResult Execute(
        string executablePath,
        string? arguments);

    /// <summary>
    /// Start process as an admin.
    /// Requires user to address the elevation prompt.
    /// </summary>
    /// <param name="timeout">Process timeout</param>
    /// <param name="executablePath">The executable path</param>
    /// <param name="arguments">The arguments</param>
    /// <returns>The [ProcessHelperResult] which contains information about how the process was run and the results</returns>
    ProcessHelperResult ExecuteAsAdmin(
        TimeSpan timeout,
        string executablePath,
        string arguments);

    /// <summary>
    /// Start a process
    /// </summary>
    /// <param name="timeout">The timeout</param>
    /// <param name="executablePath">The executable path</param>
    /// <param name="arguments">The arguments</param>
    /// <returns>The [ProcessHelperResult] which contains information about how the process was run and the results</returns>
    public ProcessHelperResult Execute(
        TimeSpan timeout,
        string executablePath,
        string? arguments = null
    );

    /// <summary>
    /// Start a process
    /// </summary>
    /// <param name="timeout">The timeout</param>
    /// <param name="logCallback">Logger callback for both standardError and standardOutput log output</param>
    /// <param name="executablePath">The executable path</param>
    /// <param name="arguments">The arguments</param>
    /// <returns>The [ProcessHelperResult] which contains information about how the process was run and the results</returns>
    ProcessHelperResult Execute(
        TimeSpan timeout,
        string executablePath,
        string? arguments,
        Action<string> logCallback);

    /// <summary>
    /// Start a process
    /// </summary>
    /// <param name="timeout">The timeout</param>
    /// <param name="executablePath">The executable path</param>
    /// <param name="arguments">The arguments</param>
    /// <param name="traceMethod">The trace method callback</param>
    /// <param name="saveStandardOutput">set to true to save output to [outputStdOutLines] and [outputStdErrLines]</param>
    /// <param name="logTimeoutAsError">set to false to not log errors on process timeout</param>
    /// <param name="runAsAdmin">If true, shows an elevation prompt and enables use to run the process as an admin.</param>
    /// <returns>The [ProcessHelperResult] which contains information about how the process was run and the results</returns>
    public ProcessHelperResult Execute(
        TimeSpan timeout,
        string executablePath,
        string? arguments = null,
        Action<string>? traceMethod = null,
        bool saveStandardOutput = false,
        bool logTimeoutAsError = true,
        bool runAsAdmin = false);
}