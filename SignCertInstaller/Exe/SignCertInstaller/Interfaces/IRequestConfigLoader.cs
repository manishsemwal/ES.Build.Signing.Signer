// <copyright file="IRequestConfigLoader.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.SignCertInstaller.Interfaces;

using System.Collections.Generic;

/// <summary>
/// Interface for getting KeyVaultSets
/// </summary>
public interface IRequestConfigLoader
{
    /// <summary>
    /// Gets a Directory Configuration from a JSON file
    /// </summary>
    /// <returns>A collection that represents the contents of the request configuration files.</returns>
    List<RequestConfig> GetRequestConfig();
}