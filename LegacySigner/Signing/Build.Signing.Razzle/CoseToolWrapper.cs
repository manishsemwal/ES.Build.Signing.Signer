// ----------------------------------------------------------------------------------------
// <copyright file="CoseToolWrapper.cs" company="Microsoft">
//      Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Signing.Razzle
{
    using Microsoft.Build.Signing.Razzle.Properties;
    using Microsoft.Internal.Windows.Tools.Build.Utilities;
    using System;
    using System.Diagnostics.CodeAnalysis;
    using System.Globalization;

    [SuppressMessage("Microsoft.Design", "CA1040", Justification = "Unique interface names required for Moq.")]
    public interface ICoseToolWrapper : IToolWrapper { }

    /// <summary>
    /// Wrapper class for detached signing operations on CoseSignTool.exe
    /// </summary>
    public class CoseToolWrapper : ToolWrapperBase, ICoseToolWrapper
    {
        /// <summary>
        /// The name of the tool to test sign with.
        /// </summary>
        public override string ToolName => "COSE";

        /// <summary>
        /// The full path to the tool.
        /// </summary>
        public override string ToolPath => GetFullToolPath(SigningToolsPathProvider.CoseSignToolPath());

        public CoseToolWrapper(
            ISigningTelemetry signingTelemetry,
            ISigningToolsPathProvider signingToolsPathProvider)
            : base(signingTelemetry, signingToolsPathProvider) { }

        /// <summary>
        /// Generates the command arguments for test signing files.
        /// </summary>
        /// <param name="signInfo">A SignInfo object that points to the file to sign.</param>
        /// <param name="additionalSignature">Not used.</param>
        /// <returns>A string containing the command line arguments.</returns>
        public override string GenerateTestSignCommandArguments(SignInfo signInfo, bool additionalSignature)
        {
            string sigFilePath = LongPath.ChangeExtension(LongPath.GetFullPath(signInfo.FileName), "cose");
            return String.Format(CultureInfo.InvariantCulture, 
                "Sign /Payload {0} /SignatureFile {1} /Thumbprint {2} /ContentType application/spdx+json", signInfo.FileName, sigFilePath, Thumbprint);
        }

        /// <summary>
        /// Handles any tool-specific preparatory steps that apply to a given CertificateInfo before generating command arguments for individual files to sign.
        /// </summary>
        /// <param name="certInfo">A CertificateInfo that describes the certificate to sign with. Not used, so can be null.</param>
        /// <param name="thumbprint">The thumbprint of the certificate.</param>
        public override void Prepare(CertificateInfo certInfo, string thumbprint)
            => Thumbprint = thumbprint ?? throw new ArgumentNullException(nameof(thumbprint));
    }

    [SuppressMessage("Microsoft.Design", "CA1040", Justification = "Unique interface names required for Moq.")]
    internal interface ICoseEmbedToolWrapper : IToolWrapper { }

    /// <summary>
    /// Wrapper class for embed signing operations on CoseSignTool.exe
    /// </summary>
    internal class CoseEmbedToolWrapper : CoseToolWrapper, ICoseEmbedToolWrapper
    {
        public CoseEmbedToolWrapper(
            ISigningTelemetry signingTelemetry,
            ISigningToolsPathProvider signingToolsPathProvider)
            : base(signingTelemetry, signingToolsPathProvider) { }

        /// <summary>
        /// Generates the command arguments for test signing files.
        /// </summary>
        /// <param name="signInfo">A SignInfo object that points to the file to sign.</param>
        /// <param name="additionalSignature">Not used.</param>
        /// <returns>A string containing the command line arguments.</returns>
        public override string GenerateTestSignCommandArguments(SignInfo signInfo, bool additionalSignature)
        {
            string sigFilePath = LongPath.ChangeExtension(LongPath.GetFullPath(signInfo.FileName), "csm");
            return String.Format(CultureInfo.InvariantCulture,
                "Sign /Payload {0} /SignatureFile {1} /Thumbprint {2} /EmbedPayload /ContentType application/spdx+json", signInfo.FileName, sigFilePath, Thumbprint);
        }
    }
}
