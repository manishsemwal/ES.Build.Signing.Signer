// <copyright file="AzureBlobContainerName.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.SignCertInstaller.Library.Types;

/// <summary>
/// The blob container names configured in Azure Storage
/// These must be created before using and match exactly.
/// Must be lower case to work with blob storage
/// </summary>
public enum AzureBlobContainerName
{
    /// <summary>
    /// Default value, will most likely cause an error when using AzureBlob storage
    /// </summary>
    None = 0,

    /// <summary>
    /// signcertinstaller blob container to write files to
    /// </summary>
    signcertinstaller = 1,

    /// <summary>
    /// signer blob container to write files to
    /// </summary>
    signer = 2,
}