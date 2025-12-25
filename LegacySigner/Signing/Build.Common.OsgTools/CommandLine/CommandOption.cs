// ----------------------------------------------------------------------------------------
// <copyright file="CommandOption.cs" company="Microsoft">
//      Copyright (c) Microsoft. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Common.OsgTools
{
    using System.Collections.Specialized;

    /// <summary>
    ///    A command line option.
    /// </summary>
    public class CommandOption
    {
        /// <summary>
        ///    Name used for options that are not associated with an option.
        /// </summary>
        public const string NoName = "";

        /// <summary>
        ///    Constructs option with the specified name.
        /// </summary>
        /// <param name="name">
        ///    Option name.
        /// </param>
        public CommandOption(string name)
        {
            this.Values = new StringCollection();
            this.Name = name;
        }

        /// <summary>
        ///    Gets option name.
        /// </summary>
        public string Name
        {
            get;
            private set;
        }

        /// <summary>
        ///    Adds value to option.
        /// </summary>
        /// <param name="optionValue">
        ///    Value to add.
        /// </param>
        public void Add(string optionValue)
        {
            this.Values.Add(optionValue);
        }

        /// <summary>
        ///    Gets option value.  First option value if option
        ///    has more than one value.
        /// </summary>
        public string Value
        {
            get
            {
                if (this.Values.Count > 0)
                {
                    return this.Values[0];
                }

                return string.Empty;
            }
        }

        /// <summary>
        ///    Gets all values for option.
        /// </summary>
        public StringCollection Values
        {
            get;
            private set;
        }

        /// <summary>
        /// Gets value at the specified index.
        /// </summary>
        /// <value>
        /// The <see cref="System.String"/>.
        /// </value>
        /// <param name="index">The index.</param>
        /// <returns>The value at the specified index.</returns>
        public string this[int index]
        {
            get
            {
                return this.Values[index];
            }
        }
    }
}