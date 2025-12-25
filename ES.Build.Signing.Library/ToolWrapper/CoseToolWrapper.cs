// <copyright file="CoseToolWrapper.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

// Ignore Spelling: Cose

namespace ES.Build.Signing.Library;

using System.Diagnostics.CodeAnalysis;

[SuppressMessage("Microsoft.Design", "CA1040", Justification = "Unique interface names required for Moq.")]
public interface ICoseToolWrapper : IToolWrapper {}

/// <summary>
/// Wrapper class for detached signing operations on CoseSignTool.exe
/// </summary>
/// <remarks>
/// Initializes a new instance of the <see cref="CoseToolWrapper"/> class.
/// </remarks>
/// <param name="signingTelemetry">The signing telemetry</param>
public class CoseToolWrapper(ISigningTelemetry signingTelemetry) : ToolWrapperBase(signingTelemetry), ICoseToolWrapper
{
    protected string StoreName { get; set; } = Variables.TestCertificatesStoreName ?? CertStoreNames.My;

    /// <summary>
    /// The name of the tool to test sign with.
    /// </summary>
    public override string ToolName => GenericConstants.CoseToolName;

    /// <summary>
    /// The full path to the tool.
    /// </summary>
    public override string ToolPath => GetFullToolPath(Variables.CoseSignExePath);

    /// <inheritdoc />
    public override bool IsCertStoreError(ProcessHelperResult result) => result.ReturnCode.Equals((int)ErrorCodes.CoseSignStoreCertificateNotFoundError);

    /// <summary>
    /// Generates the command arguments for test signing files.
    /// </summary>
    /// <param name="signInfo">A SignInfo object that points to the file to sign.</param>
    /// <param name="additionalSignature">Not used.</param>
    /// <returns>A string containing the command line arguments.</returns>
    public override string GenerateTestSignCommandArguments(SignInfo signInfo, bool additionalSignature)
    {
        string sigFilePath = Path.ChangeExtension(Path.GetFullPath(signInfo.FileName), "cose");
        return @$"Sign /Payload ""{signInfo.FileName}"" /SignatureFile ""{sigFilePath}"" /Thumbprint {Thumbprint} /StoreName {StoreName} /ContentType application/spdx+json";
    }

    /// <summary>
    /// Handles any tool-specific preparatory steps that apply to a given CertificateInfo before generating command arguments for individual files to sign.
    /// </summary>
    /// <param name="certInfo">A CertificateInfo that describes the certificate to sign with. Not used, so can be null.</param>
    /// <param name="thumbprint">The thumbprint of the certificate.</param>
    public override void Prepare(CertificateInfo? certInfo, string thumbprint, string? storeName)
    {
        Thumbprint = thumbprint ?? throw new ArgumentNullException(nameof(thumbprint));
        StoreName = storeName ?? Variables.TestCertificatesStoreName ?? CertStoreNames.My;
    }
}

[SuppressMessage("Microsoft.Design", "CA1040", Justification = "Unique interface names required for Moq.")]
internal interface ICoseEmbedToolWrapper : IToolWrapper {}

/// <summary>
/// Wrapper class for embed signing operations on CoseSignTool.exe
/// </summary>
internal class CoseEmbedToolWrapper(ISigningTelemetry signingTelemetry) : CoseToolWrapper(signingTelemetry), ICoseEmbedToolWrapper
{
    /// <summary>
    /// Generates the command arguments for test signing files.
    /// </summary>
    /// <param name="signInfo">A SignInfo object that points to the file to sign.</param>
    /// <param name="additionalSignature">Not used.</param>
    /// <returns>A string containing the command line arguments.</returns>
    public override string GenerateTestSignCommandArguments(SignInfo signInfo, bool additionalSignature)
    {
        string sigFilePath = Path.ChangeExtension(Path.GetFullPath(signInfo.FileName), "csm");
        return @$"Sign /Payload ""{signInfo.FileName}"" /SignatureFile ""{sigFilePath}"" /Thumbprint {Thumbprint} /StoreName {StoreName} /EmbedPayload /ContentType application/spdx+json";
    }
}