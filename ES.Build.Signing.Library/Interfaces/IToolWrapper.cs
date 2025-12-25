// <copyright file="IToolWrapper.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Library;

using ES.Build.Signing.Utilities;

public interface IToolWrapper
{
    /// <summary>
    /// The name of the tool to sign with.
    /// </summary>
    string ToolName { get; }

    /// <summary>
    /// The full path to the tool to use for signing files.
    /// </summary>
    string ToolPath { get; }

    /// <summary>
    /// The trace function to use for informational messages.
    /// </summary>
    Action<string> TraceFunction { get; }

    /// <summary>
    /// The certificate info to read from.
    /// </summary>
    CertificateInfo? CertInfo { get; set; }

    /// <summary>
    /// The thumbprint of the certificate to sign with.
    /// </summary>
    string? Thumbprint { get; set; }

    /// <summary>
    /// Perform tool-specific preparatory steps that apply to a given CertificateInfo before generating command arguments for individual files to sign.
    /// </summary>
    /// <param name="certInfo">A CertificateInfo that describes the certificate to sign with.</param>
    /// <param name="thumbprint">A string containing the thumbprint of the certificate.</param>
    /// <param name="storeName">The name of the certificate store to use.</param>
    void Prepare(CertificateInfo? certInfo, string thumbprint, string? storeName);

    /// <summary>
    /// Clean up any cert-specific files and objects created by the Prepare method.
    /// </summary>
    void Cleanup();

    /// <summary>
    /// Generates the command arguments for test signing files.
    /// </summary>
    /// <param name="signInfo">A SignInfo object that points to the file to sign.</param>
    /// <returns>A string containing the command line arguments.</returns>
    string GenerateTestSignCommandArguments(SignInfo signInfo, bool additionalSignature);

    /// <summary>
    /// Identifies whether signing failed due to a certificate missing from the current Certificate Store.
    /// </summary>
    /// <param name="result">A result object from a signing attempt.</param>
    /// <returns>True is the signing attempt failed due to a certificate not in store; false otherwise.</returns>
    bool IsCertStoreError(ProcessHelperResult result);
}