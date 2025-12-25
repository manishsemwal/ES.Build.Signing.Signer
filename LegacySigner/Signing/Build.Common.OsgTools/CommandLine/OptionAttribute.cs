// ----------------------------------------------------------------------------------------
// <copyright file="OptionAttribute.cs" company="Microsoft">
//      Copyright (c) Microsoft. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Common.OsgTools
{
    using System;

    /// <summary>
    ///    The option attribute is used to identify command line options on command
    ///    objects.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Property, AllowMultiple = true)]
    public sealed class OptionAttribute : Attribute
    {
        /// <summary>
        ///    Constructor for option attribute.
        /// </summary>
        /// <param name="name">
        ///    Name of option.
        /// </param>
        /// <param name="valueType">
        ///    Kind of value supplied to the option.
        /// </param>
        public OptionAttribute(string name, OptionValueType valueType)
        {
            this.Name = name;
            this.ValueType = valueType;
        }

        /// <summary>
        ///    Constructor for option attribute.
        /// </summary>
        /// <param name="name">
        ///    Name of option.
        /// </param>
        /// <param name="optionAlias">
        ///    Alias of option.
        /// </param>
        /// <param name="valueType">
        ///    Kind of value supplied to the option.
        /// </param>
        public OptionAttribute(string name, string optionAlias, OptionValueType valueType)
        {
            this.Name = name;
            this.OptionAlias = optionAlias;
            this.ValueType = valueType;
        }

        /// <summary>
        ///    Name of the option.
        /// </summary>
        public string Name
        {
            get;
            private set;
        }

        /// <summary>
        ///    The alias of the option.
        /// </summary>
        public string OptionAlias
        {
            get;
            private set;
        }

        /// <summary>
        ///    The kind of value that is associated with the command line switch.
        /// </summary>
        public OptionValueType ValueType
        {
            get;
            private set;
        }

        /// <summary>
        ///    Gets or sets whether there can be multiple instances of this option
        ///    on the command line.
        /// </summary>
        public bool IsMultipleValue
        {
            get;
            set;
        }

        /// <summary>
        ///    Gets or sets the default value of the option.
        /// </summary>
        public string DefaultValue
        {
            get;
            set;
        }

        /// <summary>
        ///    If an option is marked as a final option it means the remaining options
        ///    after the option switch are values of this option and are not parsed
        ///    by the command line parser.
        /// </summary>
        public bool IsFinalOption
        {
            get;
            set;
        }

        /// <summary>
        ///    The description of the option.
        /// </summary>
        public string Description
        {
            get;
            set;
        }

        /// <summary>
        ///    If the option is a collection then this specifies
        ///    the type of objects in that collection.
        /// </summary>
        public Type CollectionType
        {
            get;
            set;
        }

        /// <summary>
        /// A description for the value the option takes. (i.e. if the option specifies a file for input,
        /// the description would be: '{file}'.
        /// </summary>
        public string ValueDescription
        {
            get;
            set;
        }
    }
}
