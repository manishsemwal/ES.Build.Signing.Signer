// <copyright file="VsixToolWrapper.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

// Ignore Spelling: Vsix

namespace ES.Build.Signing.Library;

/// <summary>
/// Wrapper class for operations on VsixSigntool.exe
/// </summary>
public class VsixToolWrapper(ISigningTelemetry signingTelemetry, ICertificateFileAndStoreWrapper certStoreWrapper) : ToolWrapperBase(signingTelemetry), IVsixToolWrapper
{
    private string? TempPassword = null;
    private ICertificateFileAndStoreWrapper CertStoreWrapper { get; } = certStoreWrapper;

    ///<inheritdoc/>
    public override Action<string> TraceFunction => (string text) => Log.Info(SignTool.StripPasswordFromArgumentString(text));

    ///<inheritdoc/>
    public override string ToolName => "VSIXSIGNTOOL";

    ///<inheritdoc/>
    public override string ToolPath => GetFullToolPath(Variables.VsixSignToolPath);

    ///<inheritdoc/>
    public string? CertFilePath { get; set; }

    /// <summary>
    /// The given thumbprint's matching local certificate is copied into a random temp folder using generated password.
    /// </summary>
    /// <param name="certInfo">Certificate information</param>
    /// <param name="thumbprint">Thumbprint to be matched with local cert store</param>
    /// <exception cref="CertificateException">If there is no certificate matching for the given thumbprint, throws exception of this type.</exception>
    public override void Prepare(CertificateInfo? certInfo, string thumbprint, string? storeName)
    {
        bool usingMy = Variables.TestCertificatesStoreName?.Equals(CertStoreNames.My, StringComparison.OrdinalIgnoreCase) is true;

        X509Certificate2? cert = CertStoreWrapper.GetCertByThumbprint(thumbprint) ??
            (!usingMy ? CertStoreWrapper.GetCertByThumbprint(thumbprint, CertStoreNames.My) : null) ??
            throw new CertificateException($"Certificate with thumbprint {thumbprint} was not found in the local certificate store.");

        TempPassword = TestCertificatePasswordProvider.GeneratePasswordString();
        CertFilePath = CertStoreWrapper.WriteCertToRandomTempFolder(cert, TempPassword);
    }

    /// <summary>
    /// Deletes the certificate file created by Prepare and resets password.
    /// </summary>
    public override void Cleanup()
    {
        TempPassword = null;
        if (CertFilePath is not null && RetryFileHelper.FileExists(CertFilePath))
        {
            RetryFileHelper.DeleteFile(CertFilePath, Log.InfoTelemetry);
        }
        CertFilePath = null;
    }

    /// <inheritdoc/>
    public override string GenerateTestSignCommandArguments(SignInfo signInfo, bool additionalSignature) =>
        $"sign /f \"{CertFilePath}\" /p {TempPassword} \"{signInfo.FileName}\"";
}