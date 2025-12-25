// <copyright file="ILastUpdateProvider.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.SignCertInstaller.Interfaces;

using System;
using System.Collections.Generic;
using System.Security.Cryptography.X509Certificates;
using System.Threading.Tasks;

public interface ILastUpdateProvider
{
    /// <summary>
    /// Checks if the contents of the current install scenario need updating on the local machine, based on vault data and a local token.
    /// </summary>
    /// <param name="scenario">The install scenario to check for.</param>
    /// <returns>A task containing the state of the token for this scenario.</returns>
    Task<TokenState> NeedsUpdate(Scenario scenario);

    /// <summary>
    /// Gets the last key vault used to install certificates.
    /// </summary>
    /// <param name="scenario">The install scenario to check for.</param>
    /// <returns>The last used key vault if any, or null if the token is old, or there is no token.</returns>
    Uri? GetLastUsedKeyVault(Scenario scenario);

    /// <summary>
    /// Removes the LastUpdate token for the specified install scenario.
    /// </summary>
    /// <param name="scenario">The install scenario to remove the token for.</param>
    void RemoveToken(Scenario scenario);

    /// <summary>
    /// Updates the last write time of the token to allow other tools, to notice updates to these files.
    /// </summary>
    /// <param name="scenario">The install scenario to update the token for.</param>
    /// <param name="refreshTime">The time the certs would have been installed.</param>
    void RefreshTokenFileTime(Scenario scenario, DateTimeOffset refreshTime);

    /// <summary>
    /// Updates the LastUpdate token for the specified install scenario to the specified time.
    /// If there is no token, a new one will be created.
    /// </summary>
    /// <param name="scenario">The install scenario to update the token for.</param>
    /// <param name="installTime">The time the certs were installed.</param>
    /// <param name="certificatesInstalled">The certificates that were installed.</param>
    void SetToken(Scenario scenario, DateTimeOffset installTime, string keyVaultUsed, Dictionary<string, X509Certificate2> certificatesInstalled);

    /// <summary>
    /// Gets the cert name/thumbprint combination stored in the Token if any.
    /// </summary>
    /// <param name="scenario">The install scenario to get thumbprints for.</param>
    /// <returns>The mapping or null if no Token exists.</returns>
    Dictionary<string, string>? GetTestCertificateThumbprints(Scenario scenario);
}