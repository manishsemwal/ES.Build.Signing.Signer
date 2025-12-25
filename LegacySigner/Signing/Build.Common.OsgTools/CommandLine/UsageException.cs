// ----------------------------------------------------------------------------------------
// <copyright file="UsageException.cs" company="Microsoft">
//      Copyright (c) Microsoft. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Common.OsgTools
{
    using System;
    using System.Runtime.Serialization;

    /// <summary>
    ///    Thrown when command line usage is incorrect.
    /// </summary>
    [Serializable]
    public class UsageException : CommandException
    {
        /// <summary>
        ///    Default constructor.
        /// </summary>
        public UsageException() { }

        /// <summary>
        ///    Create usage exception with specified message.
        /// </summary>
        /// <param name="message">
        ///    Error message.
        /// </param>
        public UsageException(string message) : base(message) { }

        /// <summary>
        ///    Create usage exception with inner exception.
        /// </summary>
        /// <param name="message">
        ///    Error message.
        /// </param>
        /// <param name="exception">
        ///    Inner exception.
        /// </param>
        public UsageException(string message, System.Exception exception) : base(message, exception) { }

        /// <summary>
        /// Constructor used by serialization.
        /// </summary>
        /// <param name="info">The <see cref="T:System.Runtime.Serialization.SerializationInfo" /> that holds the serialized object data about the exception being thrown.</param>
        /// <param name="context">The <see cref="T:System.Runtime.Serialization.StreamingContext" /> that contains contextual information about the source or destination.</param>
        protected UsageException(SerializationInfo info, StreamingContext context)
            : base(info, context)
        {
        }
    }
}
