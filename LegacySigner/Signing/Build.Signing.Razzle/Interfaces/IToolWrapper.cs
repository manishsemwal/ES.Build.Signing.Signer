// ----------------------------------------------------------------------------------------
// <copyright file="IToolWrapper.cs" company="Microsoft">
//      Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

using System;

namespace Microsoft.Build.Signing.Razzle
{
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
        /// Perform tool-specific preparatory steps that apply to a given CertificateInfo before generating command arguments for individual files to sign.
        /// </summary>
        /// <param name="certInfo">A CertificateInfo that describes the certificate to sign with.</param>
        /// <param name="thumbprint">A string containing the thumbprint of the certificate.</param>
        void Prepare(CertificateInfo certInfo, string thumbprint);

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
    }
}