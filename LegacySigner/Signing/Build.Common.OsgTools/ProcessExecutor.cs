// ----------------------------------------------------------------------------------------
// <copyright file="ProcessExecutor.cs" company="Microsoft">
//      Copyright (c) Microsoft. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Common.OsgTools
{
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.Globalization;
    using System.Text;

    /// <summary>
    /// Helper class for process execution.
    /// </summary>
    public class ProcessExecutor
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="ProcessExecutor"/> class.
        /// </summary>
        public ProcessExecutor()
        {
            TraceOutput = true;
            ProcessOutput = new List<string>();
            ProcessError = new List<string>();
        }

        /// <summary>
        /// Gets or sets a value indicating whether to write output/error to trace or not.
        /// </summary>
        /// <value>
        ///   <c>true</c> if writes process output/error to trace; otherwise, <c>false</c>.
        /// </value>
        public bool TraceOutput { get; set; }

        /// <summary>
        /// Gets or sets the process output messages.
        /// </summary>
        public IList<string> ProcessOutput { get; private set; }

        /// <summary>
        /// Gets or sets the process error messages.
        /// </summary>
        public IList<string> ProcessError { get; private set; }

        /// <summary>
        /// Gets a value indicating whether to suppress all logging.
        /// </summary>
        /// <remarks>Used by signer.exe verifycert where we want to suppress all unnecessary output during Razzle startup.</remarks>
        public bool NoLogging { get; set; }

        /// <summary>
        /// Executes the specified command.
        /// </summary>
        /// <param name="command">The command.</param>
        /// <param name="format">The format string for arguments.</param>
        /// <param name="args">The arguments to insert in the format string.</param>
        /// <returns>True if the command successfully executed, false otherwise.</returns>
        /// <remarks>This is left for backwards compatibility. This uses the standard/default settings for execution.</remarks>
        public static bool Execute(string command, string format, params object[] args)
        {
            return Execute(command, string.Format(CultureInfo.InvariantCulture, format, args));
        }

        /// <summary>
        /// Executes the specified command.
        /// </summary>
        /// <param name="command">The command to execute.</param>
        /// <param name="arguments">The command arguments.</param>
        /// <returns>True if the command successfully executed, false otherwise.</returns>
        /// <remarks>This is left for backwards compatibility. This uses the standard/default settings for execution.</remarks>
        public static bool Execute(string command, string arguments)
        {
            ProcessExecutor executor = new ProcessExecutor();
            return executor.ExecuteProcess(command, arguments);
        }

        /// <summary>
        /// Executes the specified command.
        /// </summary>
        /// <param name="command">The command.</param>
        /// <param name="format">The format string for arguments.</param>
        /// <param name="args">The arguments to insert in the format string.</param>
        /// <returns>True if the command successfully executed, false otherwise.</returns>
        public bool ExecuteProcess(string command, string format, params object[] args)
        {
            return ExecuteProcess(command, string.Format(CultureInfo.InvariantCulture, format, args));
        }

        /// <summary>
        /// Executes the specified command.
        /// </summary>
        /// <param name="command">The command to execute.</param>
        /// <param name="arguments">The command arguments.</param>
        /// <returns>True if the command successfully executed, false otherwise.</returns>
        public bool ExecuteProcess(string command, string arguments)
        {
            // Make sure old output/error is not preserved if re-using the same object.
            ProcessOutput.Clear();
            ProcessError.Clear();

            using (Process process = new Process())
            {
                bool executionSuccesful = false;

                ProcessStartInfo startInfo = new ProcessStartInfo
                {
                    FileName = command,
                    Arguments = arguments,
                    CreateNoWindow = true,
                    UseShellExecute = false,
                    RedirectStandardError = true,
                    RedirectStandardOutput = true
                };

                process.StartInfo = startInfo;

                // Need to null/whitespace check data before writing, as build.exe will throw an error if we log empty.
                process.OutputDataReceived += (sender, args) =>
                {
                    if (!string.IsNullOrWhiteSpace(args.Data))
                    {
                        ProcessOutput.Add(args.Data);

                        if (TraceOutput && !NoLogging)
                        {
                            Trace.TraceInformation(args.Data);
                        }
                    }
                };

                // Need to null/whitespace check data before writing, as build.exe will throw an error if we log empty.
                process.ErrorDataReceived += (sender, args) =>
                {
                    if (!string.IsNullOrWhiteSpace(args.Data))
                    {
                        ProcessError.Add(args.Data);

                        if (TraceOutput && !NoLogging)
                        {
                            Trace.TraceError(args.Data);
                        }
                    }
                };

                if (!NoLogging)
                {
                    Trace.TraceInformation("Starting execution with the following command: '{0} {1}'", startInfo.FileName, startInfo.Arguments);
                }

                if (process.Start())
                {
                    // Start asynchronous reading of output, as opposed to waiting til process closes.
                    process.BeginOutputReadLine();
                    process.BeginErrorReadLine();

                    process.WaitForExit();
                    executionSuccesful = process.ExitCode == 0;
                }

                return executionSuccesful;
            }
        }

        /// <summary>
        /// Returns a <see cref="System.String" /> that represents this instance.
        /// </summary>
        /// <returns>
        /// A <see cref="System.String" /> that represents this instance.
        /// </returns>
        public override string ToString()
        {
            StringBuilder sb = new StringBuilder();
            if (ProcessError.Count > 0)
            {
                sb.AppendLine("Process Error:");
                sb.AppendLine(string.Join("\n", ProcessError));
            }

            if (ProcessOutput.Count > 0)
            {
                sb.AppendLine("Process Output:");
                sb.AppendLine(string.Join("\n", ProcessOutput));
            }
            return sb.ToString();
        }
        /// <summary>
        /// Writes the process output/error ignoring TraceOutput
        /// </summary>
        /// <param name="outputToError">Write the output to the error stream rather than Information stream</param>
        public void WriteProcessOutput(bool outputToError)
        {
            foreach (string output in ProcessOutput)
            {
                // When the tooling fails we'll want to pipe both the standard out and standard error to the error
                // trace as many tools simply use standard output
                if (outputToError)
                {
                    Trace.TraceError(output);
                }
                else
                {
                    Trace.TraceInformation(output);
                }
            }

            foreach (string error in ProcessError)
            {
                Trace.TraceError(error);
            }
        }
    }
}
