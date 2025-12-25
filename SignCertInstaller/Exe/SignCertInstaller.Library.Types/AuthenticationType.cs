// <copyright file="AuthenticationType.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.SignCertInstaller.Library.Types;

/// <summary>
/// Specifies whether the authentication type is user or certificate based.
/// </summary>
public enum AuthenticationType
{
    /// <summary>
    /// User account: If you do not supply a valid stored certificate or Azure ARC information, SignCertInstaller will attempt to install certificates as the current user.
    /// </summary>
    User = 0,

    /// <summary>
    /// Azure ARC ID: Use the Azure ARC identity of the host machine to authenticate to key vault.
    /// </summary>
    AzureARC,

    /// <summary>
    /// Stored certificate: Use a stored request certificate to authenticate to Active Directory.
    /// </summary>
    Certificate,

    /// <summary>
    /// Using either System Assigned Managed Identity or User Assigned Managed Identity
    /// </summary>
    ManagedIdentity,

    /// <summary>
    /// Uses the AuthSources field to specify a custom set of auth sources
    /// </summary>
    Custom
}
