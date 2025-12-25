// <copyright file="AdminCheck.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.SignCertInstaller.Implementations;

using ES.Build.Signing.SignCertInstaller.Interfaces;
using System.Security.Principal;

/// <summary>
/// Class for determining if this app is run in admin context
/// </summary>
internal sealed class AdminCheck : IAdminCheck
{
    /// <summary>
    /// Singleton self-building instance.
    /// </summary>
    public static AdminCheck Instance = new();

    /// <summary>
    /// Determines whether this app is run in admin context
    /// </summary>
    public bool RunningAsAdmin()
    {
        return new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator);
    }
}
