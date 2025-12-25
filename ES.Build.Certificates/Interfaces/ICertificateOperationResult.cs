// <copyright file="ICertificateOperationResult.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Certificates.Interfaces;

using ES.Build.Certificates.Enums;

/// <summary>
/// Represents the result of a certificate operation.
/// </summary>
public interface ICertificateOperationResult
{
    /// <summary>
    /// Exception that occurred during the operation.
    /// </summary>
    public Exception? Exception { get; set; }

    /// <summary>
    /// Name of the certificate.
    /// </summary>
    public string CertificateName { get; set; }

    /// <summary>
    /// Operation that was performed.
    /// </summary>
    public CertificateOperationType OperationName { get; set; }

    /// <summary>
    /// Indicates whether the operation was successful.
    /// </summary>
    public bool Success { get; set; }

    /// <summary>
    /// Returns a string representation of the object.
    /// </summary>
    /// <param name="verbose"></param>
    /// <returns></returns>
    public string ToString(bool verbose);
}