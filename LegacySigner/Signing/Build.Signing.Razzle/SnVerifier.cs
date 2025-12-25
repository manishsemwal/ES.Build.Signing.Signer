// ----------------------------------------------------------------------------------------
// <copyright file="SnVerifier.cs" company="Microsoft">
//      Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Signing.Razzle
{
    using Microsoft.Internal.Windows.Tools.Build.Utilities;
    using System;

    /// <summary>
    /// A verifier for strong name test signing.
    /// </summary>
    public sealed class SnVerifier : IStrongNameTestVerifier
    {
        private IProcessExecutor ProcessExecutor { get; }
        private ISigningToolsPathProvider SnPathProvider { get; }
        private IUrtRunPathProvider UrtRunPathProvider { get; }

        /// <summary>
        /// Initializes a new instance of the <see cref="SnVerifier"/> class.
        /// </summary>
        public SnVerifier(
            IProcessExecutor processExec,
            ISigningToolsPathProvider snPathProvider,
            IUrtRunPathProvider urtRunPathProvider)
        {
            ProcessExecutor = processExec;
            SnPathProvider = snPathProvider;
            UrtRunPathProvider = urtRunPathProvider;
        }

        /// <summary>
        /// Verifies the file is signed.
        /// </summary>
        /// <param name="file">The file.</param>
        /// <param name="urtVersion">The URT version.</param>
        /// <returns>
        /// True if the file is signed, false otherwise.
        /// </returns>
        public bool VerifyFileSigned(string file, string urtVersion)
        {
            if (string.IsNullOrWhiteSpace(file))
            {
                throw new ArgumentException("Path is null or whitespace.", nameof(file));
            }

            if (!LongFile.Exists(file))
            {
                throw new System.IO.FileNotFoundException("Unable to find file.", file);
            }

            var urtArgs = FormattableString.Invariant($"{urtVersion} {SnPathProvider.SnToolPath(urtVersion)} -vf {file}");

            return ProcessExecutor.Execute(Tracer.TraceInformation, UrtRunPathProvider.UrtRunToolPath(), urtArgs).Succeeded;
        }
    }
}
