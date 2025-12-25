// ----------------------------------------------------------------------------------------
// <copyright file="RelativePathProviders.cs" company="Microsoft">
//      Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Signing.Razzle
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel.Composition;
    using System.Linq;
    using Microsoft.Build.Signing.Razzle.Properties;
    using Microsoft.Internal.Windows.Tools.Build.Utilities;

    /// <summary>
    /// A class defining a RelativePathProvider
    /// </summary>
    public sealed class RelativePathProvider : PathProviderBase, IRelativePathProvider
    {
        /*
         *
         * Do NOT change the implementation of RelativePath in any way without talking to the code integrity team
         *
         */

        /// <summary>
        /// Gets the root directory for binaries.
        /// </summary>
        /// <value>
        /// The root directory for binaries.
        /// </value>
        public List<string> RootPrefixes { get; }

        /// <summary>
        /// Gets the instrumentation prefixes.
        /// </summary>
        private List<string> InstrumentationPrefixes { get; }

        /// <summary>
        /// Initializes a new instance of the <see cref="RelativePathProvider"/> class.
        /// </summary>
        /// <param name="rootPrefixes">List of root prefixes</param>
        /// <param name="instrumentationPrefixes">List of instrumentation prefixes</param>
        public RelativePathProvider(IEnumerable<string> rootPrefixes, IEnumerable<string> instrumentationPrefixes)
        {
            RootPrefixes = new List<string>();
            foreach (string rootPrefix in rootPrefixes)
            {
                this.RootPrefixes.Add(Environment.ExpandEnvironmentVariables(rootPrefix));
            }

            InstrumentationPrefixes = new List<string>();
            foreach ( string instrumentationPrefix in instrumentationPrefixes)
            {
                this.InstrumentationPrefixes.Add(Environment.ExpandEnvironmentVariables(instrumentationPrefix));
            }
        }

        public string RelativePath(string fileName, bool foldInstrumentationPaths)
        {
            if (fileName == null)
            {
                throw new ArgumentNullException("fileName");
            }

            string trimmedFile = fileName;
            string fullFile = Environment.ExpandEnvironmentVariables(fileName);

            // In the constructor, each entry was trimmed to make sure there were no extra trailing separators, but add
            // in a single separator here to make sure that it really is the root for the path. e.g. S:\foo vs
            // S:\foobar, without the \, S:\foobar would give a false positive match for S:\foo.
            foreach (string rootPrefix in this.RootPrefixes)
            {
                if (fullFile.StartsWith(rootPrefix + LongPath.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                {
                    trimmedFile = fullFile.Substring(rootPrefix.Length).TrimStart(LongPath.DirectorySeparatorChar);
                    break;
                }
            }

            if (foldInstrumentationPaths)
            {
                // Similar to the binary root, add a single separator to ensure it really is the prefix. e.g. so
                // coveragemap\ would not give a false positive match for coverage.
                string prefix = this.InstrumentationPrefixes.SingleOrDefault(instrumentationPrefix =>
                    trimmedFile.StartsWith(instrumentationPrefix + LongPath.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase));
                if (prefix != null)
                {
                    trimmedFile = trimmedFile.Substring(prefix.Length).TrimStart(LongPath.DirectorySeparatorChar);
                }
            }

            return trimmedFile;
        }
    }
}
