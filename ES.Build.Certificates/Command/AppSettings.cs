// <copyright file="AppSettings.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

// Ignore Spelling: App Auth Akv Pkita

namespace ES.Build.Certificates.Command;

using Azure.Core;
using ES.Build.Certificates.Configuration.Esrp;
using Microsoft.Internal.Windows.Tools.Auth.Implementations.Configurations;

internal class AppSettings
{
    public KeyVaultRetry AkvRetry { get; set; } = new();
    public PipelineIdentityAuthChainConfiguration? Auth { get; set; }
    public PkitaSettings? PkitaConfiguration { get; set; }

    public class KeyVaultRetry
    {
        // Set default retry based on official throttling guidance:
        // https://learn.microsoft.com/en-us/azure/key-vault/general/overview-throttling#how-to-throttle-your-app-in-response-to-service-limits
        public TimeSpan Delay { get; set; } = TimeSpan.FromSeconds(2);
        public TimeSpan MaxDelay { get; set; } = TimeSpan.FromSeconds(16);
        public int MaxRetries { get; set; } = 5;
        public RetryMode Mode { get; set; } = RetryMode.Exponential;
    }

    public class PkitaSettings
    {
        public PipelineIdentityAuthChainConfiguration PkitaClientAuth { get; set; }
        public PipelineIdentityAuthChainConfiguration PkitaAkvAuth { get; set; }
        public EsrpGatewayAuthInfo? EsrpConfig { get; set; }
        public List<PkitaCertificateAuthority> CertificateAuthorities { get; set; } =
        [
            new() { CertificateAuthorityName = "Microsoft Testing PCA 2010", CertificateAuthorityGroupId = "523" },
            new() { CertificateAuthorityName = "Microsoft Testing PCA 2024", CertificateAuthorityGroupId = "5d9010ae-5205-44fd-a7f6-ed8cdfec4165" }
        ];
    }
}
