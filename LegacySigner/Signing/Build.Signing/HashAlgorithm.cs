// ----------------------------------------------------------------------------------------
// <copyright file="HashAlgorithm.cs" company="Microsoft">
//      Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Signing
{
    /// <summary>
    /// A enumerated type representing the hash algorithm.
    /// </summary>
    /// <remarks>The ordering is important as it is used to ensure files are signed in the correct order.</remarks>
    public enum HashAlgorithm
    {
        /// <summary>
        /// The SHA1 hash algorithm.
        /// </summary>
        Sha1 = 0,

        /// <summary>
        /// The SHA256 hash algorithm.
        /// </summary>
        Sha256,

        /// <summary>
        /// The 384 length version of the Sha2 algorithm
        /// </summary>
        Sha384
    }
}
