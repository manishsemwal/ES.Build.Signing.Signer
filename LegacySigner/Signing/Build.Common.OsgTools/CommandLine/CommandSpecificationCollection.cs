// ----------------------------------------------------------------------------------------
// <copyright file="CommandSpecificationCollection.cs" company="Microsoft">
//      Copyright (c) Microsoft. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Common.OsgTools
{
    using System;
    using System.Collections.ObjectModel;

    /// <summary>
    ///    A collection of command specifications.
    /// </summary>
    public class CommandSpecificationCollection : Collection<CommandSpecification>
    {
       /// <summary>
       /// Initializes a new instance of the <see cref="CommandSpecificationCollection"/> class.
       /// </summary>
        public CommandSpecificationCollection()
        {
        }

        /// <summary>
        /// Allows access to a specific specification by the name or alias of the command.
        /// </summary>
        /// <value>
        /// The <see cref="CommandSpecification" />.
        /// </value>
        /// <param name="name">The name.</param>
        /// <returns>The CommandSpecification with the provided name.</returns>
        public CommandSpecification this[string name]
        {
            get
            {
                foreach (CommandSpecification cs in this.Items)
                {
                    if (String.Equals(name, cs.Name, StringComparison.OrdinalIgnoreCase))
                    {
                        return cs;
                    }

                    if (cs.CommandAliases.Count > 0)
                    {
                        // The command has aliases.  Need to check those too.
                        foreach (string alias in cs.CommandAliases)
                        {
                            if (String.Equals(name, alias, StringComparison.OrdinalIgnoreCase))
                            {
                                return cs;
                            }
                        }
                    }
                }

                return null;
            }
        }
    }
}
