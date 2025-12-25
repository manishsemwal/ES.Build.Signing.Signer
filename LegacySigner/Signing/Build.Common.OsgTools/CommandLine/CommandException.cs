// ----------------------------------------------------------------------------------------
// <copyright file="CommandException.cs" company="Microsoft">
//      Copyright (c) Microsoft. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Common.OsgTools
{
    using System;
    using System.Runtime.Serialization;
    using System.Security.Permissions;

    /// <summary>
    ///    Base exception class for all command exceptions.
    /// </summary>
    [Serializable]
    public class CommandException : Exception
    {
        /// <summary>
        ///    Default constructor.
        /// </summary>
        public CommandException()
        {
        }

        /// <summary>
        ///    Create exception with specified message.
        /// </summary>
        /// <param name="message">
        ///    Error message.
        /// </param>
        public CommandException(string message)
            : base(message)
        {
        }

        /// <summary>
        ///    Create command line exception with inner exception.
        /// </summary>
        /// <param name="message">
        ///    Error message.
        /// </param>
        /// <param name="exception">
        ///    Inner exception.
        /// </param>
        public CommandException(string message, Exception exception)
            : base(message, exception)
        {
        }

        /// <summary>
        /// Create exception with serialization info.
        /// </summary>
        /// <param name="info">The <see cref="T:System.Runtime.Serialization.SerializationInfo" /> that holds the serialized object data about the exception being thrown.</param>
        /// <param name="context">The <see cref="T:System.Runtime.Serialization.StreamingContext" /> that contains contextual information about the source or destination.</param>
        protected CommandException(SerializationInfo info, StreamingContext context)
            : base(info, context)
        {
        }

        /// <summary>
        /// Create a command exception for the specified command.
        /// </summary>
        /// <param name="message">The message.</param>
        /// <param name="command">The command.</param>
        public CommandException(string message, Command command)
            : base(message)
        {
            this.Command = command;
        }

        /// <summary>
        ///    Gets or sets the command associated with this exception.
        /// </summary>
        public Command Command
        {
            get;
            set;
        }

        /// <summary>
        /// Gets object for serialization.
        /// </summary>
        /// <param name="info">The <see cref="T:System.Runtime.Serialization.SerializationInfo" /> that holds the serialized object data about the exception being thrown.</param>
        /// <param name="context">The <see cref="T:System.Runtime.Serialization.StreamingContext" /> that contains contextual information about the source or destination.</param>
        /// <PermissionSet>
        /// <IPermission class="System.Security.Permissions.FileIOPermission, mscorlib, Version=2.0.3600.0, Culture=neutral, PublicKeyToken=b77a5c561934e089" version="1" Read="*AllFiles*" PathDiscovery="*AllFiles*" />
        /// <IPermission class="System.Security.Permissions.SecurityPermission, mscorlib, Version=2.0.3600.0, Culture=neutral, PublicKeyToken=b77a5c561934e089" version="1" Flags="SerializationFormatter" />
        /// </PermissionSet>
        [SecurityPermission(SecurityAction.Demand, SerializationFormatter = true)]
        public override void GetObjectData(SerializationInfo info, StreamingContext context)
        {
            base.GetObjectData(info, context);
        }
    }
}
