// <copyright file="CertificateSourceInfo.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Certificates.Configuration;

using System.Text.Json;
using MS.Ess.EsrpClient.Contracts.ExeShell.V1;

/// <summary>
/// Information needed to locate a certificate.
/// </summary>
public class CertificateSourceInfo : CertInfo
{
    /// <summary>
    /// URI of the Key Vault containing the certificate.
    /// </summary>
    public string? KeyVaultUri { get; set; }

    /// <summary>
    /// Returns a formatted JSON string of the object.
    /// </summary>
    /// <returns></returns>
    public override string ToString()
    {
        return JsonSerializer.Serialize(this, new JsonSerializerOptions
        {
            WriteIndented = true
        });
    }
}
