// <copyright file="ICertificateRequestSubmission.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Certificates;

using ES.Build.Signing.Data.Enums;
using Microsoft.Extensions.Logging;

/// <summary>
/// Contains all the data needed to submit and merge a certificate request.
/// </summary>
public interface ICertificateRequestSubmission : IDisposable
{
    /// <summary>
    /// The CertificateInfo object used to create the request.
    /// </summary>
    public CertificateInfo SourceCertInfo { get; }

    /// <summary>
    /// The original CertificateRequest object.
    /// </summary>
    public CertificateRequest Request { get; }

    /// <summary>
    /// Gets the algorithm type used for generating digital signatures.
    /// </summary>
    public AlgorithmType SignatureAlgorithm { get; }

    /// <summary>
    /// Merges the signed public key with the private key to create a certificate.
    /// </summary>
    /// <param name="signedCert">A public certificate that has been signed by a CA</param>
    /// <returns>A new X509Certificate2 object representing the certificate that was passed in, including its private key</returns>
    /// <exception cref="ArgumentNullException">Can be thrown when signed public key is null</exception>
    /// <exception cref="CryptographicException">Can be thrown on failure to retrieve private key</exception>
    public X509Certificate2 Merge(X509Certificate2 signedCert);
}
