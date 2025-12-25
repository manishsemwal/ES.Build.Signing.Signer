// ----------------------------------------------------------------------------------------
// <copyright file="CommandAttribute.cs" company="Microsoft">
//      Copyright (c) Microsoft. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Common.OsgTools
{
    using System;

    /// <summary>
    ///    The command attribute is used to mark a class as a command.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class)]
    public sealed class CommandAttribute : Attribute
    {
        /// <summary>
        ///    Constructs a command attribute.
        /// </summary>
        /// <param name="name">
        ///    Name of the command.
        /// </param>
        public CommandAttribute(string name)
        {
            this.Name = name;
            this.BriefUsage = string.Empty;
            this.GeneralInformation = string.Empty;
            this.DebugCommand = false;
        }

        /// <summary>
        ///    Gets and sets the name of the command.
        /// </summary>
        public string Name
        {
            get;
            private set;
        }

        /// <summary>
        ///    Gets or sets a brief description of the command.
        /// </summary>
        public string BriefDescription
        {
            get;
            set;
        }

        /// <summary>
        ///    One line description of the command.
        /// </summary>
        public string BriefUsage
        {
            get;
            set;
        }

        /// <summary>
        ///    Gets or sets the detailed usage for the command.
        /// </summary>
        public string GeneralInformation
        {
            get;
            set;
        }

        /// <summary>
        ///    Gets or sets whether unnamed options are allowed.
        /// </summary>
        public bool AllowNoNameOptions
        {
            get;
            set;
        }

        /// <summary>
        /// Gets or sets whether this is a command to be displayed for debugging only.
        /// </summary>
        public bool DebugCommand
        {
            get;
            set;
        }
    }
}
