// <copyright file="EsrpGatewayAuthInfo.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

// Ignore Spelling: Auth Aad Esrp

namespace ES.Build.Certificates.Configuration.Esrp;

using System.Text.Json;
using MS.Ess.EsrpClient.Contracts.ExeShell.V1;

/// <summary>
/// Configuration for extended ESRP authentication.
/// </summary>
public class EsrpGatewayAuthInfo : AuthInfo
{
    /// <summary>
    /// Additional method of specifying the Azure tenant (e.g. MSFT, PME, AME, ...).
    /// </summary>
    public string? AadTenant { get; set; }

    /// <summary>
    /// Information to obtain an ESRP Auth Certificate.
    /// </summary>
    public new CertificateSourceInfo? AuthCert { get; set; }

    /// <summary>
    /// Information to obtain an ESRP request signing Certificate.
    /// </summary>
    public new CertificateSourceInfo? RequestSigningCert { get; set; }

    /// <inheritdoc/>
    public override string ToString()
    {
        return JsonSerializer.Serialize(this, new JsonSerializerOptions
        {
            WriteIndented = true
        });
    }
}
