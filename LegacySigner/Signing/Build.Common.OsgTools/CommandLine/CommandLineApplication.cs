// ----------------------------------------------------------------------------------------
// <copyright file="CommandLineApplication.cs" company="Microsoft">
//      Copyright (c) Microsoft. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Common.OsgTools
{
    using System;

    /// <summary>
    /// Function to output an error message
    /// </summary>
    /// <param name="format">The format.</param>
    /// <param name="args">The arguments.</param>
    public delegate void WriteErrorDelegate(string format, params object[] args);

    /// <summary>
    /// Starts a command line application.
    /// </summary>
    public static class CommandLineApplication
    {
        /// <summary>
        /// Starts the application with the specified arguments. This method assumes commands are found in the
        /// entry assembly.
        /// </summary>
        /// <param name="args">The args to start the application with.</param>
        /// <returns>The exit code of the application.</returns>
        public static int StartApplication(string[] args)
        {
            return StartApplication(args, System.Reflection.Assembly.GetEntryAssembly());
        }

        /// <summary>
        /// Starts the application with the specified arguments.
        /// </summary>
        /// <param name="args">The args to start the application with.</param>
        /// <param name="writeErrorDelegate">The write error delegate.</param>
        /// <returns>The exit code of the application.</returns>
        public static int StartApplication(string[] args, WriteErrorDelegate writeErrorDelegate)
        {
            return StartApplication(args, writeErrorDelegate, System.Reflection.Assembly.GetEntryAssembly());
        }

        /// <summary>
        /// Starts the application with the specified arguments.
        /// </summary>
        /// <param name="args">The args to start the application with.</param>
        /// <param name="commandAssemblies">The assemblies command implementations are located in.</param>
        /// <returns>The exit code of the application.</returns>
        public static int StartApplication(string[] args, params System.Reflection.Assembly[] commandAssemblies)
        {
            return StartApplication(args, WriteErrorToConsole, commandAssemblies);
        }

        /// <summary>
        /// Starts the application with the specified arguments.
        /// </summary>
        /// <param name="args">The args to start the application with.</param>
        /// <param name="writeErrorDelegate">The write error delegate.</param>
        /// <param name="commandAssemblies">The assemblies command implementations are located in.</param>
        /// <returns>The exit code of the application.</returns>
        /// <exception cref="System.ArgumentNullException">args, commandAssemblies, writeErrorDelegate</exception>
        public static int StartApplication(string[] args, WriteErrorDelegate writeErrorDelegate, params System.Reflection.Assembly[] commandAssemblies)
        {
            if (args == null)
            {
                throw new ArgumentNullException("args");
            }

            if (commandAssemblies == null)
            {
                throw new ArgumentNullException("commandAssemblies");
            }

            if (writeErrorDelegate == null)
            {
                throw new ArgumentNullException("writeErrorDelegate");
            }

            CommandFactory factory = null;

            try
            {
                factory = new CommandFactory(commandAssemblies, new StandardOptionParser());

                using (Command command = factory.Create(args))
                {
                    command.Run();

                    return command.ReturnCode;
                }
            }
            catch (UsageException e)
            {
                WriteErrorToConsole("Usage Error: {0}{1}", Environment.NewLine, e.Message);

                if (e.Command != null)
                {
                    e.Command.Specification.PrintBriefUsage(Console.Out);
                }
                else
                {
                    using (Command help = factory.Create(new string[] { "help" }))
                    {
                        help.Run();
                    }
                }
            }
            catch (Exception e)
            {
                writeErrorDelegate("Error: {0}", e.ToString());
            }

            return -1; // failed
        }

        /// <summary>
        /// Writes the error to console.
        /// </summary>
        /// <param name="format">The format.</param>
        /// <param name="args">The arguments.</param>
        private static void WriteErrorToConsole(string format, params object[] args)
        {
            ConsoleColor orig = Console.ForegroundColor;

            Console.ForegroundColor = ConsoleColor.Red;
            Console.Error.WriteLine(format, args);
            Console.ForegroundColor = orig;
        }
    }
}
