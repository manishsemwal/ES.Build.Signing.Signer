// ----------------------------------------------------------------------------------------
// <copyright file="CommandSpecification.cs" company="Microsoft">
//      Copyright (c) Microsoft. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Common.OsgTools
{
    using System;
    using System.Collections.Specialized;
    using System.Diagnostics;
    using System.Globalization;
    using System.IO;

    /// <summary>
    ///    The CommandSpecification is an object that describes a command.  It is
    ///    constructed from the attributes on the Command object.
    /// </summary>
    public class CommandSpecification
    {
        private readonly CommandAttribute commandAttribute;

        /// <summary>
        ///    Constructs a command specification based on the type.
        /// </summary>
        /// <param name="type">
        ///    Type of command.
        /// </param>
        public CommandSpecification(Type type)
        {
            if (type == null)
            {
                throw new ArgumentNullException("type");
            }

            this.CommandType = type;

            object[] attributes = this.CommandType.GetCustomAttributes(typeof(CommandAttribute), false);
            Debug.Assert(attributes != null, "attributes != null");
            Debug.Assert(attributes.Length > 0, "attributes.Length > 0");

            this.commandAttribute = attributes[0] as CommandAttribute;

            this.OptionSpecifications = new OptionSpecificationCollection();
            this.OptionSpecifications.LoadFromType(this.CommandType);

            // Add any aliases of the command.
            this.CommandAliases = new StringCollection();
            object[] aliasAttributes = this.CommandType.GetCustomAttributes(typeof(CommandAliasAttribute), true);
            foreach (CommandAliasAttribute aliasAttribute in aliasAttributes)
            {
                this.CommandAliases.Add(aliasAttribute.Alias);
            }
        }

        /// <summary>
        ///    Gets whether this command allows unnamed options.
        /// </summary>
        public bool AllowNoNameOptions
        {
            get
            {
                return this.commandAttribute.AllowNoNameOptions;
            }
        }

        /// <summary>
        ///    Command name.
        /// </summary>
        public string Name
        {
            get
            {
                return this.commandAttribute.Name;
            }
        }

        /// <summary>
        ///    Usage for command.
        /// </summary>
        public string GeneralInformation
        {
            get
            {
                return this.commandAttribute.GeneralInformation;
            }
        }

        /// <summary>
        /// Gets the brief description.
        /// </summary>
        /// <value>
        /// The brief description.
        /// </value>
        public string BriefDescription
        {
            get
            {
                return this.commandAttribute.BriefDescription;
            }
        }

        /// <summary>
        ///    Gets one line description of usage.
        /// </summary>
        public string BriefUsage
        {
            get
            {
                return this.commandAttribute.BriefUsage;
            }
        }

        /// <summary>
        ///    Specification of command line options.
        /// </summary>
        public OptionSpecificationCollection OptionSpecifications
        {
            get;
            private set;
        }

        /// <summary>
        ///    Type of command.
        /// </summary>
        public Type CommandType
        {
            get;
            private set;
        }

        /// <summary>
        ///    Gets the aliases of the command.
        /// </summary>
        public StringCollection CommandAliases
        {
            get;
            private set;
        }

        /// <summary>
        ///    Prints full usage to the supplied text writer.
        /// </summary>
        /// <param name="writer">
        ///    Output stream to write usage to.
        /// </param>
        public void PrintFullUsage(TextWriter writer)
        {
            if (writer == null)
            {
                throw new ArgumentNullException("writer");
            }

            writer.WriteLine(" {0} - {1}", this.Name, this.BriefDescription);
            writer.WriteLine();
            writer.WriteLine(FormatUtility.FormatStringForWidth(this.GeneralInformation, 2, 0, 80));
            writer.WriteLine(" Usage: {0}", this.BriefUsage);
            writer.WriteLine();
            if (this.OptionSpecifications.Count > 0)
            {
                writer.WriteLine(" Options:");
                writer.WriteLine();

                // Sort option names.

                string[] names = new string[this.OptionSpecifications.Count];
                for (int i = 0; i < names.Length; i++)
                {
                    names[i] = this.OptionSpecifications[i].OptionName;
                }

                Array.Sort(names);

                foreach (string name in names)
                {
                    OptionSpecification spec = this.OptionSpecifications[name];
                    if (spec.Description != null)
                    {
                        string description;

                        if (String.IsNullOrEmpty(spec.OptionAlias))
                        {
                            description = string.Format(CultureInfo.CurrentCulture, spec.Description, spec.OptionName);
                        }
                        else
                        {
                            description = string.Format(CultureInfo.CurrentCulture, spec.Description, spec.OptionName, spec.OptionAlias);
                        }

                        writer.WriteLine(FormatUtility.FormatStringForWidth(description, 2, 2, 80));
                    }
                }
            }
        }

        /// <summary>
        ///    Prints brief usage to the supplied text writer.
        /// </summary>
        /// <param name="writer">
        ///    Output stream to write usage to.
        /// </param>
        public void PrintBriefUsage(TextWriter writer)
        {
            if (writer == null)
            {
                throw new ArgumentNullException("writer");
            }

            writer.WriteLine(" Usage: {0}", this.BriefUsage);
        }
    }
}
