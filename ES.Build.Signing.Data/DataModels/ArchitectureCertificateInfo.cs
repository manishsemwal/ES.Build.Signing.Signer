// <copyright file="ArchitectureCertificateInfo.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Data.DataModels;

/// <summary>
/// Class used to serialize architecture CertificateInfo data
/// </summary>
[SerializableAttribute()]
public sealed class ArchitectureCertificateInfo
{
    /// <summary>
    /// Gets or sets the ArchitectureType
    /// </summary>
    [XmlAttribute()]
    public ArchitectureType ArchitectureType { get; set; }

    /// <summary>
    /// Gets or sets the certificate info collection
    /// </summary>
    [XmlElement("CertificateInfo")]
    public List<string> CertificateInfos { get; set; } = [];
}