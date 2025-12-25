// <copyright file="PkitaCertificateRequestSubmitter.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Certificates;

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics.Tracing;
using Azure.Core.Diagnostics;
using ES.Build.Certificates.Enums;
using ES.Build.Certificates.Exceptions;
using ES.Build.Certificates.Interfaces;
using ES.Build.Certificates.Operations;
using ES.Build.Signing.Data.Enums;
using Pkita.Gateway.Client;
using Pkita.Gateway.Client.Model;
using Pkita.Gateway.Client.Model.Certificate;
// Aliases for clarity
using CertificateInfo = ES.Build.Signing.Data.DataModels.CertificateInfo;
using PkitaSubmissionGroup = IGrouping<(
    // Group Keys: AlgorithmType, HashAlgorithm, IssuerSubjectName
    Signing.Data.Enums.AlgorithmType AlgorithmType,
    Signing.Data.Enums.HashAlgorithm? HashAlgorithm,
    string IssuerSubjectName),
    // Group Values: PEM CSR and CertificateInfo
    KeyValuePair<string, CertificateInfo>>;

/// <summary>
/// Submits certificate requests to PKITA using the specified gateway client.
/// </summary>
/// <remarks>
/// This class groups certificate requests by algorithm type, hash algorithm, and issuer before
/// submitting them to PKITA. It provides a list of supported certificate authorities for use in submissions.
/// </remarks>
/// <param name="client">The PKITA gateway client used to communicate with the PKITA service. Cannot be null.</param>
public class PkitaCertificateRequestSubmitter(PkitaGatewayClient client) : ICertificateRequestSubmitter
{
    /// <summary>
    /// Gets the list of supported certificate authorities for PKITA submissions.
    /// </summary>
    public List<PkitaCertificateAuthority> CertificateAuthorities { get; } =
    [
        new() { CertificateAuthorityName = "Microsoft Testing PCA 2010", CertificateAuthorityGroupId = "523" },
        new() { CertificateAuthorityName = "Microsoft Testing PCA 2024", CertificateAuthorityGroupId = "5d9010ae-5205-44fd-a7f6-ed8cdfec4165" }
    ];

    private readonly PkitaGatewayClient Client = client;

    // PKITA constants
    private const string PkitaWorkflow = "certificate";
    private const string PkitaTemplateId = "Custom";
    private const string PkitaCertFileType = ".cer";
    private const string PkitaDefaultOwner = "ft_signing@microsoft.com";
    private const string PkitaInitFailureName = "PKITA-Initialization";

    /// <inheritdoc />
    public async Task<List<ICertificateOperationResult>> SubmitCertificateRequestsAsync(
        IDictionary<string, CertificateInfo> certificateRequests,
        string? batchId = null,
        ILogger? logger = null)
    {
        List<ICertificateOperationResult> results = [];

        try
        {
            if (certificateRequests is null || certificateRequests.Count == 0)
            {
                throw new ArgumentException("No signed PKCS#10 requests to submit", nameof(certificateRequests));
            }

            logger?.LogInformation("Creating certificate request batches for PKITA submission");

            // Group certificate infos by algorithm type, hash algorithm, and issuer.
            // All CSRs in a given submission to PKITA must share these properties.
            IEnumerable<PkitaSubmissionGroup> groupedCertInfos = certificateRequests
                .GroupBy(kvp => (
                    kvp.Value.AlgorithmType,
                    kvp.Value.HashAlgorithm,
                    kvp.Value.IssuerSubjectName ?? string.Empty));

            // Setup listeners to capture logs from the ESRP Gateway and other Azure clients
            ConcurrentQueue<string> logQueue = [];
            using AzureEventSourceListener listener = new((eventData, text) =>
            {
                string logText = $"[{eventData?.EventSource?.Name}] {text}";
                logger?.LogInformation(logText);
            }, EventLevel.Verbose);

            // Submit each group sequentially to avoid concurrent submissions
            foreach (PkitaSubmissionGroup group in groupedCertInfos)
            {
                ICertificateOperationResult result = await SubmitPkitaGroupRequestAsync(Client, group, batchId, logger).ConfigureAwait(false);
                results.Add(result);
            }
        }
        catch (Exception e)
        {
            // Wrap initialization errors in a failed result so command-level error handling works correctly
            logger?.LogError(e, "Failed to initialize PKITA submission");
            PkitaCertificateOperationResult failedResult = new(CertificateOperationType.PkitaSubmit, PkitaInitFailureName)
            {
                Success = false,
                Exception = e
            };
            results.Add(failedResult);
        }

        return results;
    }

