// ----------------------------------------------------------------------------------------
// <copyright file="IPrsIdProvider.cs" company="Microsoft">
//      Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Signing
{
    /// <summary>
    /// An interface defining a PRS ID provider.
    /// </summary>
    public interface IPrsIdProvider
    {
        /// <summary>
        /// Gets the policy PRS identifier.
        /// </summary>
        /// <param name="ekuType">Type of the EKU.</param>
        /// <param name="algorithmType">Type of the algorithm.</param>
        /// <param name="hashType">Type of the hash.</param>
        /// <param name="certificateRoot">The certificate root.</param>
        /// <param name="architecture">The architecture.</param>
        /// <param name="signingType">Signign type to get ID for</param>
        /// <returns>The policy PRS identifier.</returns>
        /// <remarks>Mostly used by authenticode signing.</remarks>
        PrsId GetPrsId(string ekuType, AlgorithmType algorithmType, HashType hashType, string certificateRoot, string architecture, SigningType signingType);

        /// <summary>
        /// Gets the CopsIDs for the given tuple
        /// </summary>
        /// <param name="ekuType">Type of the EKU.</param>
        /// <param name="algorithmType">Type of the algorithm.</param>
        /// <param name="hashType">Type of the hash.</param>
        /// <param name="certificateRoot">The certificate root.</param>
        /// <param name="architecture">The architecture.</param>
        /// <returns>The CopsIDs for the given tuple, or null if not found</returns>
        CopsIDs GetCopsIDs(string ekuType, AlgorithmType algorithmType, HashType hashType, string certificateRoot, string architecture);

        /// <summary>
        /// Gets the policy PRS identifier.
        /// </summary>
        /// <param name="urtVersion">The URT version.</param>
        /// <param name="signingType">Signign type to get ID for</param>
        /// <returns>The policy PRS identifier.</returns>
        /// <remarks>Mostly used by strong name signing.</remarks>
        PrsId GetPrsId(string urtVersion, SigningType signingType);

        /// <summary>
        /// Gets the signing type by policy.
        /// </summary>
        /// <returns></returns>
        SigningType GetSigningTypeByPolicy();
    }
}
