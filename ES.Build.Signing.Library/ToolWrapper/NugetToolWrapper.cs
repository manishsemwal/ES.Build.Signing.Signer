// <copyright file="NugetToolWrapper.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

// Ignore Spelling: Nuget

namespace ES.Build.Signing.Library;

using System;
using System.Diagnostics.CodeAnalysis;

[SuppressMessage("Microsoft.Design", "CA1040", Justification = "Unique interface names required for Moq.")]
public interface INugetToolWrapper : IToolWrapper { }

/// <summary>
/// Wrapper class for operations on Nuget.exe
/// </summary>
public class NugetToolWrapper(ISigningTelemetry signingTelemetry, ICertificateFileAndStoreWrapper certStoreWrapper) : ToolWrapperBase(signingTelemetry), INugetToolWrapper
{
    private ICertificateFileAndStoreWrapper CertStoreWrapper { get; } = certStoreWrapper;

    /// <summary>
    /// The name of the tool to test sign with.
    /// </summary>
    public override string ToolName => "NUGET";

    /// <summary>
    /// The full path to the tool.
    /// </summary>
    public override string ToolPath => GetFullToolPath(Variables.NuGetExePath);

    /// <summary>
    /// Generates the command arguments for test signing files.
    /// </summary>
    /// <param name="signInfo">A SignInfo object that points to the file to sign.</param>
    /// <param name="additionalSignature">Not used.</param>
    /// <returns>A string containing the command line arguments.</returns>
    public override string GenerateTestSignCommandArguments(SignInfo signInfo, bool additionalSignature)
    {
        // TODO eventually: If and when NuGet.exe adds support for custom cert stores, we should update this.
        return $"sign \"{signInfo.FileName}\" -CertificateFingerprint {Thumbprint} -CertificateStoreName {CertStoreNames.My} -NonInteractive -Overwrite";
    }

    /// <summary>
    /// Handles any tool-specific preparatory steps that apply to a given CertificateInfo before generating command arguments for individual files to sign.
    /// </summary>
    /// <param name="certInfo">A CertificateInfo that describes the certificate to sign with. Not used, so can be null.</param>
    /// <param name="thumbprint">The thumbprint of the certificate.</param>
    public override void Prepare(CertificateInfo? certInfo, string thumbprint, string? storeName)
    {
        Thumbprint = thumbprint ?? throw new ArgumentNullException(nameof(thumbprint));

        // We have to copy the certificate to the "My" store before signing because Nuget.exe doesn't support custom cert stores.
        storeName ??= Variables.TestCertificatesStoreName ?? CertStoreNames.Test;
        CertStoreWrapper.CopyCertificateToAlternateStore(thumbprint, storeName, CertStoreNames.My);
    }
}
