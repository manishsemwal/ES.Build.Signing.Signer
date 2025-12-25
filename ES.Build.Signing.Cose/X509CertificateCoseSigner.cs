// <copyright file="X509CertificateCoseSigner.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Cose;

using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using CoseSign1.Abstractions.Interfaces;
using CoseSign1.Certificates.Local;
using ES.Build.Signing.Cose.Abstractions;
using ESRP.Gateway.Client.Abstractions.Interfaces;
using ESRP.Gateway.Client.Certificates;
using Microsoft.Extensions.Logging;

/// <summary>
/// Initializes a COSE signer using an accessible <see cref="X509Certificate2"/>.
/// </summary>
/// <param name="signCertificateProvider">The sign certificate provider.</param>
public class X509CertificateCoseSigner(IClientCertificateProvider signCertificateProvider) : CoseSignerBase
{
    internal override ICoseSigningKeyProvider SigningKeyProvider { get; }
        = new X509Certificate2CoseSigningKeyProvider(signCertificateProvider.GetCurrentCertificate().RawCert);

    /// <summary>
    /// Initializes a COSE signer using an accessible <see cref="X509Certificate2"/>.
    /// </summary>
    /// <param name="signCertificate">An <see cref="X509Certificate2"/> capable of signing.</param>
    /// <param name="logger"></param>
    public X509CertificateCoseSigner(X509Certificate2 signCertificate, ILogger? logger = null)
        : this(new X509Certificate2Provider(signCertificate))
    {
        using var scope = logger?.BeginScope(nameof(X509CertificateCoseSigner));

        if (!signCertificate.HasPrivateKey)
        {
            CryptographicException e = new(
                "The provided certificate does not have a private key to sign with",
                nameof(signCertificate));

            logger?.LogWarning(e, e.ToString());
            throw e;
        }

        logger?.LogInformation($"Creating provider for the following certificate\n" +
            $"Subject: {signCertificate.Subject}\n" +
            $"Thumbprint: {signCertificate.Thumbprint}");
    }
}
