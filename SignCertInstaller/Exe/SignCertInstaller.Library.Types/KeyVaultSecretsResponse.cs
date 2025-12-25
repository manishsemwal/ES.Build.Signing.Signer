// <copyright file="KeyVaultSecretsResponse.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.SignCertInstaller.Library.Types;

using System;
using Azure.Security.KeyVault.Secrets;

/// <summary>
/// Holds the secrets and other values used to get the secrets from the key vault.
/// </summary>
public class KeyVaultSecretsResponse
{
    public const string NO_KEYVAULT_URI = "http://no-keyvault-uri.uri/";

    /// <summary>
    /// Gets or sets the secrets from the key vault.
    /// </summary>
    public KeyVaultSecret[] Secrets { get; set; }

    /// <summary>
    /// Gets or sets the key vault uri.
    /// </summary>
    public Uri KeyVault { get; set; }

    /// <summary>
    /// Creates an empty instance of the <see cref="KeyVaultSecretsResponse"/> class.
    /// </summary>
    public KeyVaultSecretsResponse()
    {
        KeyVault = new Uri(NO_KEYVAULT_URI);
        Secrets = [];
    }
}
