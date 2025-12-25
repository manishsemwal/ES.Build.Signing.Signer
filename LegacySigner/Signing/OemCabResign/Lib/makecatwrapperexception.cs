// ---------------------------------------------------------------------------
// <copyright file="makecatwrapperexception.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ---------------------------------------------------------------------------

namespace Microsoft.Internal.Windows.Tools.Signing.OemResign
{
    using System;

    [Serializable]
    public class MakeCatWrapperException : Exception
    {
        public MakeCatWrapperException() { }
        public MakeCatWrapperException(string message) : base(message) { }
        public MakeCatWrapperException(string message, Exception inner) : base(message, inner) { }
        protected MakeCatWrapperException(
            System.Runtime.Serialization.SerializationInfo info,
            System.Runtime.Serialization.StreamingContext context)
            : base(info, context)
        { }
    }
}
