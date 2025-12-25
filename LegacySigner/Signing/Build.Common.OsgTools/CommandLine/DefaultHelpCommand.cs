// ----------------------------------------------------------------------------------------
// <copyright file="DefaultHelpCommand.cs" company="Microsoft">
//      Copyright (c) Microsoft. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Common.OsgTools
{
    using System;
    using System.Reflection;

    /// <summary>
   /// Default Help Command
   /// </summary>
    [Command(
        "help",
        BriefUsage = @"help <command>",
        BriefDescription = "Shows help for commands.",
        GeneralInformation = "Shows detailed help for a command.",
        AllowNoNameOptions = true)]
    [CommandAlias("?")]
    [CommandAlias("/?")]
    [CommandAlias("-?")]
    [CommandAlias("--?")]
    [CommandAlias("/h")]
    [CommandAlias("-h")]
    [CommandAlias("--h")]
    [CommandAlias("/help")]
    [CommandAlias("-help")]
    [CommandAlias("--help")]
    public sealed class DefaultHelpCommand : Command
    {
        private static CommandFactory commandFactorySingleton;

        /// <summary>
        /// The command factory used for querying commands.
        /// </summary>
        internal static CommandFactory CommandFactorySingleton
        {
            get
            {
                return commandFactorySingleton;
            }

            set
            {
                if (commandFactorySingleton != null)
                {
                    throw new InvalidOperationException("Value has already been set.");
                }

                commandFactorySingleton = value;
            }
        }

        private readonly CommandFactory factory;

        /// <summary>
        /// Initializes a new instance of the <see cref="DefaultHelpCommand"/> class.
        /// </summary>
        public DefaultHelpCommand()
            : this((Assembly[])null)
        {
        }

        /// <summary>
        ///    This is a specific command that will provide help for.
        /// </summary>
        [Option(CommandOption.NoName, OptionValueType.NoValue)]
        public string CommandName { get; set; }

        /// <summary>
        ///    Create a help command that provides help for command objects in
        ///    the specified assembly.  If the assembly is null then the assembly
        ///    of the help object will be used.
        /// </summary>
        /// <param name="commandAssembly">
        ///    Assembly that contains commands.
        /// </param>
        public DefaultHelpCommand(Assembly commandAssembly)
            : this(new Assembly[] { commandAssembly })
        {
        }

        /// <summary>
        ///    Create a help command that provides help for command objects in
        ///    the specified assembly.  If the assembly is null then the assembly
        ///    of the help object will be used.
        /// </summary>
        /// <param name="commandAssemblies">
        ///    Assemblies that contain commands.
        /// </param>
        public DefaultHelpCommand(Assembly[] commandAssemblies)
        {
            if (commandAssemblies != null)
            {
                factory = new CommandFactory(commandAssemblies, new StandardOptionParser());
            }
            else
            {
                if (commandFactorySingleton != null)
                {
                    this.factory = commandFactorySingleton;
                }
                else
                {
                    factory = new CommandFactory(this.GetType().Assembly, new StandardOptionParser());
                }
            }
        }

        /// <summary>
        ///    Implementation help command.  If a specific command is specified then help for
        ///    that command will be output.  If not command is specified then a list of all commands
        ///    will be written to the output.
        /// </summary>
        protected override void OnRun()
        {
            this.Output.WriteLine();
            if (this.CommandName != null && factory.Commands[this.CommandName] != null)
            {
                factory.Commands[this.CommandName].PrintFullUsage(Console.Out);
            }
            else
            {
                if (this.CommandName != null && factory.Commands[this.CommandName] == null)
                {
                    this.Output.WriteLine("Unknown command '{0}'", this.CommandName);
                    this.Output.WriteLine();
                }

                this.Output.WriteLine("The following commands are available");
                this.Output.WriteLine();

                // Sort command names.
                string[] names = new string[factory.Commands.Count];
                for (int i = 0; i < names.Length; i++)
                {
                    names[i] = factory.Commands[i].Name;
                }

                Array.Sort(names);

                foreach (string name in names)
                {
                    CommandSpecification spec = factory.Commands[name];
                    this.Output.WriteLine("  {0} - {1}", spec.Name, spec.BriefDescription);
                }
            }
        }
    }
}
