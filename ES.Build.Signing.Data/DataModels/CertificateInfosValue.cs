// <copyright file="CertificateInfosValue.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Data.DataModels;

/// <summary>
/// Class used to serialize values for certificate infos
/// </summary>
[SerializableAttribute()]
public sealed class CertificateInfosValue
{
    /// <summary>
    /// Gets or sets the certificate info name
    /// </summary>
    public string? @string { get; set; }
}