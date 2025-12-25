// <copyright file="SignerException.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace Microsoft.Build.Signing
{
    using System;

    /// <summary>
    /// Common exception type for signing
    /// </summary>
    [Serializable()]
    public class SignerException : System.Exception
    {
        public SignerException() : base() { }
        public SignerException(string message) : base(message) { }
        public SignerException(string message, System.Exception inner) : base(message, inner) { }

        // A constructor is needed for serialization when an
        // exception propagates from a remoting server to the client.
        protected SignerException(System.Runtime.Serialization.SerializationInfo info,
            System.Runtime.Serialization.StreamingContext context) : base(info, context) { }
    }

}
