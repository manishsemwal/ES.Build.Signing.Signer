// ----------------------------------------------------------------------------------------
// <copyright file="CommandAliasAttribute.cs" company="Microsoft">
//      Copyright (c) Microsoft. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Common.OsgTools
{
    using System;

    /// <summary>
    ///    The command alias attribute is used to indicate that a command
    ///    can be referred to by more than one name.  This allows aliasing
    ///    a number of commands to the same command object.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = true)]
    public sealed class CommandAliasAttribute : Attribute
    {
        /// <summary>
        ///    Constructs an alias attribute with the specified alias.
        /// </summary>
        /// <param name="alias">
        ///    Alias for command.
        /// </param>
        public CommandAliasAttribute(string alias)
        {
            this.Alias = alias;
        }

        /// <summary>
        /// Gets the alias.
        /// </summary>
        public string Alias
        {
            get;
            private set;
        }
    }
}
