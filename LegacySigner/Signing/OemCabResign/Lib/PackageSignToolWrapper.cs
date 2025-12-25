// ---------------------------------------------------------------------------
// <copyright file="packagesigntoolwrapper.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ---------------------------------------------------------------------------

namespace Microsoft.Internal.Windows.Tools.Signing.OemResign
{
    using System.Collections.Generic;
    using System.Globalization;
    using Microsoft.Build.Common.OsgTools;
    using Microsoft.Internal.Windows.Tools.Build.Utilities;

    public class PackageSignToolWrapper
    {
        public string UrtRunPath { get; private set; }

        public string ToolPath { get; private set;  }

        /// <summary>
        /// Constructor
        /// </summary>
        public PackageSignToolWrapper(string urtrunPath, string packageSignToolPath)
        {
            UrtRunPath = urtrunPath;
            if (!LongFile.Exists(UrtRunPath))
            {
                throw new PackageSignToolWrapperException(string.Format(CultureInfo.InvariantCulture, "Unable to find {0}", UrtRunPath));
            }

            ToolPath = packageSignToolPath;
            if (!LongFile.Exists(ToolPath))
            {
                throw new PackageSignToolWrapperException(string.Format(CultureInfo.InvariantCulture, "Unable to find {0}", ToolPath));
            }
        }

        public void Pack(string workingFolder, string cab)
        {
            var proc = new ProcessExecutor()
            {
                NoLogging = true,
                TraceOutput = false
            };
            var args = string.Format(CultureInfo.InvariantCulture, "4.Latest {0} repack {1} /out:{2}", ToolPath, workingFolder, cab);
            var result = proc.ExecuteProcess(UrtRunPath, args);
            if (!result)
            {
                var messageLines = new List<string>();
                messageLines.Add(string.Format(CultureInfo.InvariantCulture, "Running '{0} {1}' resulted in failure", UrtRunPath, args));
                messageLines.Add("Standard Output");
                messageLines.AddRange(proc.ProcessOutput);
                messageLines.Add("Standard Error");
                messageLines.AddRange(proc.ProcessError);
                throw new PackageSignToolWrapperException(string.Join(System.Environment.NewLine, messageLines));
            }
        }

        public void Unpack(string cab, string workingFolder)
        {
            var proc = new ProcessExecutor()
            {
                NoLogging = true,
                TraceOutput = false
            };
            var args = string.Format(CultureInfo.InvariantCulture, "4.Latest {0} unpack {1} /out:{2}", ToolPath, cab, workingFolder);
            var result = proc.ExecuteProcess(UrtRunPath, args);
            if (!result)
            {
                var messageLines = new List<string>();
                messageLines.Add(string.Format(CultureInfo.InvariantCulture, "Running '{0} {1}' resulted in failure", UrtRunPath, args));
                messageLines.Add("Standard Output");
                messageLines.AddRange(proc.ProcessOutput);
                messageLines.Add("Standard Error");
                messageLines.AddRange(proc.ProcessError);
                throw new PackageSignToolWrapperException(string.Join(System.Environment.NewLine, messageLines));
            }
        }

        public void Update(string workingFolder)
        {
            var proc = new ProcessExecutor()
            {
                NoLogging = true,
                TraceOutput = false
            };
            var args = string.Format(CultureInfo.InvariantCulture, "4.Latest {0} update {1}", ToolPath, workingFolder);
            var result = proc.ExecuteProcess(UrtRunPath, args);
            if (!result)
            {
                var messageLines = new List<string>();
                messageLines.Add(string.Format(CultureInfo.InvariantCulture, "Running '{0} {1}' resulted in failure", UrtRunPath, args));
                messageLines.Add("Standard Output");
                messageLines.AddRange(proc.ProcessOutput);
                messageLines.Add("Standard Error");
                messageLines.AddRange(proc.ProcessError);
                throw new PackageSignToolWrapperException(string.Join(System.Environment.NewLine, messageLines));
            }
        }
    }
}
