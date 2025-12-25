// ----------------------------------------------------------------------------------------
// <copyright file="NugetToolWrapper.cs" company="Microsoft">
//      Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Signing.Razzle
{
    using System;
    using System.Diagnostics.CodeAnalysis;
    using System.Text.RegularExpressions;

    [SuppressMessage("Microsoft.Design", "CA1040", Justification = "Unique interface names required for Moq.")]
    public interface INugetToolWrapper : IToolWrapper { }

    /// <summary>
    /// Wrapper class for operations on Nuget.exe
    /// </summary>
    public class NugetToolWrapper : ToolWrapperBase, INugetToolWrapper
    {
        /// <summary>
        /// The name of the tool to test sign with.
        /// </summary>
        public override string ToolName => "NUGET";

        /// <summary>
        /// The full path to the tool.
        /// </summary>
        /// <remarks>This uses UrtRun64 to call nuget.exe because nuget.exe is a 64 bit tool and signer runs under 32-bit UrtRun.</remarks>
        public override string ToolPath
        {
            get
            {
                string urtRun64Path = GetFullToolPath(SigningToolsPathProvider.UrtRunPath64());
                string nugetExePath = SigningToolsPathProvider.NugetExePath();

                // Make sure Urtrun64 is included exactly once in the path.
                return CallFromUrtRun64(urtRun64Path, nugetExePath);
            }
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="NugetToolWrapper"/> class.
        /// </summary>
        /// <param name="signingTelemetry">A signing telemetry writer.</param>
        /// <param name="signingToolsPathProvider">A signin tools path provider.</param>
        public NugetToolWrapper(
            ISigningTelemetry signingTelemetry,
            ISigningToolsPathProvider signingToolsPathProvider) 
            : base(signingTelemetry, signingToolsPathProvider)
        {
        }

        /// <summary>
        /// Generates the command arguments for test signing files.
        /// </summary>
        /// <param name="signInfo">A SignInfo object that points to the file to sign.</param>
        /// <param name="additionalSignature">Not used.</param>
        /// <returns>A string containing the command line arguments.</returns>
        public override string GenerateTestSignCommandArguments(SignInfo signInfo, bool additionalSignature) =>
            $"sign {signInfo.FileName} -CertificateFingerprint {Thumbprint} -NonInteractive -Overwrite";

        /// <summary>
        /// Handles any tool-specific preparatory steps that apply to a given CertificateInfo before generating command arguments for individual files to sign.
        /// </summary>
        /// <param name="certInfo">A CertificateInfo that describes the certificate to sign with. Not used, so can be null.</param>
        /// <param name="thumbprint">The thumbprint of the certificate.</param>
        public override void Prepare(CertificateInfo certInfo, string thumbprint) => 
            Thumbprint = thumbprint ?? throw new ArgumentNullException(nameof(thumbprint));

        /// <summary>
        /// Joins the paths to urtrun64 and nuget.exe. This is made public for unit testing.
        /// </summary>
        /// <param name="urtRun64Path">The path to UrtRun64.cmd</param>
        /// <param name="nugetExePath">The path to Nuget.exe</param>
        /// <returns></returns>
        public static string CallFromUrtRun64(string urtRun64Path, string nugetExePath) =>
            Regex.IsMatch(nugetExePath, "urtrun64", RegexOptions.IgnoreCase) ?
                    nugetExePath :
                    $"{urtRun64Path} 4.latest {nugetExePath}";
    }
}
