// <copyright file="ProcessWrapper.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.SignToolInterceptor;

using System;
using System.Diagnostics;
using Microsoft.Internal.Windows.Tools;

internal static class ProcessWrapper
{
    /// <summary>
    /// Call a process with the given tool location transformer tool name and arguments.
    /// It will be a full wrapper, that will handle the process and its outputs.
    /// It will also handle the cancellation signal and pass it to the child process.
    /// </summary>
    /// <param name="TLTToolName">The ToolLocationTransformer tool name</param>
    /// <param name="args">The args</param>
    /// <param name="telemetry">The telemetry context</param>
    /// <returns>Returns the process exit or exception HResult</returns>
    public static int CallTLTProcess(string TLTToolName, string[] args, ITelemetryContext telemetry)
    {
        // check preconditions
        ArgumentException.ThrowIfNullOrWhiteSpace(TLTToolName);
        ArgumentNullException.ThrowIfNull(args);
        ArgumentOutOfRangeException.ThrowIfZero(args.Length, nameof(args));
        ArgumentNullException.ThrowIfNull(telemetry);

        using ITelemetryWatcher w = telemetry.WatchMethod([
            new KVP("ToolName", TLTToolName),
            new KVP("args", string.Join(" ", args))
        ]);

        Process? toolProcess = null;

        // A ctrl+c handler
        void CancelHandler(object? sender, ConsoleCancelEventArgs e)
        {
            if (toolProcess != null && !toolProcess.HasExited)
            {
                // Pass the interrupt signal to the child process.
                toolProcess.Kill();
            }

            // Avoid terminating the current process immediately
            e.Cancel = true;
        }

        try
        {
            // Get the full tool path
            string toolPath = ToolLocator.GetCommandForSymbol(TLTToolName);
            if (toolPath is null)
            {
                throw new FileNotFoundException($"Tool not found", @"{TLTToolName}.txt");
            }

            telemetry.Info("Found Tool Path", [new KVP("ToolPath", toolPath), new KVP("ToolName", TLTToolName)]);

            // merge and quote args that have spaces
            // @TODO add benchmark for comparison of a.Select() vs Array.ConvertAll?
            string arguments = string.Join(" ", Array.ConvertAll(args, (a) => a.Contains(" ") ? $"\"{a}\"" : a));

            Console.CancelKeyPress += CancelHandler;

            toolProcess = new Process();
            toolProcess.StartInfo.FileName = toolPath;
            toolProcess.StartInfo.Arguments = arguments;
            toolProcess.StartInfo.RedirectStandardOutput = true;
            toolProcess.StartInfo.RedirectStandardError = true;
            toolProcess.StartInfo.UseShellExecute = false;
            toolProcess.StartInfo.CreateNoWindow = true;

            // Asynchronously read stdout and stderr
            toolProcess.OutputDataReceived += (sender, e) => { if (e.Data != null) { Console.Out.WriteLine(e.Data); } };
            toolProcess.ErrorDataReceived += (sender, e) => { if (e.Data != null) { Console.Error.WriteLine(e.Data); } };

            toolProcess.Start();

            // Start reading outputs
            toolProcess.BeginOutputReadLine();
            toolProcess.BeginErrorReadLine();

            // Wait for the process to exit
            toolProcess.WaitForExit();

            return toolProcess.ExitCode;
        }
        catch (Exception e)
        {
            telemetry.Failed(e);
            return e.HResult;
        }
        finally
        {
            // don't forget to remove the interceptor
            Console.CancelKeyPress -= CancelHandler;
        }
    }
}
