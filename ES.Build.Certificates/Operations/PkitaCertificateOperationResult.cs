// <copyright file="PkitaCertificateOperationResult.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Certificates.Operations;

using System.Text.Json;
using ES.Build.Certificates.Enums;
using ES.Build.Signing.Data.Enums;
using Pkita.Gateway.Client.Model;

/// <summary>
/// Represents the result of a certificate operation.
/// </summary>
/// <remarks>
/// Initializes a new instance of the <see cref="CertificateOperationResult"/> class.
/// </remarks>
/// <param name="operation"></param>
/// <param name="certificateName"></param>
public class PkitaCertificateOperationResult(
    CertificateOperationType operation,
    string certificateName)
        : CertificateOperationResult(operation, certificateName)
{
    /// <summary>
    /// Gets or sets the response returned from the PKITA operation.
    /// </summary>
    public OperationResponse? PkitaOperationResponse { get; set; }

    /// <summary>
    /// Gets or sets the name of the certificate authority requested.
    /// </summary>
    public string? CertificateAuthorityName { get; set; }

    /// <summary>
    /// Gets or sets the algorithm type used for the certificates.
    /// </summary>
    public AlgorithmType? CertificateAlgorithm { get; set; }

    /// <summary>
    /// Gets or sets the certificate hash algorithm to use for cryptographic operations.
    /// </summary>
    public HashAlgorithm? HashAlgorithm { get; set; }

    /// <summary>
    /// Returns a string representation of the object.
    /// </summary>
    /// <param name="verbose"></param>
    /// <returns></returns>
    public override string ToString(bool verbose)
    {
        string str =
            $"Request Group: {CertificateAuthorityName ?? "Unknown"}-{CertificateAlgorithm?.ToString() ?? "Unknown"}-{HashAlgorithm?.ToString() ?? "Unknown"}{Environment.NewLine}" +
            base.ToString(verbose) +
            (verbose && PkitaOperationResponse is not null ? $"{Environment.NewLine}Response: {JsonSerializer.Serialize(PkitaOperationResponse)}" : string.Empty);

        return str;
    }
}