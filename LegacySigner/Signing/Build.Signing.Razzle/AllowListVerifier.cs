// ----------------------------------------------------------------------------------------
// <copyright file="AllowListVerifier.cs" company="Microsoft">
//      Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Signing.Razzle
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel.Composition;
    using System.Diagnostics;
    using System.Linq;
    using Properties;
    using Microsoft.Extensions.FileSystemGlobbing;
    using Microsoft.Internal.Windows.Tools.Build.Utilities;

    /// <summary>
    /// A class representing an allow list verifier.
    /// </summary>
    public sealed class AllowListVerifier : IAllowListVerifier
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="AllowListVerifier"/> class.
        /// </summary>
        /// <param name="binaryRoot">The root directory for binaries.</param>
        public AllowListVerifier(string binaryRoot)
        {
            this.BinaryRoot = !string.IsNullOrWhiteSpace(binaryRoot) ? Environment.ExpandEnvironmentVariables(binaryRoot).TrimEnd(LongPath.DirectorySeparatorChar) : string.Empty;
            this.InstrumentationPrefixes = Settings.Default.InstrumentationPrefixes.Cast<string>(); // Cast to IEnumerable<string> to enable using LINQ.
        }

        /// <summary>
        /// Gets the root directory for binaries.
        /// </summary>
        /// <value>
        /// The root directory for binaries.
        /// </value>
        public string BinaryRoot { get; }

        /// <summary>
        /// Gets or sets the instrumentation prefixes.
        /// </summary>
        private IEnumerable<string> InstrumentationPrefixes { get; }

        /// <summary>
        /// Verifies the the files match the allow list of the provided certificate.
        /// </summary>
        /// <param name="certificateInfo">The certificate information.</param>
        /// <param name="files">The files.</param>
        /// <param name="testSignedBuild">Indicates if this is a test signed build.</param>
        /// <returns>
        /// True if all the files are valid, false otherwise.
        /// </returns>
        public bool VerifyAllowList(CertificateInfo certificateInfo, IEnumerable<string> files, bool testSignedBuild)
        {
            if (certificateInfo == null)
            {
                throw new ArgumentNullException(nameof(certificateInfo));
            }

            if (files == null)
            {
                throw new ArgumentNullException(nameof(files));
            }

            var localFiles = files.ToList().AsReadOnly();
            if (!localFiles.Any())
            {
                throw new ArgumentException("File list is null or empty.", nameof(files));
            }

            bool allowListValid = true;
            if (certificateInfo.FileAllowList != null && certificateInfo.FileAllowList.Any())
            {
                foreach (string badFile in localFiles.Select(this.TrimBinaryRootAndInstrumentationPrefixes).Where(file => !VerifyFile(certificateInfo.FileAllowList, file)))
                {
                    // As part of enabling allow list validation on all build types we need to log the issues
                    // so the allow lists can be updated.
                    if (testSignedBuild)
                    {
                        Trace.TraceInformation(FormattableString.Invariant($"Signing AllowList exception for TestOnly signing on File '{badFile}' for certificate '{certificateInfo.Description}'."));
                        continue;
                    }
                    else
                    {
                        Trace.TraceError(FormattableString.Invariant($"File '{badFile}' is not in AllowList for certificate '{certificateInfo.Description}' defined in file '{certificateInfo.XMLFilePath}."));
                    }

                    // Need to check if this has already been set this to false, otherwise it will reset every time.
                    if (allowListValid)
                    {
                        allowListValid = false;
                    }
                }
            }

            return allowListValid;
        }

        /// <summary>
        /// Verifies the file.
        /// </summary>
        /// <param name="fileAllowList">The file allow list.</param>
        /// <param name="file">The file.</param>
        /// <returns>True if the file is in the allow list, false otherwise.</returns>
        private static bool VerifyFile(IEnumerable<AllowListFile> fileAllowList, string file)
        {
            Matcher matcher = new Matcher(StringComparison.OrdinalIgnoreCase);
            matcher.AddIncludePatterns(fileAllowList.Select(allowListFile => allowListFile.File).ToArray());

            PatternMatchingResult result = matcher.Match(file);
            return result.HasMatches;
        }

        /// <summary>
        /// Trims the binary root and instrumentation prefixes from the file path.
        /// </summary>
        /// <param name="file">The file path.</param>
        /// <returns>The trimmed file path</returns>
        private string TrimBinaryRootAndInstrumentationPrefixes(string file)
        {
            string trimmedFile = file;
            string fullFile = Environment.ExpandEnvironmentVariables(file);
            bool binaryRootDefined = !string.IsNullOrWhiteSpace(this.BinaryRoot);

            // Check for TEMP case
            string tmp = Environment.GetEnvironmentVariable("TEMP");
            bool isTempRoot = fullFile.StartsWith(tmp + LongPath.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) || (binaryRootDefined && this.BinaryRoot.Equals(tmp, StringComparison.OrdinalIgnoreCase));

            // In the constructor, the binary root was trimmed to make sure there were no extra trailing separators, but add in a single separator here to make sure that
            // it really is the root for the path. e.g. S:\foo vs S:\foobar, without the \, S:\foobar would give a false positive match for S:\foo.
            if (binaryRootDefined && fullFile.StartsWith(this.BinaryRoot + LongPath.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            {
                trimmedFile = fullFile.Substring(this.BinaryRoot.Length).TrimStart(LongPath.DirectorySeparatorChar);
            }
            else if (isTempRoot)
            {
                trimmedFile = fullFile.Substring(tmp.Length).TrimStart(LongPath.DirectorySeparatorChar);
            }

            // Handle TEMP case for working directories generated by OEMResign, which uses %TEMP%\[a random GUID] as it's root, so we have to strip off the GUID as well as the root.
            if (isTempRoot)
            {
                string[] segments = trimmedFile.Split(LongPath.DirectorySeparatorChar);
                if (Guid.TryParse(segments[0], out _))
                {
                    trimmedFile = trimmedFile.Substring(segments[0].Length).TrimStart(LongPath.DirectorySeparatorChar);
                }
            }

            // Similar to the binary root, add a single separator to ensure it really is the prefix. e.g. so coveragemap\ would not give a false positive match for coverage.
            string prefix = this.InstrumentationPrefixes.SingleOrDefault(instrumentationPrefix => trimmedFile.StartsWith(instrumentationPrefix + LongPath.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase));
            if (prefix != null)
            {
                trimmedFile = trimmedFile.Substring(prefix.Length).TrimStart(LongPath.DirectorySeparatorChar);
            }

            return trimmedFile;
        }
    }
}
