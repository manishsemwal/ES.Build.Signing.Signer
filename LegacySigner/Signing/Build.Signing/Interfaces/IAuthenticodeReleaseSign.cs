// ----------------------------------------------------------------------------------------
// <copyright file="IAuthenticodeReleaseSign.cs" company="Microsoft">
//      Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Signing
{
    /// <summary>
    /// An interface defining a class that performs authenticode release signing.
    /// </summary>
    public interface IAuthenticodeReleaseSign : IAuthenticodeSign
    {
        /// <summary>
        /// Determines whether configured to perform release signing.
        /// </summary>
        /// <returns>True if the environment is configured, false otherwise.</returns>
        bool IsEnvironmentReleaseSignConfigured();

        /// <summary>
        /// Determines whether configured to perform smart signing.
        /// </summary>
        /// <returns>True if the environment is configured, false otherwise.</returns>
        bool IsEnvironmentSmartSignConfigured();
    }
}
