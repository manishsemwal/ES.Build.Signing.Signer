// ----------------------------------------------------------------------------------------
// <copyright file="UpdateMethod.cs" company="Microsoft">
//      Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Signing
{
    /// <summary>
    /// An enumerated type representing the method by which a test certificate will be updated
    /// </summary>
    public enum UpdateMethod
    {
        /// <summary>
        /// The certificate will be updated using the PKITA certificate generation tool
        /// </summary>
        PKITA,

        /// <summary>
        /// The certificate will be updated manually using another method
        /// </summary>
        Manual
    }
}
