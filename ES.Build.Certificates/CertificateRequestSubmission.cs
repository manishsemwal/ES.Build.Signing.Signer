// <copyright file="CertificateRequestSubmission.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Certificates;

using ES.Build.Signing.Data.Enums;
using Microsoft.Extensions.Logging;

/// <summary>
/// Contains all the data needed to submit and merge a certificate request.
/// </summary>
public abstract class CertificateRequestSubmission : ICertificateRequestSubmission
{
    /// <inheritdoc/>
    public abstract CertificateInfo SourceCertInfo { get; }

    /// <inheritdoc/>
    public abstract CertificateRequest Request { get; }

    /// <inheritdoc/>
    public abstract AlgorithmType SignatureAlgorithm { get; }

    // Detect redundant Dispose() calls.
    private bool IsDisposed;

    /// <inheritdoc/>
    public abstract X509Certificate2 Merge(X509Certificate2 signedCert);

    /// <summary>
    /// Performs application-defined tasks associated with freeing, releasing, or resetting unmanaged resources.
    /// </summary>
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// Performs application-defined tasks associated with freeing, releasing, or resetting unmanaged resources.
    /// https://learn.microsoft.com/en-us/dotnet/standard/garbage-collection/implementing-dispose
    /// </summary>
    /// <param name="disposing"></param>
    protected virtual void Dispose(bool disposing)
    {
        if (!IsDisposed)
        {
            IsDisposed = true;

            if (disposing)
            {
                // Dispose managed state.
            }
        }
    }
}
