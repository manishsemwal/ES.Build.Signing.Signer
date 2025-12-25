// <copyright file="ECDsaX509RequestSubmission.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Certificates;

using ES.Build.Signing.Data.Enums;

/// <summary>
/// Contains all the data needed to submit and merge an ECDsa certificate request.
/// </summary>
public class ECDsaX509RequestSubmission : CertificateRequestSubmission
{
    /// <inheritdoc/>
    public override CertificateInfo SourceCertInfo { get; }

    /// <inheritdoc/>
    public override CertificateRequest Request { get; }

    /// <inheritdoc/>
    public override AlgorithmType SignatureAlgorithm { get; } = AlgorithmType.Ecc;

    private ECDsa ECDsaKeySet;
    private bool IsDisposed;

    /// <summary>
    /// Creates a new ECDsaX509RequestSubmission object.
    /// </summary>
    /// <param name="certInfo"></param>
    /// <exception cref="ArgumentNullException"></exception>
    /// <exception cref="ArgumentException"></exception>
    internal ECDsaX509RequestSubmission(
        CertificateInfo certInfo)
    {
        ArgumentNullException.ThrowIfNull(certInfo);
        ArgumentNullException.ThrowIfNull(certInfo.Subject, nameof(certInfo.Subject));

        switch (certInfo.AlgorithmType)
        {
            case AlgorithmType.Ecc:
                break;
            default:
                throw new ArgumentException($"Algorithm type {certInfo.AlgorithmType} not supported by {nameof(ECDsaX509RequestSubmission)}");
        }

        SourceCertInfo = certInfo;
        ECDsaKeySet = ECDsa.Create();

        HashAlgorithmName hashAlgorithm = CertificateRequestHelper.AlgorithmTypeNameMap[certInfo.HashAlgorithm.Value];
        Request = new CertificateRequest(certInfo.Subject.ToString(), ECDsaKeySet, hashAlgorithm);
    }

    /// <inheritdoc/>
    public override X509Certificate2 Merge(X509Certificate2 signed)
        => CertificateRequestHelper.Merge(signed, ECDsaKeySet);

    /// <inheritdoc/>
    protected override void Dispose(bool disposing)
    {
        if (!IsDisposed)
        {
            IsDisposed = true;

            if (disposing)
            {
                ECDsaKeySet?.Dispose();
                ECDsaKeySet = null;
            }
        }

        // Call base class implementation.
        base.Dispose(disposing);
    }
}
