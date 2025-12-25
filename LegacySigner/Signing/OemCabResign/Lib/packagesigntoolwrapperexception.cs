// ---------------------------------------------------------------------------
// <copyright file="packagesigntoolwrapper.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ---------------------------------------------------------------------------

namespace Microsoft.Internal.Windows.Tools.Signing.OemResign
{
    using System;

    [Serializable]
    public class PackageSignToolWrapperException : Exception
    {
        public PackageSignToolWrapperException() { }
        public PackageSignToolWrapperException(string message) : base(message) { }
        public PackageSignToolWrapperException(string message, Exception inner) : base(message, inner) { }
        protected PackageSignToolWrapperException(
            System.Runtime.Serialization.SerializationInfo info,
            System.Runtime.Serialization.StreamingContext context)
            : base(info, context)
        { }
    }
}
