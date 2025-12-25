// <copyright file="IScenarioHandler.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.SignCertInstaller.Interfaces;

using System.Threading.Tasks;

/// <summary>
/// A class for the front end of SignCertInstaller that installs certificates
/// </summary>
public interface IScenarioHandler
{
    /// <summary>
    /// Sets up the signing certificates
    /// </summary>
    Task<ReturnCode> Run();
}
