// ----------------------------------------------------------------------------------------
// <copyright file="DotnetOptionParser.cs" company="Microsoft">
//      Copyright (c) Microsoft. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Common.OsgTools
{
    using System;

    /// <summary>
    ///    Parses a command line using dot-net style parameters.
    /// </summary>
    public class DotNetOptionParser : OptionParser
    {
        private readonly string commandName;

        /// <summary>
        /// Initializes a new instance of the <see cref="DotNetOptionParser"/> class.
        /// </summary>
        /// <param name="commandName">Name of the command.</param>
        public DotNetOptionParser(string commandName)
        {
            this.commandName = commandName;
        }

        /// <summary>
        /// Parses the command line based on the options specifications.
        /// </summary>
        /// <param name="arguments">Command line arguments.</param>
        /// <param name="optionSpecifications">Option specifications.</param>
        /// <returns>A CommandOptionCollection</returns>
        /// <exception cref="System.ArgumentNullException">arguments</exception>
        public override CommandOptionCollection Parse(string[] arguments, OptionSpecificationCollection optionSpecifications)
        {
            if (arguments == null)
            {
               throw new ArgumentNullException("arguments");
            }

            CommandOptionCollection result = new CommandOptionCollection();
            for (int i = 0; i < arguments.Length; i++)
            {
                if (arguments[i] != null)
                {
                    if (arguments[i][0] == '/' || arguments[i][0] == '-')
                    {
                        int colonIndex = arguments[i].IndexOf(':');
                        string optionName;
                        string optionValue;

                        if (colonIndex >= 0)
                        {
                            optionName = arguments[i].Substring(1, colonIndex - 1);
                            optionValue = arguments[i].Substring(colonIndex + 1);
                        }
                        else
                        {
                            optionName = arguments[i].Substring(1);
                            optionValue = String.Empty;
                        }

                        CommandOption opt;
                        opt = result[optionName];
                        if (opt == null)
                        {
                            opt = new CommandOption(optionName);
                            result.Add(opt);
                        }

                        opt.Add(optionValue);
                    }
                }
            }

            return result;
        }

        /// <summary>
        /// Gets the command name based on command line arguments.
        /// </summary>
        /// <param name="arguments">Command line arguments.</param>
        /// <returns>
        /// Command name.
        /// </returns>
        public override string ParseCommandName(string[] arguments)
        {
            return this.commandName;
        }

        /// <summary>
        /// Sets the option property.
        /// </summary>
        /// <param name="command">The command.</param>
        /// <param name="optionSpecification">The option specification.</param>
        /// <param name="option">The option.</param>
        public override void SetOptionProperty(object command, OptionSpecification optionSpecification, CommandOption option)
        {
        }
    }
}
