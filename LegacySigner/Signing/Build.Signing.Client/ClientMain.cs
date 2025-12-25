// ----------------------------------------------------------------------------------------
// <copyright file="ClientMain.cs" company="Microsoft">
//      Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Signing.Client
{
    using System;
    using System.Diagnostics;
    using System.Linq;
    using System.Reflection;
    using Microsoft.Build.Common.OsgTools;

    /// <summary>
    /// Main class for Authenticode Signing client.
    /// </summary>
    public static class ClientMain
    {
        /// <summary>
        /// Defines the entry point of the application.
        /// </summary>
        /// <param name="args">The arguments.</param>
        /// <returns>An exit code.</returns>
        public static int Main(string[] args)
        {
            const int maxCommandLineLength = 512;

            // This gets the raw command line from the environment
            string commandLine = Environment.CommandLine;
            if (commandLine.Length > maxCommandLineLength)
            {
                commandLine = commandLine.Substring(0, maxCommandLineLength) + "...";
            }

            Assembly assembly = Assembly.GetAssembly(typeof(ClientMain));
            var returnValue = CommandLineApplication.StartApplication(args, assembly);

            if (Debugger.IsAttached && (!Console.IsInputRedirected))
            {
                var keysToIgnore = new[] { ConsoleKey.LeftWindows, ConsoleKey.RightWindows };

                Console.Error.WriteLine("Press any key to exit with result {0} and stop debugging...", returnValue);
                while (keysToIgnore.Contains(Console.ReadKey(intercept: true).Key))
                {
                    // nothing... just keep reading keys
                }
            }

            return returnValue;
        }
    }
}
