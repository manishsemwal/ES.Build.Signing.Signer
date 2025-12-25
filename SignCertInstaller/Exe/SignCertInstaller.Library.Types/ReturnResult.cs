// <copyright file="ReturnResult.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.SignCertInstaller.Library.Types;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography.X509Certificates;
using ES.Build.Signing.Extensions;

/// <summary>
/// A class to handle a more detailed return
/// </summary>
public class ReturnResult
{
    public const string KEY_SOURCE = "KeySource";

    /// <summary>
    /// Gets or sets the return code
    /// </summary>
    public ReturnCode ReturnCode { get; set; }

    /// <summary>
    /// Gets the metadata if any for this result.
    /// </summary>
    public Dictionary<string, string> MetaData { get; } = [];

    /// <summary>
    /// Gets the certificates that were installed (or were already installed and skipped)
    /// </summary>
    public Dictionary<string, X509Certificate2> CertificatesInstalled { get; } = [];

    /// <summary>
    /// Gets the certificates that failed to install
    /// </summary>
    public Dictionary<string, X509Certificate2> CertificatesFailed { get; } = [];

    /// <summary>
    /// Gets the certificates that were cleaned (or already absent)
    /// </summary>
    public Dictionary<string, X509Certificate2> CertificatesRemoved { get; } = [];

    /// <summary>
    /// Creates the object with a simple return code
    /// </summary>
    /// <param name="code">The return code to use</param>
    public ReturnResult(ReturnCode code)
    {
        ReturnCode = code;
    }

    /// <summary>
    /// Merge constructor that merges several results into one.
    /// </summary>
    /// <param name="returnResults">The return results to merge together</param>
    public ReturnResult(params ReturnResult[] returnResults)
    {
        if (returnResults?.Length > 0 is false)
        {
            ReturnCode = ReturnCode.Success;
            return;
        }

        ReturnCode =
            returnResults.Any(r => r.ReturnCode == ReturnCode.RootCertificateNeedElevation) ? ReturnCode.RootCertificateNeedElevation :
            returnResults.Any(r => r.ReturnCode == ReturnCode.SignCertInstallerNotEnabled) ? ReturnCode.SignCertInstallerNotEnabled :
            returnResults.Any(r => r.ReturnCode == ReturnCode.BadCommandLine) ? ReturnCode.BadCommandLine :
            returnResults.Any(r => r.ReturnCode == ReturnCode.BadRequestFile) ? ReturnCode.BadRequestFile :
            returnResults.Any(r => r.ReturnCode == ReturnCode.Forbidden) ? ReturnCode.Forbidden :
            returnResults.Any(r => r.ReturnCode == ReturnCode.NoAuthToken) ? ReturnCode.NoAuthToken :
            returnResults.Any(r => r.ReturnCode == ReturnCode.SecretMissingFromKeyVault) ? ReturnCode.SecretMissingFromKeyVault :
            returnResults.Any(r => r.ReturnCode == ReturnCode.KeyVaultsUnavailable) ? ReturnCode.KeyVaultsUnavailable :
            returnResults.Any(r => r.ReturnCode == ReturnCode.CertificateFileNotFound) ? ReturnCode.CertificateFileNotFound :
            returnResults.Any(r => r.ReturnCode == ReturnCode.CertStoreInstallFailure) ? ReturnCode.CertStoreInstallFailure :
            returnResults.Any(r => r.ReturnCode == ReturnCode.SecretDownloadFailure) ? ReturnCode.SecretDownloadFailure :
            returnResults.Any(r => r.ReturnCode == ReturnCode.TimedOut) ? ReturnCode.TimedOut :
            returnResults.Any(r => r.ReturnCode == ReturnCode.Failure) ? ReturnCode.Failure :
            ReturnCode.Success;

        foreach (ReturnResult result in returnResults)
        {
            AddCertificatesInstalled(result.CertificatesInstalled)
                .AddCertificatesFailed(result.CertificatesFailed)
                .AddCertificatesRemoved(result.CertificatesRemoved);
        }
    }

    /// <summary>
    /// Adds a metadata key value pair to the result.
    /// </summary>
    /// <param name="key">The metadata key.</param>
    /// <param name="value">The metadata value.</param>
    public ReturnResult AddMetaData(string key, string value)
    {
        ArgumentNullException.ThrowIfNullOrWhiteSpace(key, nameof(key));
        ArgumentNullException.ThrowIfNullOrWhiteSpace(value, nameof(value));

        MetaData[key] = value;

        return this;
    }

    /// <summary>
    /// Merges the given certificates into the installed certificates. The incoming certificates have priority.
    /// </summary>
    /// <param name="certificates">The certificates to add.</param>
    public ReturnResult AddCertificatesInstalled(Dictionary<string, X509Certificate2>? certificates)
    {
        ArgumentNullException.ThrowIfNull(certificates, nameof(certificates));

        if (certificates.IsNullOrEmpty() is false)
        {
            MergeDictionaries(CertificatesInstalled, certificates);
        }

        return this;
    }

    /// <summary>
    /// Merges the given certificates into the failed certificates. The incoming certificates have priority.
    /// </summary>
    /// <param name="certificates">The certificates to add.</param>
    public ReturnResult AddCertificatesFailed(Dictionary<string, X509Certificate2>? certificates)
    {
        ArgumentNullException.ThrowIfNull(certificates, nameof(certificates));

        if (certificates.IsNullOrEmpty() is false)
        {
            MergeDictionaries(CertificatesFailed, certificates);
        }

        return this;
    }

    /// <summary>
    /// Merges the given certificates into the removed certificates. The incoming certificates have priority.
    /// </summary>
    /// <param name="certificates">The certificates to add.</param>
    public ReturnResult AddCertificatesRemoved(Dictionary<string, X509Certificate2>? certificates)
    {
        ArgumentNullException.ThrowIfNull(certificates, nameof(certificates));

        if (certificates.IsNullOrEmpty() is false)
        {
            MergeDictionaries(CertificatesRemoved, certificates);
        }

        return this;
    }

    private static void MergeDictionaries(Dictionary<string, X509Certificate2> current, Dictionary<string, X509Certificate2> adds)
    {
        foreach (var kvp in adds)
        {
            current[kvp.Key] = kvp.Value;
        }
    }
}
