// ----------------------------------------------------------------------------------------
// <copyright file="IAuthenticodeEsrpSign.cs" company="Microsoft">
//      Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Signing
{
    /// <summary>
    /// An interface defining a class that performs authenticode release signing.
    /// </summary>
    public interface IAuthenticodeEsrpSign : IAuthenticodeSign, IStrongNameReleaseSign
    {
        /// <summary>
        /// Indicates if Esrp is enabled for a signing type
        /// </summary>
        /// <param name="signingType">SigningType to check for</param>
        /// <returns>True if enabled at any level for provided signingtype otherwise false</returns>
        bool EsrpEnabled(SigningType signingType);

        /// <summary>
        /// Get status of a group of scanning operations
        /// </summary>
        /// <param name="correlationId">Correlation ID string to pass into scan service for status</param>
        /// <returns>True if scan is complete, otherwise false</returns>
        bool ScanGroupStatus(string correlationId);
    }
}
