// <copyright file="CertificateOperationType.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Certificates.Enums;

/// <summary>
/// Represents the operation to perform on a certificate request.
/// </summary>
public enum CertificateOperationType
{
    /// <summary>
    /// Generate a new certificate.
    /// </summary>
    Generate,

    /// <summary>
    /// Merge a certificate.
    /// </summary>
    Merge,

    /// <summary>
    /// Migrate a certificate.
    /// </summary>
    Migrate,

    /// <summary>
    /// Represents a submission to the PKITA system.
    /// </summary>
    PkitaSubmit
}