    /// <summary>
    /// Submits a single group of certificate requests to PKITA.
    /// </summary>
    /// <param name="pkitaClient">The PKITA gateway client.</param>
    /// <param name="group">The grouped certificate infos sharing the same algorithm type, hash algorithm, and issuer.</param>
    /// <param name="batchId">Batch identifier for this submission.</param>
    /// <param name="logger">Optional logger.</param>
    /// <returns>The result of the PKITA submission operation.</returns>
    private async Task<ICertificateOperationResult> SubmitPkitaGroupRequestAsync(
        PkitaGatewayClient pkitaClient,
        PkitaSubmissionGroup group,
        string? batchId = null,
        ILogger? logger = null)
    {
        // Notes on PkitaSubmissionGroup - this is an IGrouping alias with:
        // Group Keys: <AlgorithmType, HashAlgorithm, IssuerSubjectName>
        // Group Values: KVP<string (PEM encoded PKCS#10 request), CertificateInfo (certificate info used to generate the PKCS#10)>
        // See class level usings for type alias details.

        string groupName = $"{group.Key.IssuerSubjectName}-{group.Key.AlgorithmType}-{group.Key.HashAlgorithm}";

        PkitaCertificateOperationResult result = new(CertificateOperationType.PkitaSubmit, groupName)
        {
            Success = false,
            CertificateAuthorityName = group.Key.IssuerSubjectName,
            CertificateAlgorithm = group.Key.AlgorithmType,
            HashAlgorithm = group.Key.HashAlgorithm
        };

        try
        {
            // Build CSR files list for this group
            List<CsrFile> csrFiles = [];
            foreach (KeyValuePair<string, CertificateInfo> kvp in group)
            {
                csrFiles.Add(new CsrFile
                {
                    CsrId = kvp.Value.Name ?? throw new ArgumentException($"{nameof(CertificateInfo.Name)} is required"),
                    Content = kvp.Key
                });
            }

            // Find the matching certificate authority configuration.
            // CertificateInfo.IssuerSubjectName must match an entry in CertificateAuthorities
            // so we can use the corresponding CertificateAuthorityGroupId that PKITA requires.
            PkitaCertificateAuthority? pkitaCertificateAuthority = CertificateAuthorities
                .FirstOrDefault(ca => ca.CertificateAuthorityName == group.Key.IssuerSubjectName) ??
                    // If no matching CA is found, throw an error
                    throw new ArgumentException($"No certificate authority configuration found for issuer: {group.Key.IssuerSubjectName}");

            string correlationId = Guid.NewGuid().ToString();

            logger?.LogInformation(
                $"Creating PKITA request message for Certificate Authority: {pkitaCertificateAuthority.CertificateAuthorityName}{Environment.NewLine}" +
                $"Request CorrelationId: {correlationId}");

            string groupInfo = FormatGroupInfo(group.Key.AlgorithmType, group.Key.HashAlgorithm, group.Key.IssuerSubjectName, batchId);

            // Create a request message for this group
            PkitaCertificateRequestMessage request = new()
            {
                CustomerCorrelationId = correlationId,
                CertificateAuthorityGroupId = pkitaCertificateAuthority.CertificateAuthorityGroupId,
                CertificateTemplateId = PkitaTemplateId,
                CertificateFileType = PkitaCertFileType,
                CsrFiles = csrFiles,
                CertificateOwnerIds = [PkitaDefaultOwner],
                // TODO: What other information would be useful to include in the description?
                Description = $"INTEGRATION TEST: Certificate request group: {groupInfo}"
            };

            // Submit the request to PKITA
            logger?.LogInformation($"Submitting {csrFiles.Count} certificate(s) for {groupInfo}");
            OperationResponse? response = await pkitaClient.PostRequestAsync(PkitaWorkflow, request).ConfigureAwait(false);
            result.PkitaOperationResponse = response;

            // Check the response for success
            if (response is not null &&
                response.StatusLocation is not null &&
                response.OperationId != Guid.Empty)
            {
                logger?.LogInformation(
                    $"Successfully submitted request to PKITA.{Environment.NewLine}" +
                    $"CorrelationId: {correlationId}");

                result.Success = true;
            }
            else
            {
                string errorMsg =
                    $"Failed to submit certificates to PKITA. " +
                    $"CorrelationId: {correlationId}. " +
                    $"OperationId: {response?.OperationId}";

                logger?.LogError(errorMsg);
                result.Exception = new PkitaCertificateSubmissionException(errorMsg);
            }
        }
        catch (Exception e)
        {
            result.Success = false;
            result.Exception = e;
            logger?.LogError(e, $"Exception during PKITA submission for group: {groupName}");
        }

        return result;
    }

    /// <summary>
    /// Formats group information for logging and descriptions.
    /// </summary>
    private static string FormatGroupInfo(AlgorithmType algorithmType, HashAlgorithm? hashAlgorithm, string issuer, string batchId) =>
        $"AlgorithmType={algorithmType}, HashAlgorithm={hashAlgorithm}, Issuer={issuer}, BatchId={batchId}";
}

/// <summary>
/// Represents a certificate authority within the PKITA system, including its name and associated group identifier.
/// </summary>
public class PkitaCertificateAuthority
{
    /// <summary>
    /// Gets or sets the name of the certificate authority that would be specified in the request's certificate info.
    /// </summary>
    public string CertificateAuthorityName { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the PKITA group identifier for the certificate authority.
    /// </summary>
    public string CertificateAuthorityGroupId { get; set; } = string.Empty;
}
