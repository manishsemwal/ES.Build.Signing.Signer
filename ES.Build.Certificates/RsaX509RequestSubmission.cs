// <copyright file="RsaX509RequestSubmission.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Certificates;

using ES.Build.Signing.Data.Enums;

/// <summary>
/// Contains all the data needed to submit and merge an RSA certificate request.
/// </summary>
public class RsaX509RequestSubmission : CertificateRequestSubmission
{
    /// <inheritdoc/>
    public override CertificateInfo SourceCertInfo { get; }

    /// <inheritdoc/>
    public override CertificateRequest Request { get; }

    /// <inheritdoc/>
    public override AlgorithmType SignatureAlgorithm { get; } = AlgorithmType.RSA;

    private RSA RsaKeySet;
    private bool IsDisposed;

    //private readonly MLDsa? MLDsaKeySet;

    /// <summary>
    /// Creates a new RsaX509RequestSubmission object.
    /// </summary>
    /// <param name="certInfo"></param>
    /// <exception cref="ArgumentNullException"></exception>
    /// <exception cref="ArgumentException"></exception>
    internal RsaX509RequestSubmission(
        CertificateInfo certInfo)
    {
        ArgumentNullException.ThrowIfNull(certInfo);
        ArgumentNullException.ThrowIfNull(certInfo.Subject, nameof(certInfo.Subject));

#pragma warning disable CS0618 // Type or member is obsolete
        switch (certInfo.AlgorithmType)
        {
            case AlgorithmType.Sha1:
            case AlgorithmType.Sha2:
            case AlgorithmType.Sha1And2:
            case AlgorithmType.Sha384:
            case AlgorithmType.RSA:
                break;
            default:
                throw new ArgumentException($"Algorithm type {certInfo.AlgorithmType} not supported by {nameof(RsaX509RequestSubmission)}");
        }
#pragma warning restore CS0618 // Type or member is obsolete

        RsaKeySet = RSA.Create(certInfo.KeyLength == 0 ? CertificateRequestHelper.DefaultRsaKeyLength : certInfo.KeyLength);
        SourceCertInfo = certInfo;

        HashAlgorithmName hashAlgorithm = CertificateRequestHelper.AlgorithmTypeNameMap[certInfo.HashAlgorithm.Value];
        Request = new CertificateRequest(certInfo.Subject.ToString(), RsaKeySet, hashAlgorithm, RSASignaturePadding.Pkcs1);
    }

    /// <inheritdoc/>
    public override X509Certificate2 Merge(X509Certificate2 signed)
        => CertificateRequestHelper.Merge(signed, RsaKeySet);

    /// <inheritdoc/>
    protected override void Dispose(bool disposing)
    {
        if (!IsDisposed)
        {
            IsDisposed = true;

            if (disposing)
            {
                RsaKeySet?.Dispose();
                RsaKeySet = null;
            }
        }

        // Call base class implementation.
        base.Dispose(disposing);
    }
}
