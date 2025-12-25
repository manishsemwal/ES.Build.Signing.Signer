// ---------------------------------------------------------------------------
// <copyright file="hashutilwrapperexception.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ---------------------------------------------------------------------------

namespace Microsoft.Internal.Windows.Tools.Signing.OemResign
{
    using System;

    /// <summary>
    /// HashUtil tool wrapper exception
    /// </summary>
    [Serializable]
    public class HashUtilWrapperException : Exception
    {
        /// <summary>
        /// Constructor
        /// </summary>
        public HashUtilWrapperException() { }
        /// <summary>
        /// Constructor
        /// </summary>
        /// <param name="message">Exception message</param>
        public HashUtilWrapperException(string message) : base(message) { }
        public HashUtilWrapperException(string message, Exception inner) : base(message, inner) { }
        protected HashUtilWrapperException(
            System.Runtime.Serialization.SerializationInfo info,
            System.Runtime.Serialization.StreamingContext context)
            : base(info, context)
        { }
    }
}
