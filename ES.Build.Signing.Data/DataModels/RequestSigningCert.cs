// <copyright file="RequestSigningCert.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Data.DataModels;

/// <summary>
/// Represents request signing certificate data defined in an auth file.
/// </summary>
public sealed class RequestSigningCert
{
    /// <summary>
    /// Gets or sets the certificate subject name.
    /// </summary>
    public string? SubjectName { get; set; }

    /// <summary>
    /// Gets or sets the certificate store location.
    /// </summary>
    public string? StoreLocation { get; set; }

    /// <summary>
    /// Gets or sets the certificate store name.
    /// </summary>
    public string? StoreName { get; set; }
}