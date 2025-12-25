// ---------------------------------------------------------------------------
// <copyright file="inf2catwrapperexception.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ---------------------------------------------------------------------------

namespace Microsoft.Internal.Windows.Tools.Signing.OemResign
{
    using System;

    [Serializable]
    public class Inf2CatWrapperException : Exception
    {
        public Inf2CatWrapperException() { }
        public Inf2CatWrapperException(string message) : base(message) { }
        public Inf2CatWrapperException(string message, Exception inner) : base(message, inner) { }
        protected Inf2CatWrapperException(
            System.Runtime.Serialization.SerializationInfo info,
            System.Runtime.Serialization.StreamingContext context)
            : base(info, context)
        { }
    }
}
