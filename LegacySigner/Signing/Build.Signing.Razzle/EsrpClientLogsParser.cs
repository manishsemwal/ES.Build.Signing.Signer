// ----------------------------------------------------------------------------------------
// <copyright file="EsrpClientLogsParser.cs" company="Microsoft">
//      Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Signing.Razzle
{
    using Microsoft.Internal.Windows.Tools.Build.Utilities;
    using Newtonsoft.Json;
    using Newtonsoft.Json.Linq;
    using System;
    using System.Collections.Generic;
    using System.Security.Cryptography.X509Certificates;
    using System.Text;
    using System.Text.RegularExpressions;
    using static System.FormattableString;

    /// <summary>
    /// Parse EsrpClient logs.
    /// </summary>
    internal sealed class EsrpClientLogsParser
    {
        private const string StartOfErrorTextPattern = ":Error:";
        private const string StartOfExceptionTextPattern = "exception is:";
        private const string DatePatternDenotingEndOfErrorText = @"^\d{4}-\d{2}-\d{2}";
        private static Lazy<Regex> EndOfErrorStringLazyRegex { get; } =
            new Lazy<Regex>(() => new Regex(DatePatternDenotingEndOfErrorText, RegexOptions.Compiled));

        /// <summary>
        /// Extract errors from output file.
        /// </summary>
        /// <param name="logFilePath">Output log file path.</param>
        /// <returns>Extracted list of errors and a failure message, if any.</returns>
        internal static (List<string>, string) ExtractErrors(string logFilePath)
        {
            var parseFailedMessage = string.Empty;
            StringBuilder textExtract = null;
            var errors = new List<string>();

            try
            {
                foreach (string line in LongFile.ReadLines(logFilePath))
                {
                    if (textExtract != null)
                    {
                        if (EndOfErrorStringLazyRegex.Value.IsMatch(line))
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
                if (textExtract != null)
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
        /// Extract error responses from response log.
        /// </summary>
        /// <param name="responseLogPath">Response log file path.</param>
        /// <returns>List of responses with error and a failure message, if any.</returns>
        internal static (List<string>, string) ExtractFailedResponsesFromJson(string responseLogPath)
        {
            var parseFailedMessage = string.Empty;
            var failedResponses = new List<string>();

            try
            {
                string text = LongFile.ReadAllText(responseLogPath);
                if (string.IsNullOrEmpty(text))
                {
                    parseFailedMessage = $"No response info available in {responseLogPath}";
                    return (failedResponses, parseFailedMessage);
                }

                JObject responsesData = JObject.Parse(text);
                JToken responses = responsesData["submissionResponses"];
                foreach (JToken response in responses)
                {
                    JToken errorInfo = response["errorInfo"];
                    if (errorInfo.Type != JTokenType.Null)
                    {
                        // Pass "Formatting.None" to avoid newlines.
                        failedResponses.Add(response.ToString(Formatting.None));
                    }
                }
            }
            catch (Exception ex)
            {
                parseFailedMessage = $"Failed to parse responses from {responseLogPath}. Exception: {ex.Message}";
            }

            return (failedResponses, parseFailedMessage);
        }

        /// <summary>
        /// Extract data from Auth JSON file.
        /// </summary>
        /// <param name="authJsonString">JSON formatted text from auth file.</param>
        /// <param name="_certificateFileAndStoreWrapper">Type to work with certificate files and stores.</param>
        /// <returns>Deserialized auth model from JSON formatted text and a failure message, if any.</returns>
        internal static (EsrpClientAuthModel, string) ExtractDataFromAuthJson(
            string authJsonString,
            ICertificateFileAndStoreWrapper _certificateFileAndStoreWrapper)
        {
            if (string.IsNullOrWhiteSpace(authJsonString))
            {
                return (null, "Data extract failed. Empty JSON text.");
            }

            var failMessage = string.Empty;
            EsrpClientAuthModel authDataModel = null;
            try
            {
                authDataModel = JsonConvert.DeserializeObject<EsrpClientAuthModel>(authJsonString);
                if (authDataModel != null)
                {
                    AuthCert authCert = authDataModel.AuthCert;
                    if (authCert != null)
                    {
                        var location = (StoreLocation)Enum.Parse(typeof(StoreLocation), authCert.StoreLocation);
                        IEnumerable<X509Certificate2> authCertChain = _certificateFileAndStoreWrapper.GetCertificateChain(
                                authCert.SubjectName, authCert.StoreName, location);
                        authDataModel.CertsChain.Add(CertType.AuthCert, authCertChain);
                    }

                    RequestSigningCert reqSignCert = authDataModel.RequestSigningCert;
                    if (reqSignCert != null)
                    {
                        var location = (StoreLocation)Enum.Parse(typeof(StoreLocation), reqSignCert.StoreLocation);
                        IEnumerable<X509Certificate2> requestSigningCertChain = _certificateFileAndStoreWrapper.GetCertificateChain(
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
                failMessage = Invariant($"Data extract failed. Exception: {ex}");
            }

            return (authDataModel, failMessage);
        }

        private static StringBuilder ProcessLine(string line)
        {
            if (line.Contains(StartOfErrorTextPattern) || line.Contains(StartOfExceptionTextPattern))
            {
                return new StringBuilder(line);
            }

            return null;
        }
    }
}
