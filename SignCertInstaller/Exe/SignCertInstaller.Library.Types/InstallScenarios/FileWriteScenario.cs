// <copyright file="FileWriteScenario.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.SignCertInstaller.Library.Types;

/// <summary>
/// Specifies a set of Secrets, which key vaults to download them from, and which folder to write them to.
/// </summary>
[Obsolete("FileWriteScenario is deprecated and used for backwards compatibility, please use AzureKeyVaultToFile instead.")]
public class FileWriteScenario : AzureKeyVaultToFile
{
    /// FileWriteScenario is for backwards compatibility, please use AzureKeyVaultToFile instead when possible
}