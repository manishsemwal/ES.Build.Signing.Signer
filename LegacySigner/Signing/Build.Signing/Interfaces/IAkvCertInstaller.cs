// ----------------------------------------------------------------------------------------
// <copyright file="IAkvCertInstaller.cs" company="Microsoft">
//      Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Signing
{
    /// <summary>
    /// An interface defining calling tooling to get certificates from AzureKeyVault
    /// </summary>
    public interface IAkvCertInstaller
    {
        /// <summary>
        /// Uses tooling to get certificates from azure key vault
        /// </summary>
        /// <param name="vaultConfigFile">Configuration file to use with tooling</param>
        /// <returns>SignerReturnCode values</returns>
        SignerReturnCode Install(string vaultConfigFile);
    }
}