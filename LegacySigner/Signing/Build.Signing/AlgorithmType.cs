// ----------------------------------------------------------------------------------------
// <copyright file="AlgorithmType.cs" company="Microsoft">
//      Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Signing
{
    /// <summary>
    /// An enumerated type representing the algorithm type.
    /// </summary>
    public enum AlgorithmType
    {
        /// <summary>
        /// The SHA1 algorithm.
        /// </summary>
        Sha1,

        /// <summary>
        /// The SHA2 algorithm.
        /// </summary>
        Sha2,

        /// <summary>
        /// Both SHA1 and SHA2 algorithms.
        /// </summary>
        Sha1And2,

        /// <summary>
        /// The SHA384 algorithm.
        /// </summary>
        Sha384,

        /// <summary>
        /// Eliptical Curve Cryptography algorithm
        /// </summary>
        Ecc,
    }
}
