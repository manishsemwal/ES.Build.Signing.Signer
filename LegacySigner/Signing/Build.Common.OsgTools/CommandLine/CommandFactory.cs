// ----------------------------------------------------------------------------------------
// <copyright file="CommandFactory.cs" company="Microsoft">
//      Copyright (c) Microsoft. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Common.OsgTools
{
    using System;
    using System.Diagnostics;
    using System.Globalization;
    using System.Linq;
    using System.Reflection;

    /// <summary>
    ///    The CommandFactory is used to create Command objects.
    /// </summary>
    public class CommandFactory
    {
        #region Fields

        private readonly OptionParser argumentParser;

        private readonly bool debugCommandsEnabled;

        #endregion

        #region Constructors

        /// <summary>
        /// Creates a command factory to create commands contained in the
        /// specified assembly.
        /// </summary>
        /// <param name="commandAssembly">Assembly containing commands.</param>
        /// <param name="parser">The command line options parser.</param>
        public CommandFactory(Assembly commandAssembly, OptionParser parser)
            : this(new Assembly[] { commandAssembly }, parser, false)
        {
        }

        /// <summary>
        /// Creates a command factory that creates commands contained in the
        /// specified assemblies.
        /// </summary>
        /// <param name="commandAssemblies">Assemblies containing commands.</param>
        /// <param name="parser">The command line options parser.</param>
        public CommandFactory(Assembly[] commandAssemblies, OptionParser parser)
            : this(commandAssemblies, parser, false)
        {
        }

        /// <summary>
        /// Creates a command factory that creates commands contained in the
        /// specified assembly.
        /// </summary>
        /// <param name="commandAssembly">Assembly containing commands.</param>
        /// <param name="parser">The command line options parser.</param>
        /// <param name="debugCommandsEnabled">Whether to enable debug-only commands.</param>
        public CommandFactory(Assembly commandAssembly, OptionParser parser, bool debugCommandsEnabled)
            : this(new Assembly[] { commandAssembly }, parser, debugCommandsEnabled)
        {
        }

        /// <summary>
        /// Creates a command factory that creates commands contained in the
        /// specified assemblies.
        /// </summary>
        /// <param name="commandAssemblies">Assemblies containing commands.</param>
        /// <param name="parser">The command line options parser.</param>
        /// <param name="debugCommandsEnabled">Whether to enable debug-only commands.</param>
        public CommandFactory(Assembly[] commandAssemblies, OptionParser parser, bool debugCommandsEnabled)
        {
            this.debugCommandsEnabled = debugCommandsEnabled;
            this.argumentParser = parser;
            this.LoadCommandSpecification(commandAssemblies);
        }

        #endregion

        #region Properties

        /// <summary>
        ///    Gets the commands available in the factory.
        /// </summary>
        public CommandSpecificationCollection Commands
        {
            get;
            private set;
        }

        #endregion

        #region Methods

        /// <summary>
        ///    Creates a command given the command line arguments.
        /// </summary>
        /// <param name="arguments">
        ///    Command line arguments to the command.
        /// </param>
        /// <returns>
        ///    The newly created command.
        /// </returns>
        public Command Create(string[] arguments)
        {
            Command command = null;

            // The first argument is the command name.
            string commandName = this.argumentParser.ParseCommandName(arguments);
            CommandSpecification specification = this.Commands[commandName];
            if (specification == null)
            {
                throw new UsageException(string.Format(CultureInfo.CurrentCulture, "Unknown command '{0}'", commandName));
            }

            try
            {
                // Create the command
                Debug.Assert(typeof(Command).IsAssignableFrom(specification.CommandType), "typeof(Command).IsAssignableFrom(specification.CommandType)");
                command = Activator.CreateInstance(specification.CommandType) as Command;
                command.Specification = specification;

                // Parse the command line options

                CommandOptionCollection options = this.argumentParser.Parse(arguments, specification.OptionSpecifications);

                // Instantiate defaults if the options were not specified in the command line.

                foreach (OptionSpecification spec in specification.OptionSpecifications)
                {
                    if (spec.DefaultValue != null && !options.Contains(spec.OptionName))
                    {
                        CommandOption defaultOption = new CommandOption(spec.OptionName);
                        defaultOption.Add(spec.DefaultValue);
                        options.Add(defaultOption);
                    }
                    else if (spec.DefaultValue == null && !options.Contains(spec.OptionName) && spec.ValueType == OptionValueType.ValueRequired)
                    {
                        // no default provided, no value provided via command line, and value is required; throw
                        throw new UsageException(string.Format(CultureInfo.CurrentCulture, "Required option '{0}' is not specified.", spec.OptionName));
                    }
                }

                // Enforce whether the command allows noname arguments.

                if (!command.Specification.AllowNoNameOptions && options[CommandOption.NoName] != null)
                {
                    throw new UsageException(string.Format(CultureInfo.CurrentCulture, "Invalid option '{0}'", options[CommandOption.NoName].Value));
                }

                // Set property options automatically and remove them from the option collection.

                foreach (OptionSpecification spec in specification.OptionSpecifications)
                {
                    if (spec.RelatedProperty != null && options.Contains(spec.OptionName))
                    {
                        this.argumentParser.SetOptionProperty(command, spec, options[spec.OptionName]);
                        options.Remove(spec.OptionName);
                    }
                }

                // Let the command interpret the remaining options.

                command.Initialize(options);

                // If command streams were not set by the load method use the stdout and stderr.

                if (command.Output == null)
                {
                    command.Output = Console.Out;
                }

                if (command.Error == null)
                {
                    command.Error = Console.Error;
                }
            }
            catch (CommandException commandException)
            {
                if (commandException.Command == null)
                {
                    // make sure the command property of exception is set.
                    commandException.Command = command;
                }

                throw;
            }

            Debug.Assert(command != null, "command != null");
            return command;
        }

        /// <summary>
        ///    Loads all classes that have been marked as commands.
        /// </summary>
        /// <param name="commandAssemblies">
        ///    Array of assemblies to search.
        /// </param>
        private void LoadCommandSpecification(Assembly[] commandAssemblies)
        {
            this.Commands = new CommandSpecificationCollection();

            foreach (Assembly assembly in commandAssemblies)
            {
                foreach (Type t in assembly.GetTypes())
                {
                    object[] attributes = t.GetCustomAttributes(typeof(CommandAttribute), false);
                    if (attributes.Length > 0)
                    {
                        if (this.IsCommandEnabled(attributes[0] as CommandAttribute))
                        {
                            CommandSpecification specification = new CommandSpecification(t);
                            this.Commands.Add(specification);
                        }
                    }
                }
            }

            // add default help command if none exists
            if (!this.Commands.Any(spec => spec.Name.Equals("help", StringComparison.OrdinalIgnoreCase)))
            {
                CommandSpecification specification = new CommandSpecification(typeof(DefaultHelpCommand));
                this.Commands.Add(specification);

                if (DefaultHelpCommand.CommandFactorySingleton == null)
                {
                    DefaultHelpCommand.CommandFactorySingleton = this;
                }
            }
        }

        /// <summary>
        /// Checks whether the given command can be executed.
        /// </summary>
        /// <param name="commandAttribute">The command to check. This can be null.</param>
        /// <returns>True to enable the command, false otherwise.</returns>
        private bool IsCommandEnabled(CommandAttribute commandAttribute)
        {
            if (commandAttribute == null)
            {
                return true;
            }

            if (!commandAttribute.DebugCommand)
            {
                return true;
            }

            return this.debugCommandsEnabled;
        }

        #endregion
    }
}
