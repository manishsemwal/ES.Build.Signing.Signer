// ----------------------------------------------------------------------------------------
// <copyright file="OptionSpecificationException.cs" company="Microsoft">
//      Copyright (c) Microsoft. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Common.OsgTools
{
    using System;
    using System.Runtime.Serialization;

    /// <summary>
    ///    Exception thrown when there is an error loading the command option specifications.
    /// </summary>
    [Serializable]
    public class OptionSpecificationException : CommandException
    {
        /// <summary>
        ///    Default constructor.
        /// </summary>
        public OptionSpecificationException()
        {
        }

        /// <summary>
        ///    Create exception with specified message.
        /// </summary>
        /// <param name="message">
        ///    Error message.
        /// </param>
        public OptionSpecificationException(string message)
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
        public OptionSpecificationException(string message, System.Exception exception)
            : base(message, exception)
        {
        }

        /// <summary>
        /// Constructor used by serialization.
        /// </summary>
        /// <param name="info">The <see cref="T:System.Runtime.Serialization.SerializationInfo" /> that holds the serialized object data about the exception being thrown.</param>
        /// <param name="context">The <see cref="T:System.Runtime.Serialization.StreamingContext" /> that contains contextual information about the source or destination.</param>
        protected OptionSpecificationException(SerializationInfo info, StreamingContext context)
            : base(info, context)
        {
        }
    }
}
