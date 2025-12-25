// <copyright file="KeyVaultCertificateOperationResult.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Certificates.Operations;

using Azure;
using ES.Build.Certificates.Enums;

/// <summary>
/// Object representing the result of a certificate operation.
/// </summary>
/// <remarks>
/// Initializes a new instance of the <see cref="KeyVaultCertificateOperationResult"/> class.
/// </remarks>
/// <param name="operation"></param>
/// <param name="certificateName"></param>
/// <param name="destination"></param>
/// <param name="response"></param>
public class KeyVaultCertificateOperationResult(
    CertificateOperationType operation,
    string certificateName,
    Uri destination,
    Response? response = null) : CertificateOperationResult(operation, certificateName)
{
    /// <summary>
    /// Gets or sets the destination vault for the certificate operation.
    /// </summary>
    public Uri DestinationVault { get; } = destination;

    /// <summary>
    /// Gets or sets the response from the certificate operation.
    /// </summary>
    public Response? Response { get; set; } = response;

    /// <inheritdoc />
    public override string ToString(bool verbose)
    {
        string str =
            $"Destination Key Vault: {DestinationVault.OriginalString}\n" +
            base.ToString(verbose) +
            (verbose && Response is not null ? $"\nResponse: {Response}" : string.Empty);

        return str;
    }
}