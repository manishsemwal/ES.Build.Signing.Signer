// ---------------------------------------------------------------------------
// <copyright file="hashutilwrapper.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ---------------------------------------------------------------------------

namespace Microsoft.Internal.Windows.Tools.Signing.OemResign
{
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using Microsoft.Build.Common.OsgTools;
    using Microsoft.Internal.Windows.Tools.Build.Utilities;

    /// <summary>
    /// Class to wrap calling HashUtil.exe used to get info about certain files by running it.
    /// </summary>
    public class HashUtilWrapper
    {
        /// <summary>
        /// Path to tooling
        /// </summary>
        public string ToolPath { get; private set; }

        /// <summary>
        /// Constructor
        /// </summary>
        public HashUtilWrapper(string rootPath)
        {
            ToolPath = rootPath;
        }

        /// <summary>
        /// Method that uses hashutil.exe to determine if file is signed with /PH option
        /// </summary>
        /// <param name="fileName">Filename to check if it is signed with /PH option</param>
        /// <returns>True if file is signed with /PH, false otherwise.</returns>
        public bool FileHasPageHashes(string fileName)
        {
            if (!LongFile.Exists(ToolPath))
            {
                throw new HashUtilWrapperException(string.Format(CultureInfo.InvariantCulture, "Unable to find {0}", ToolPath));
            }

            var proc = new ProcessExecutor()
            {
                NoLogging = true,
                TraceOutput = false
            };
            var args = string.Format(CultureInfo.InvariantCulture, "view \"{0}\"", fileName);
            var result = proc.ExecuteProcess(ToolPath, args);

            if (!result)
            {
                // ReSharper disable once ConditionIsAlwaysTrueOrFalse
                return result;
            }

            if (HasErrors(proc.ProcessOutput))
            {
                // ReSharper disable once UseObjectOrCollectionInitializer
                var messageLines = new List<string>();
                messageLines.Add(string.Format(CultureInfo.InvariantCulture, "Running '{0} {1}' resulted in failure", ToolPath, args));
                messageLines.Add("Standard Output");
                messageLines.AddRange(proc.ProcessOutput);
                throw new HashUtilWrapperException(string.Join(System.Environment.NewLine, messageLines));
            }

            return HasPageHashes(proc.ProcessOutput);
        }

        public static bool HasErrors(IEnumerable<string> input)
        {
            return input.Any(t => t.Contains("Error"));
        }

        /// <summary>
        /// Determines if output from HashUtil indicates page hashes are present
        /// </summary>
        /// <param name="input"></param>
        /// <returns></returns>
        public static bool HasPageHashes(IEnumerable<string> input)
        {
            return input.Any(t => t.Contains("Page hash"));
        }
    }
}
