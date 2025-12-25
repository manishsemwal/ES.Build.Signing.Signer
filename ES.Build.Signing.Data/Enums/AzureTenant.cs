// <copyright file="AzureTenant.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Data.Enums;

/// <summary>
/// An enumerated type representing Azure tenant names.
/// </summary>
public enum AzureTenant
{
    /// <summary>
    /// Corp Tenant
    /// </summary>
    Microsoft = 0,

    /// <summary>
    /// Corp Tenant
    /// </summary>
#pragma warning disable CA1069 // Enums values should not be duplicated
    MSFT = 0,
#pragma warning restore CA1069 // Enums values should not be duplicated

    /// <summary>
    /// PME Tenant
    /// </summary>
    PME,

    /// <summary>
    /// AME Tenant
    /// </summary>
    AME,

    /// <summary>
    /// TORUS Tenant
    /// </summary>
    TORUS
}