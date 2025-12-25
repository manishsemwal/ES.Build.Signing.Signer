// ---------------------------------------------------------------------------
// <copyright file="ProcessHelper.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ---------------------------------------------------------------------------

namespace Microsoft.Internal.Windows.Build.Signing.CertInstallation;

using System.ComponentModel;
using System.Diagnostics;
using ES.Build.Signing.Utilities;

/// <summary>
/// Helper class for process execution.
/// </summary>
internal class ProcessHelper : IProcessHelper
{
    /// <summary>
    /// The standard error lock used to protect the output collections
    /// </summary>
    private static readonly object StandardErrorLock = new();

    /// <summary>
    /// The standard output lock used to protect the output collections
    /// </summary>
    private static readonly object StandardOutputLock = new();

    /// <summary>
    /// Telemetry context for the app.
    /// </summary>
    private readonly ITelemetryContext? Telemetry;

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
        return Execute(TimeSpan.MaxValue, command, arguments);
    }

    /// <summary>
    /// Start process as an admin.
    /// Requires user to address the elevation prompt.
    /// </summary>
    /// <param name="timeout">Process timeout</param>
    /// <param name="command">The command to execute.</param>
    /// <param name="arguments">The arguments</param>
    /// <returns>The [ProcessHelperResult] which contains information about how the process was run and the results</returns>
    public ProcessHelperResult ExecuteAsAdmin(TimeSpan timeout,string command, string arguments)
    {
        return Execute(timeout, command, arguments, runAsAdmin: true);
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
        return Execute(timeout, command, arguments, null);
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
        return Execute(timeout, command, arguments, traceMethod, true, true);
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
        ArgumentNullException.ThrowIfNull(executablePath);

        // We don't support a timeout of TimeSpan.Zero. It basically means to run the process asynchronously - aka, no waiting for the process to exit Asynchronous process calls are "fire and
        // forget" and should never be used as we can't guarantee they will exit before we do, which is a race condition when used in a build process.
        if (timeout == TimeSpan.Zero)
        {
            throw new ArgumentException("timeout cannot be zero", nameof(timeout));
        }

        ProcessHelperResult processHelperResult = new()
        {
            Arguments = arguments,
            ExecutablePath = executablePath,
            TimeOut = timeout,
        };

        string command = $"{executablePath} {arguments}".TrimEnd();
        if (traceMethod is not null)
        {
            traceMethod(command);
        }
        else
        {
            Telemetry?.Info($"Execute: {command}");
        }

        try
        {
            using Process process = new();

            if (!string.IsNullOrWhiteSpace(arguments))
            {
                process.StartInfo.Arguments = arguments;
            }

            // Do not create a separate console window.
            process.StartInfo.CreateNoWindow = true;
            process.StartInfo.FileName = executablePath;

            if (runAsAdmin)
            {
                process.StartInfo.Verb = "runas";
                process.StartInfo.UseShellExecute = true;
            }
            else
            {
                process.StartInfo.UseShellExecute = false;

                // Redirect stdout/stderr so we can capture and replay them and give them to the caller. Without this, the output of the called process silently disappears. The delegate functions
                // receive stdout and stderr output from the process per-line.
                process.StartInfo.RedirectStandardError = true;
                process.StartInfo.RedirectStandardOutput = true;
                process.OutputDataReceived += new DataReceivedEventHandler(delegate (object sender, DataReceivedEventArgs e)
                {
                    if (e is not null && !string.IsNullOrEmpty(e.Data))
                    {
                        if (saveStandardOutput)
                        {
                            lock (StandardOutputLock)
                            {
                                processHelperResult.OutputStandardLines.Add(e.Data);
                                processHelperResult.AllStandardOutputLines.Add(e.Data);
                            }
                        }
                    }
                });

                process.ErrorDataReceived += new DataReceivedEventHandler(delegate (object sender, DataReceivedEventArgs e)
                {
                    if (e is not null && !string.IsNullOrEmpty(e.Data))
                    {
                        if (saveStandardOutput)
                        {
                            lock (StandardErrorLock)
                            {
                                processHelperResult.OutputErrorLines.Add(e.Data);
                                processHelperResult.AllStandardOutputLines.Add(e.Data);
                            }
                        }
                    }
                });
            }                

            // Start the process and capture the output.
            process.Start();

            if (runAsAdmin is false)
            {
                process.BeginOutputReadLine();
                process.BeginErrorReadLine();
            }

            // How long should we wait? TimeSpan.MaxValue is something like 10,675,199 days, or just over 29 YEARS. In build process time, 29 years is effectively "forever", so we use it to
            // have the semantic of "wait forever".
            if (timeout == TimeSpan.MaxValue)
            {
                process.WaitForExit();
            }
            else
            {
                int timeoutMilliSeconds = (int)timeout.TotalMilliseconds;
                if (!process.WaitForExit(timeoutMilliSeconds))
                {
                    try
                    {
                        process.Kill(true);

                        // Wait for the process to exit after process Kill.
                        process.WaitForExit((int)TimeSpan.FromMinutes(5).TotalMilliseconds);

                        string message = $"Process call timed out at {timeoutMilliSeconds}ms: {executablePath}";
                        if (logTimeoutAsError)
                        {
                            Console.Error.WriteLine(message);
                            Telemetry?.Failed(message);
                        }
                        else
                        {
                            Telemetry?.Warning(message);
                        }
                    }
                    catch (InvalidOperationException)
                    {
                        // This means the process has exited or the process object is invalid. Since we know the process object was valid earlier, we should be able get the exit code here and
                        // proceed without an error. Any remaining exceptions will be caught in the more general exception handler below.
                        processHelperResult.ReturnCode = process.ExitCode;
                        Telemetry?.Info($"Process completed execution at {timeoutMilliSeconds}ms with exit code {processHelperResult.ReturnCode}.");
                    }
                    catch (Win32Exception e)
                    {
                        string message = $"Could not terminate process {executablePath}";
                        if (logTimeoutAsError)
                        {
                            Console.Error.WriteLine(message);
                            Telemetry?.Failed(message, e);
                        }
                        else
                        {
                            Telemetry?.Warning($"{message}: {e}");
                        }
                    }
                    catch (AggregateException e)
                    {
                        string message = $"Not all processes in the {executablePath} process's descendant tree could be terminated.";
                        if (logTimeoutAsError)
                        {
                            Console.Error.WriteLine(message);
                            Telemetry?.Failed(message, e);
                        }
                        else
                        {
                            Telemetry?.Warning($"{message}: {e}");
                        }
                    }
                }
            }

            processHelperResult.ReturnCode = process.HasExited ? process.ExitCode : OptionsParser.ExitCode_UnknownFailure;

            Telemetry?.Info($"Process completed execution with exit code {processHelperResult.ReturnCode}.");
        }
        catch (Exception e)
        {
            string message = $"Error running {executablePath}";
            Console.Error.WriteLine(message);
            Telemetry?.Failed(message, e);
            throw;
        }

        if (processHelperResult.ReturnCode == 0)
        {
            processHelperResult.Succeeded = true;
        }

        return processHelperResult;
    }
}