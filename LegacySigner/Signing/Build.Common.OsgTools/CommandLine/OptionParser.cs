// ----------------------------------------------------------------------------------------
// <copyright file="OptionParser.cs" company="Microsoft">
//      Copyright (c) Microsoft. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Common.OsgTools
{
    /// <summary>
    ///    Base class for what parses the command line.
    /// </summary>
    public abstract class OptionParser
    {
        /// <summary>
        ///    Gets the command name based on command line arguments.
        /// </summary>
        /// <param name="arguments">
        ///    Command line arguments.
        /// </param>
        /// <returns>
        ///    Command name.
        /// </returns>
        public abstract string ParseCommandName(string[] arguments);

        /// <summary>
        ///    Parses the command line based on the options specifications.
        /// </summary>
        /// <param name="arguments">
        ///    Command line arguments.
        /// </param>
        /// <param name="optionSpecifications">
        ///    Option specifications.
        /// </param>
        /// <returns>The CommandOptionCollection parsed from the provided arguments.</returns>
        public abstract CommandOptionCollection Parse(string[] arguments, OptionSpecificationCollection optionSpecifications);

        /// <summary>
        /// This is called to have the parser set the value of an option on a command.
        /// </summary>
        /// <param name="command">Command.</param>
        /// <param name="optionSpecification">Option specification.</param>
        /// <param name="commandOption">Option.</param>
        public abstract void SetOptionProperty(object command, OptionSpecification optionSpecification, CommandOption commandOption);
    }
}
