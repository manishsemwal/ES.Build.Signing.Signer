// <copyright file="CertificateInfosKeyValuePair.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Data.DataModels;

/// <summary>
/// Class used to serialize certificate infos key value pair data
/// </summary>
[SerializableAttribute()]
public sealed class CertificateInfosKeyValuePair
{
    /// <summary>
    /// Gets or sets the architecture filter
    /// </summary>
    public string? Key { get; set; }

    /// <summary>
    /// Gets or sets the certificate info replace
    /// </summary>
    public CertificateInfosValue? Value { get; set; }
}