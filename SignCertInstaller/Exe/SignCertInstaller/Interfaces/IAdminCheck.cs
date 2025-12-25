// <copyright file="IAdminCheck.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.SignCertInstaller.Interfaces;

/// <summary>
/// Class for determining if this app is run in admin context
/// </summary>
public interface IAdminCheck
{
    /// <summary>
    /// Determines whether this app is run in admin context
    /// </summary>
    bool RunningAsAdmin();
}
