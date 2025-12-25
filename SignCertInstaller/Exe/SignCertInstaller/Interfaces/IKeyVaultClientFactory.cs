// <copyright file="IKeyVaultClientFactory.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.SignCertInstaller.Interfaces;

/// <summary>
/// An interface for a KeyVaultClientFactory
/// </summary>
public interface IKeyVaultClientFactory
{
    /// <summary>
    /// Creates and returns a KeyVaultClient
    /// <param name="uri">KeyVault uri to connect to.</param>
    /// </summary>
    SecretClient GetClient(Uri uri);
}
