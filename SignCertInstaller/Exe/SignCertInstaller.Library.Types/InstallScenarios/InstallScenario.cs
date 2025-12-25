// <copyright file="InstallScenario.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.SignCertInstaller.Library.Types;

/// <summary>
/// A set of key vaults with certificates to install
/// </summary>
[Obsolete("InstallScenario is deprecated and used for backwards compatibility, please use AzureKeyVaultToCertStore instead.")]
public class InstallScenario : AzureKeyVaultToCertStore
{
    /// InstallScenario is for backwards compatibility, please use AzureKeyVaultToCertStore instead when possible
}
