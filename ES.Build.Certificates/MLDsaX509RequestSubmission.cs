// <copyright file="MLDsaX509RequestSubmission.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Certificates;

using ES.Build.Signing.Data.Enums;

/// <summary>
/// Contains all the data needed to submit and merge an RSA certificate request.
/// </summary>
public class MLDsaX509RequestSubmission : CertificateRequestSubmission
{
    /// <inheritdoc/>
    public override CertificateInfo SourceCertInfo { get; }

    /// <inheritdoc/>
    public override CertificateRequest Request { get; }

    /// <inheritdoc/>
    public override AlgorithmType SignatureAlgorithm { get; }

    private MLDsa MLDsaKeySet;
    private bool IsDisposed;

    /// <summary>
    /// Creates a new MLDsaX509RequestSubmission object.
    /// </summary>
    /// <param name="certInfo"></param>
    /// <exception cref="ArgumentNullException"></exception>
    /// <exception cref="ArgumentException"></exception>
#pragma warning disable SYSLIB5006 // Type is for evaluation purposes only and is subject to change or removal in future updates. Suppress this diagnostic to proceed.
    internal MLDsaX509RequestSubmission(CertificateInfo certInfo)
    {
        ArgumentNullException.ThrowIfNull(certInfo);
        ArgumentNullException.ThrowIfNull(certInfo.Subject, nameof(certInfo.Subject));

        if (!CertificateRequestHelper.AlgorithmTypeToMLDsaType
            .TryGetValue(
                certInfo.AlgorithmType,
                out MLDsaAlgorithm? mldsaAlgo))
        {
            throw new ArgumentException($"Algorithm type {certInfo.AlgorithmType} not supported by {nameof(MLDsaX509RequestSubmission)}");
        }

        SourceCertInfo = certInfo;
        SignatureAlgorithm = certInfo.AlgorithmType;
        MLDsaKeySet = MLDsa.GenerateKey(mldsaAlgo);
        Request = new CertificateRequest(certInfo.Subject.ToString(), MLDsaKeySet);
    }
#pragma warning restore SYSLIB5006 // Type is for evaluation purposes only and is subject to change or removal in future updates. Suppress this diagnostic to proceed.

    /// <inheritdoc/>
    public override X509Certificate2 Merge(X509Certificate2 signed)
        => CertificateRequestHelper.Merge(signed, MLDsaKeySet);

    /// <inheritdoc/>
    protected override void Dispose(bool disposing)
    {
        if (!IsDisposed)
        {
            IsDisposed = true;

            if (disposing)
            {
                MLDsaKeySet?.Dispose();
                MLDsaKeySet = null;
            }
        }

        // Call base class implementation.
        base.Dispose(disposing);
    }
}
