// <copyright file="ICertificateLoader.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.SignCertInstaller.Interfaces
{
    using System.Threading.Tasks;

    /// <summary>
    /// Class for loading Test-Certificates
    /// </summary>
    public interface ICertificateLoader
    {
        /// <summary>
        /// Loads the given certificates
        /// </summary>
        /// <param name="scenario">An AzureKeyVaultToCertStore that defines which certificates to look for</param>
        /// <param name="preferredKeyVaultUri">The preferred key vault to use</param>
        /// <returns>A return result indicating result and certificates changed</returns>
        Task<ScenarioReturnResult> LoadCertificatesAsync(AzureKeyVaultToCertStore scenario, Uri? preferredKeyVaultUri);

        /// <summary>
        /// Loads the given certificates from file to cert store
        /// </summary>
        /// <param name="scenario">An AzureKeyVaultToCertStore that defines which certificates to look for</param>
        /// <returns>A return result indicating result and certificates changed</returns>
        ScenarioReturnResult LoadCertificates(FileToCertStore scenario);

        /// <summary>
        /// Generates and Loads the given certificates
        /// </summary>
        /// <param name="scenario"></param>
        /// <returns>A return result indicating result and certificates changed</returns>
        ScenarioReturnResult LoadCertificates(SelfSignedToCertStore scenario);
    }
}
