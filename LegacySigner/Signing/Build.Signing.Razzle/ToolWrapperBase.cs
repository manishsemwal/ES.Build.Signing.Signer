// ----------------------------------------------------------------------------------------
// <copyright file="ToolWrapperBase.cs" company="Microsoft">
//      Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

using Microsoft.Internal.Windows.Tools.Build.Utilities;
using System;
//using System.IO; Use Long versions of Path, Directory, and File

namespace Microsoft.Build.Signing.Razzle
{
    public abstract class ToolWrapperBase : IToolWrapper
    {
        protected ISigningTelemetry SigningTelemetry { get; }
        protected ISigningToolsPathProvider SigningToolsPathProvider { get; }

        protected ToolWrapperBase(
            ISigningTelemetry signingTelemetry,
            ISigningToolsPathProvider signingToolsPathProvider)
        {
            SigningTelemetry = signingTelemetry ?? throw new ArgumentNullException(nameof(signingTelemetry));
            SigningToolsPathProvider = signingToolsPathProvider ?? throw new ArgumentNullException(nameof(signingToolsPathProvider));
        }

        /// <summary>
        /// A CertificateInfo that specifies the certificate to sign with.
        /// </summary>
        public CertificateInfo CertInfo { get; set; }

        /// <summary>
        /// A ScenarioHandle that specifies the signing scenario.
        /// </summary>
        public ScenarioHandle Handle { get; set; }

        /// <summary>
        /// The name of the tool to test sign with.
        /// </summary>
        public abstract string ToolName { get; }

        /// <summary>
        /// The full path to the tool.
        /// </summary>
        public abstract string ToolPath { get; }

        /// <summary>
        /// The actual thumbprint of the current certificate, which may differ from what is specified in CertInfo.
        /// </summary>
        public string Thumbprint { get; set; }

        /// <summary>
        /// The trace function to use for informational messages.
        /// </summary>
        public virtual Action<string> TraceFunction => Tracer.TraceInformation;

        /// <summary>
        /// Override in a derived class to add any tool-specific preparatory steps that apply to a given CertificateInfo before generating command arguments for individual files to sign.
        /// </summary>
        /// <param name="certInfo">A CertificateInfo that describes the certificate to sign with.</param>
        /// <param name="thumbprint">A string containing the thumbprint of the certificate.</param>
        public virtual void Prepare(CertificateInfo certInfo, string thumbprint) { }

        /// <summary>
        /// Override in a derived class to clean up any cert-specific files and objects created by the Prepare method.
        /// </summary>
        public virtual void Cleanup() { }

        /// <summary>
        /// Generates the command arguments for test signing files.
        /// </summary>
        /// <param name="signInfo">A SignInfo object that points to the file to sign.</param>
        /// <returns>A string containing the command line arguments.</returns>
        public abstract string GenerateTestSignCommandArguments(SignInfo signInfo, bool additionalSignature);

        /// <summary>
        /// Gets the fully expanded version of a tool path and validates that the tool exists.
        /// </summary>
        /// <param name="toolPath">The path to the tool, which may contain environment variables</param>
        /// <returns>The expanded version of the path</returns>
        /// <exception cref="System.IO.FileNotFoundException">The tool was not found.</exception>
        public static string GetFullToolPath(string toolPath)
        {
            string fullPath = Environment.ExpandEnvironmentVariables(toolPath);

            if (!LongFile.Exists(fullPath))
            {
                throw new System.IO.FileNotFoundException($"A required signing tool could not be found: {fullPath}");
            }
            return fullPath;
        }
    }
}
