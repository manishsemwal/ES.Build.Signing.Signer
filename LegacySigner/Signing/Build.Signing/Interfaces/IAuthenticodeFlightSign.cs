// ----------------------------------------------------------------------------------------
// <copyright file="IAuthenticodeFlightSign.cs" company="Microsoft">
//      Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Signing
{
    /// <summary>
    /// The Flight Signing Interface.
    /// </summary>
    public interface IAuthenticodeFlightSign : IAuthenticodeDigestSign, IAuthenticodeSign
    {
        /// <summary>
        /// Determines whether configured to perform release signing.
        /// </summary>
        /// <returns>True if the environment is configured, false otherwise.</returns>
        bool IsEnvironmentFlightSignConfigured();
    }
}
