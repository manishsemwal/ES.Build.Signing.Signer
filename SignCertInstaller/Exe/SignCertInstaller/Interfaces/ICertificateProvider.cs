// <copyright file="ICertificateProvider.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.SignCertInstaller.Interfaces;

/// <summary>
/// A class for getting certificates from Azure Key Vault
/// </summary>
public interface ICertificateProvider
{
    /// <summary>
    /// Gets all the available certificates in a specific key vault.
    /// </summary>
    /// <param name="vaultURL">The URL to the key vault</param>
    /// <param name="afterSecretListCallback">An action to call after metadata is found</param>
    /// <param name="cancelToken">A cancellation token</param>
    /// <returns>The certificates from the vault</returns>
    Task<KeyVaultSecretsResponse> DownloadCertificatesByVaultAsync(Uri vaultURL, Func<Task> afterSecretListCallback, CancellationToken cancelToken);

    /// <summary>
    /// Gets all the certificates from a set of key vaults.
    /// <paramref name="vaultURLs">The URLs to the key vaults in the set</>
    /// </summary>
    /// <param name="vaultURLs">The URIs to the key vaults to check</param>
    /// <param name="preferredKeyVaultUri">The preferred key vault to use first</param>
    Task<KeyVaultSecretsResponse> DownloadCertificatesByVaultSetAsync(Uri[] vaultURLs, Uri? preferredKeyVaultUri);

    /// <summary>
    /// Gets the certificate metadata from key vault as SecretItem objects.
    /// </summary>
    /// <param name="vaultURL">The URL to the key vault</param>
    /// <param name="secretsToFind">A collection of SecretSpecificatio objects that define which certificates to get metadata for</param>
    /// <param name="keyVaultClient">A client to connect to key vault</param>
    /// <param name="cancelToken">A cancellation token</param>
    /// <returns>The certificate metadata as SecretProperties objects</returns>
    Task<List<SecretProperties>> GetCertificatesListByVaultAsync(Uri vaultURL, List<SecretSpecification> secretsToFind, SecretClient? keyVaultClient, CancellationToken cancelToken);

    /// <summary>
    /// Gets a set of return codes and error messages corresponding to failed Azure HTTP requests if any.
    /// </summary>
    /// <returns>A Dictionary containing a Return Code and an error message for each failed HTTP request.</returns>
    Dictionary<Uri, (ReturnCode, string)> GetResponseErrors();

    /// <summary>
    /// Gets a specific certificate or secret from key vault.
    /// </summary>
    /// <param name="secretId">The secret ID</param>
    /// <param name="token">A cancellation token</param>
    /// <returns>The certificate or secret as a KeyVaultSecret object</returns>
    Task<KeyVaultSecretsResponse> GetSecretAsync(string secretId, CancellationToken token);
}
