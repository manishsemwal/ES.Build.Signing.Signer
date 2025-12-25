// <copyright file="ISecretDownloader.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

// Ignore Spelling: Downloader

namespace ES.Build.Signing.SignCertInstaller.Interfaces;

public interface ISecretDownloader
{
    AppSettings AppSettings { get; }

    /// <summary>
    /// Downloads the specified secrets from key vault and writes them to file.
    /// </summary>
    /// <param name="secrets">A list of FileWriteSecretSpecification objects that specify the secrets to download, their IDs, and where to save them to.</param>
    /// <returns>The specifications for any secrets that could not be downloaded or written.</returns>
    List<FileWriteSecretSpecification> DownloadSecretsById(List<FileWriteSecretSpecification> secrets);

    /// <summary>
    /// Downloads all of the secrets associated with the current scenario and writes them to file according to their specifications.
    /// </summary>
    /// <param name="scenario">The scenario to download for.</param>
    /// <returns>A return code indicating success or failure.</returns>
    public ReturnCode DownloadSecretsByScenario(AzureKeyVaultToFile scenario);

    /// <summary>
    /// Downloads the specified secrets from the specified vault if present and writes them to file.
    /// </summary>
    /// <param name="vaultURL">The URL of the key vault to get secrets from.</param>
    /// <param name="secretsToFind">The specifications of which secrets to download and where to write them to.</param>
    /// <param name="cancelToken">A cancellation token specifying when the attempt should time out</param>
    /// <returns>'secretsToFind' with found secrets removed from the list.</returns>
    public Task<List<FileWriteSecretSpecification>> DownloadSecretsByVaultAsync(Uri vaultURL, List<FileWriteSecretSpecification> secretsToFind);

    /// <summary>
    /// Gets the secrets from the first available vault in a redundant set of key vaults.
    /// </summary>
    /// <param name="vaultURLs">A set of one or more redundant key vaults to get certificates from.</param>
    /// <param name="secretsToFind">The names of secrets to retrieve.</param>
    /// <returns>The certificates from the first vault successfully accessed as SecretBundle objects</returns>
    public Task<List<FileWriteSecretSpecification>> DownloadSecretsByVaultSet(List<Uri> vaultURLs, List<FileWriteSecretSpecification> secretsToFind);
}