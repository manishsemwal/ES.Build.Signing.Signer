// ---------------------------------------------------------------------------
// <copyright file="signerwrapperexception.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ---------------------------------------------------------------------------

namespace Microsoft.Internal.Windows.Tools.Signing.OemResign
{

    using System;

    [Serializable]
    public class SignerWrapperException : Exception
    {
        public SignerWrapperException() { }
        public SignerWrapperException(string message) : base(message) { }
        public SignerWrapperException(string message, Exception inner) : base(message, inner) { }
        protected SignerWrapperException(
            System.Runtime.Serialization.SerializationInfo info,
            System.Runtime.Serialization.StreamingContext context)
            : base(info, context)
        { }
    }
}
