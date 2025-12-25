// ---------------------------------------------------------------------------
// <copyright file="makecatwrapper.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ---------------------------------------------------------------------------

namespace Microsoft.Internal.Windows.Tools.Signing.OemResign
{
    using System.Collections.Generic;
    using System.Globalization;
    using Microsoft.Build.Common.OsgTools;
    using Microsoft.Internal.Windows.Tools.Build.Utilities;

    /// <summary>
    /// Class to wrap calling HashUtil.exe used to get info about certain files by running it.
    /// </summary>
    public class MakeCatWrapper
    {
        public string ToolPath { get; private set; }

        /// <summary>
        /// Constructor
        /// </summary>
        public MakeCatWrapper(string toolPath)
        {
            ToolPath = toolPath;
        }

        /// <summary>
        /// Method that uses hashutil.exe to determine if file is signed with /PH option
        /// </summary>
        /// <param name="fileName">Filename to check if it is signed with /PH option</param>
        /// <returns>True if file is signed with /PH, false otherwise.</returns>
        public void MakeCat(string fileName)
        {
            if (!LongFile.Exists(ToolPath))
            {
                throw new MakeCatWrapperException(string.Format(CultureInfo.InvariantCulture, "Unable to find {0}", ToolPath));
            }

            var proc = new ProcessExecutor()
            {
                NoLogging = true,
                TraceOutput = false
            };
            var args = string.Format(CultureInfo.InvariantCulture, fileName);
            var result = proc.ExecuteProcess(ToolPath, args);

            if (!result)
            {
                // ReSharper disable once UseObjectOrCollectionInitializer
                var messageLines = new List<string>();
                messageLines.Add(string.Format(CultureInfo.InvariantCulture, "Running '{0} {1}' resulted in failure", ToolPath, args));
                messageLines.Add("Standard Output");
                messageLines.AddRange(proc.ProcessOutput);
                messageLines.Add("Standard Error");
                messageLines.AddRange(proc.ProcessError);
                throw new MakeCatWrapperException(string.Join(System.Environment.NewLine, messageLines));
            }
        }
    }
}
