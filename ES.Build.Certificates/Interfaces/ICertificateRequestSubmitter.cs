// <copyright file="ICertificateRequestSubmitter.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Certificates.Interfaces;

/// <summary>
/// Interface for submitting certificate requests to a certificate authority provider.
/// </summary>
public interface ICertificateRequestSubmitter
{
    /// <summary>
    /// Submits certificate requests to a certificate authority provider.
    /// </summary>
    /// <param name="certificateRequests">A map of PKCS#10 requests and their corresponding certificate information to submit.</param>
    /// <param name="batchId">Optional batch identifier for tracking submissions.</param>
    /// <param name="logger">Optional logger for diagnostic output.</param>
    /// <returns>A task containing the list of operation results from the certificate authority.</returns>
    public Task<List<ICertificateOperationResult>> SubmitCertificateRequestsAsync(
        IDictionary<string, CertificateInfo> certificateRequests,
        string? batchId = null,
        ILogger? logger = null);
}
