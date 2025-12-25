// <copyright file="EsrpClientLogsParser.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Library;

using System.Text;
using ES.Build.Signing.Utilities;
using MS.Ess.EsrpClient.Contracts.ExeShell.V1;
using MS.Ess.EsrpClient.Contracts.Sign.V1;
using Newtonsoft.Json;

/// <summary>
/// Contains the static methods to parse EsrpClient logs.
/// </summary>
internal static class EsrpClientLogsParser
{
    /// <summary>
    /// Gets the ESRPResponses collection from json string. This is used to flatten the ESRP response data
    /// so that every individual [FileStatusDetail] becomes a separate [ESRPResponse] and is easier to pass to telemetry.
    /// </summary>
    /// <param name="json">The json string</param>
    /// <returns>The ESRPResponse collection</returns>
    internal static List<ESRPResponse> GetResponses(string json)
    {
        ArgumentNullException.ThrowIfNull(json);

        List<ESRPResponse> result = [];

        SignBatchCompletionResponse? esrpSignBatchResponse = null;
        try
        {
            esrpSignBatchResponse = JsonConvert.DeserializeObject<SignBatchCompletionResponse>(json);
        }
        catch (JsonSerializationException e)
        {
            Log.Exception(
                ErrorCodes.DeserializeError,
                e,
                kvp: [new KVP(nameof(json), json)]);
        }

        if (esrpSignBatchResponse is null)
        {
            Log.Error(
                ErrorCodes.DeserializeError,
                $"Unable to deserialize ESRPResponse",
                kvp: [new KVP(nameof(json), json)]);

            return result;
        }

        foreach (SignStatusResponse submissionResponse in esrpSignBatchResponse.SubmissionResponses)
        {
            ESRPResponse esrpResponse = new()
            {
                SessionGuid = esrpSignBatchResponse.EsrpClientSessionGuid.ToString()
            };

            if (submissionResponse.FileStatusDetail is not null)
            {
                foreach (FileStatusDetail fileStatus in submissionResponse.FileStatusDetail)
                {
                    esrpResponse.FileHash = $"{fileStatus.SourceHash}";
                    esrpResponse.FileSizeInBytes = $"{fileStatus.DestinationFileSizeInBytes}";
                    esrpResponse.File = $"{fileStatus.SourceLocation}";

                    if (submissionResponse is not null)
                    {
                        esrpResponse.OperationId = $"{submissionResponse.OperationId}";
                        esrpResponse.StatusCode = $"{submissionResponse.StatusCode}";

                        if (submissionResponse.ErrorInfo is not null)
                        {
                            esrpResponse.ErrorCode = $"{submissionResponse.ErrorInfo.Code}";
                            foreach (KVP errorDetails in submissionResponse.ErrorInfo.Details)
                            {
                                esrpResponse.Errors.Add(new KVP($"{nameof(ESRPResponse)}_{errorDetails.Key}", $"{errorDetails.Value}"));
                            }
                        }
                    }
                }
            }

            result.Add(esrpResponse);
        }

        return result;
    }

    /// <summary>
    /// Extract errors from output file.
    /// </summary>
    /// <param name="logFilePath">Output log file path.</param>
    /// <returns>Extracted list of errors and a failure message, if any.</returns>
    internal static (List<string>, string) ExtractErrors(string logFilePath)
    {
        string parseFailedMessage = string.Empty;
        StringBuilder? textExtract = null;
        List<string> errors = [];

        try
        {
            foreach (string line in RetryFileHelper.ReadLines(logFilePath, Log.InfoTelemetry))
            {
                if (textExtract is not null)
                {
                    if (RegexGenerators.ErrorEndDateMatcher().IsMatch(line))
                    {
                        errors.Add(textExtract.ToString());

                        // Its possible that the line which is end of one error block contains the pattern
                        // for start of another error block. Hence continue processing the same line.
                        textExtract = ProcessLine(line);
                    }
                    else
                    {
                        textExtract.Append(line);
                    }
                }
                else
                {
                    textExtract = ProcessLine(line);
                }
            }

            // When the error extraction is started but no line matches the end of error pattern,
            // add everything that's extracted so far.
            if (textExtract is not null)
            {
                errors.Add(textExtract.ToString());
            }
        }
        catch (Exception ex)
        {
            parseFailedMessage = $"Failed to parse errors from {logFilePath}. Exception: {ex.Message}";
        }

        return (errors, parseFailedMessage);
    }

    /// <summary>
    /// Extract data from Auth JSON file.
    /// </summary>
    /// <param name="authJsonString">JSON formatted text from auth file.</param>
    /// <param name="_certificateFileAndStoreWrapper">Type to work with certificate files and stores.</param>
    /// <returns>Deserialized auth model from JSON formatted text and a failure message, if any.</returns>
    internal static (EsrpClientAuthModel?, string) ExtractDataFromAuthJson(
        string authJsonString,
        ICertificateFileAndStoreWrapper _certificateFileAndStoreWrapper)
    {
        if (string.IsNullOrWhiteSpace(authJsonString))
        {
            return (null, "Data extract failed. Empty JSON text.");
        }

        string failMessage = string.Empty;
        EsrpClientAuthModel? authDataModel = null;
        try
        {
            authDataModel = JsonConvert.DeserializeObject<EsrpClientAuthModel>(authJsonString);
            if (authDataModel is not null)
            {
                CertInfo? authCert = authDataModel.AuthCert;
                if (authCert is not null)
                {
                    StoreLocation location = (StoreLocation)Enum.Parse(typeof(StoreLocation), authCert.StoreLocation);
                    List<X509Certificate2> authCertChain = _certificateFileAndStoreWrapper.GetCertificateChain(
                            authCert.SubjectName, authCert.StoreName, location);
                    authDataModel.CertsChain.Add(CertType.AuthCert, authCertChain);
                }

                RequestSigningCert? reqSignCert = authDataModel.RequestSigningCert;
                if (reqSignCert is not null)
                {
                    if (reqSignCert.StoreLocation is null)
                    {
                        throw new SignerException($"Cannot {nameof(ExtractDataFromAuthJson)}, {nameof(reqSignCert.StoreLocation)} is null in request signing cert.");
                    }
                    if (reqSignCert.SubjectName is null)
                    {
                        throw new SignerException($"Cannot {nameof(ExtractDataFromAuthJson)}, {nameof(reqSignCert.SubjectName)} is null in request signing cert.");
                    }
                    if (reqSignCert.StoreName is null)
                    {
                        throw new SignerException($"Cannot {nameof(ExtractDataFromAuthJson)}, {nameof(reqSignCert.StoreName)} is null in request signing cert.");
                    }
                    StoreLocation location = (StoreLocation)Enum.Parse(typeof(StoreLocation), reqSignCert.StoreLocation);
                    List<X509Certificate2> requestSigningCertChain = _certificateFileAndStoreWrapper.GetCertificateChain(
                            reqSignCert.SubjectName, reqSignCert.StoreName, location);
                    authDataModel.CertsChain.Add(CertType.RequestSigningCert, requestSigningCertChain);
                }
            }
            else
            {
                failMessage = "Data extract failed. Obtained null on json deserialization.";
            }
        }
        catch (Exception ex)
        {
            failMessage = $"Data extract failed. Exception: {ex}";
        }

        return (authDataModel, failMessage);
    }

    private static StringBuilder? ProcessLine(string line) =>
        line.ContainsIgnoreCase(":Error:") || line.ContainsIgnoreCase("exception is:") ? new StringBuilder(line) : null;
}