// ----------------------------------------------------------------------------------------
// <copyright file="VsixToolWrapper.cs" company="Microsoft">
//      Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

// Ignore Spelling: Vsix

namespace Microsoft.Build.Signing.Razzle
{
    using Microsoft.Build.Signing.Razzle.Properties;
    using Microsoft.Internal.Windows.Tools.Build.Utilities;
    using System;
    using System.Diagnostics;
    using System.Diagnostics.CodeAnalysis;
    using System.Globalization;
    using System.Security.Cryptography.X509Certificates;
    //using System.IO; Use Long versions of Path, Directory, and File

    [SuppressMessage("Microsoft.Design", "CA1040", Justification = "Unique interface names required for Moq.")]
    public interface IVsixToolWrapper : IToolWrapper
    {
        /// <summary>
        /// The path a temporary certificate is written to.
        /// </summary>
        string CertFilePath { get; set; }
    }

    /// <summary>
    /// Wrapper class for operations on VsixSigntool.exe
    /// </summary>
    public class VsixToolWrapper : ToolWrapperBase, IVsixToolWrapper
    {
        private string TempPassword = null;
        private ICertificateFileAndStoreWrapper CertStoreWrapper { get; }

        ///<inheritdoc/>
        public override Action<string> TraceFunction => (string text) => Trace.TraceInformation(SignTool.StripPasswordFromArgumentString(text));

        ///<inheritdoc/>
        public override string ToolName => "VSIXSIGNTOOL";

        ///<inheritdoc/>
        public override string ToolPath => GetFullToolPath(SigningToolsPathProvider.VsixSignToolPath());

        ///<inheritdoc/>
        public string CertFilePath { get; set; }

        public VsixToolWrapper(
            ISigningTelemetry signingTelemetry,
            ISigningToolsPathProvider signingToolsPathProvider,
            ICertificateFileAndStoreWrapper certStoreWrapper)
        : base(signingTelemetry, signingToolsPathProvider) => CertStoreWrapper = certStoreWrapper;

        /// <inheritdoc/>
        public override void Prepare(CertificateInfo certInfo, string thumbprint)
        {
            X509Certificate2 cert = CertStoreWrapper.GetMatchingCert(thumbprint) ??
                throw new CertificateException($"Certificate with thumbprint {thumbprint} was not found in the local certificate store.");
            TempPassword = TestCertificatePasswordProvider.GeneratePasswordString();
            CertFilePath = CertStoreWrapper.WriteCertToRandomTempFolder(cert, TempPassword);
        }

        /// <inheritdoc/>
        public override void Cleanup()
        {
            TempPassword = null;
            if (CertFilePath != null && LongFile.Exists(CertFilePath))
            {
                LongFile.Delete(CertFilePath);
            }
            CertFilePath = null;
        }

        /// <inheritdoc/>
        public override string GenerateTestSignCommandArguments(SignInfo signInfo, bool additionalSignature) =>
            string.Format(CultureInfo.InvariantCulture, "sign /f {0} /p {1} {2}", CertFilePath, TempPassword, signInfo.FileName);
    }
}
