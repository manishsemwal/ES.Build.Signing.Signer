// ----------------------------------------------------------------------------------------
// <copyright file="SignToolWrapper.cs" company="Microsoft">
//      Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

using Microsoft.Build.Signing.Razzle.Properties;
using Microsoft.Internal.Windows.Tools.Build.Utilities;
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Security.Cryptography.X509Certificates;
using System.Security.Cryptography;
//using System.IO; Use Long versions of Path, Directory, and File

namespace Microsoft.Build.Signing.Razzle
{
    [SuppressMessage("Microsoft.Design", "CA1040", Justification = "Unique interface names required for Moq.")]
    public interface ISignToolWrapper : IToolWrapper { }

    /// <summary>
    /// Wrapper class for operations on Signtool.exe
    /// </summary>
    public class SignToolWrapper : ToolWrapperBase, ISignToolWrapper
    {
        /// <summary>
        /// Format string for the SignTool.exe command arguments.
        /// </summary>
        private const string SignToolCommandBase = "sign /v /debug";
        private const string SignToolAddSignatureArgument = @"/as";
        private const string EkuLookup = "signing.policy.testcert.ekulookup";

        public override string ToolName => "SIGNTOOL";
        public override string ToolPath => GetFullToolPath(SigningToolsPathProvider.SignToolPath());

        public SignToolWrapper(
            ScenarioHandle handle, 
            ISigningTelemetry signingTelemetry,
            ISigningToolsPathProvider signingToolsPathProvider)
            : base(signingTelemetry, signingToolsPathProvider)
            => Handle = handle ?? throw new ArgumentNullException(nameof(handle));

        /// <summary>
        /// Handles any tool-specific preparatory steps that apply to a given CertificateInfo before generating command arguments for individual files to sign.
        /// </summary>
        /// <param name="certInfo">A CertificateInfo that describes the certificate to sign with.</param>
        /// <param name="thumbprint">The thumbprint of the certificate.</param>
        public override void Prepare(CertificateInfo certInfo, string thumbprint)
        {
            CertInfo = certInfo ?? throw new ArgumentNullException(nameof(certInfo));
            Thumbprint = thumbprint ?? throw new ArgumentNullException(nameof(thumbprint));
        }

        /// <summary>
        /// Cleans up any cert-specific files and objects created by the Prepare method.
        /// </summary>
        public override void Cleanup() => CertInfo = null;

        /// <summary>
        /// Generates command arguments for Signtool.exe
        /// </summary>
        /// <param name="signInfo">A SignInfo object that points to the file to sign.</param>
        /// <param name="additionalSignature">True if this is an additional signature on a signed file.</param>
        /// <returns>The generated command arguments.</returns>
        [SuppressMessage("Microsoft.Globalization", "CA1305", Justification = "Internal tool does not need to switch cultures.")]
        public override string GenerateTestSignCommandArguments(SignInfo signInfo, bool additionalSignature)
        {
            _ = CertInfo ?? throw new SignerException(
                $"You must call the {nameof(IToolWrapper.Prepare)} method with current CertificateInfo and Thumbprint " +
                $"before generating test sign command arguments for individual files.");

            Scenario scenario = Handle.Scenario;
            List<string> args = new List<string> { SignToolCommandBase };
            string binaryFileIdHash = signInfo.BinaryIdHash;
            string file = signInfo.FileName;
            string fullPath = string.IsNullOrEmpty(file) ? string.Empty : LongPath.ToLongPath(file);


            string hash = Utilities.HasIxPackageExtension(file) ?
                Utilities.TryGetIxPackageHash(file, out HashAlgorithmName? appxHashName) ?
                    appxHashName.Value.ToString() : // successfully extracted the appx hash method, so use that
                    HashAlgorithmName.SHA256.ToString() : // if can't determine appx hash, default to sha256
                "certHash"; // if not an appx, use the cert algorithm

            string nextArg =
                CertInfo.TestCertificateDetails.GenerateP7 ?
                    $"/p7 {LongPath.GetDirectoryName(fullPath)} /p7co {CertInfo.TestCertificateDetails.P7co}"
                : scenario.Hash == HashType.File ? "/nph"
                : scenario.Hash == HashType.Page ? "/ph"
                : null;

            AppendIf(args, nextArg != null, nextArg);

            if (scenario.SignedAttributes != null)
            {
                foreach (string attribute in scenario.SignedAttributes)
                {
                    args.Add($"/sa {attribute}");
                }
            }
            AppendIf(args, additionalSignature, SignToolAddSignatureArgument);

            // Add thumbprint, hash algorithm, and certificate store
            args.Add($"/a /sha1 {Thumbprint} /fd {hash} /s my");
            AppendIf(args, !string.IsNullOrEmpty(binaryFileIdHash), $"/sa 1.3.6.1.4.1.311.10.3.28 {binaryFileIdHash}");
            AppendIf(args, Handle.SkipMarkerChecks, "/rmc");
            AppendIf(args, !string.IsNullOrEmpty(file), $"\"{fullPath}\"");

            return string.Join(" ", args);
        }

        private static void AppendIf(IList<string> args, bool condition, string content)
        {
            if (condition)
            {
                args.Add(content);
            }
        }
    }
}
