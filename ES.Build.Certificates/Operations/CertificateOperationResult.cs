// <copyright file="CertificateOperationResult.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Certificates.Operations;

using System;
using ES.Build.Certificates.Enums;
using ES.Build.Certificates.Interfaces;

/// <summary>
/// Represents the result of a certificate operation.
/// </summary>
public class CertificateOperationResult : ICertificateOperationResult
{
    /// <summary>
    /// Initializes a new instance of the <see cref="CertificateOperationResult"/> class.
    /// </summary>
    /// <param name="operation"></param>
    /// <param name="certificateName"></param>
    public CertificateOperationResult(CertificateOperationType operation, string certificateName)
    {
        OperationName = operation;
        CertificateName = certificateName;
    }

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
    public virtual string ToString(bool verbose)
    {
        return Success ?
            ($"✅ Operation '{OperationName}' succeeded for '{CertificateName}'") :
            ($"⚠️ Operation '{OperationName}' failed for '{CertificateName}'" +
                (Exception is not null || verbose ? $"\nException:\n{Exception}" : string.Empty));
    }
}