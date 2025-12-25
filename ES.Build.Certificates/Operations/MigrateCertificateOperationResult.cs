// <copyright file="MigrateCertificateOperationResult.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Certificates.Operations;

using Azure;
using ES.Build.Certificates.Enums;

/// <summary>
/// Object representing the result of a certificate migration operation.
/// </summary>
/// <remarks>
/// Initializes a new instance of the <see cref="MigrateCertificateOperationResult"/> class.
/// </remarks>
/// <param name="certificateName"></param>
/// <param name="source"></param>
/// <param name="destination"></param>
/// <param name="response"></param>
public class MigrateCertificateOperationResult(
    string certificateName,
    Uri source,
    Uri destination,
    Response? response = null)
        : KeyVaultCertificateOperationResult(
            CertificateOperationType.Migrate,
            certificateName,
            destination,
            response)
{
    /// <summary>
    /// Gets or sets the source vault for the certificate operation.
    /// </summary>
    Uri SourceVault { get; } = source;

    /// <inheritdoc />
    public override string ToString(bool verbose)
    {
        return $"Source Key Vault: {SourceVault?.OriginalString ?? "Unknown"}{Environment.NewLine}" +
            $"{base.ToString(verbose)}";
    }
}