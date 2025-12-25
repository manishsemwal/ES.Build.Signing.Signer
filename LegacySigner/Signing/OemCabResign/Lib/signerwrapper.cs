// ---------------------------------------------------------------------------
// <copyright file="signerwrapper.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ---------------------------------------------------------------------------

namespace Microsoft.Internal.Windows.Tools.Signing.OemResign
{
    using System;
    using Microsoft.Build.Common.OsgTools;
    using Microsoft.Internal.Windows.Tools.Build.Utilities;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Security.Cryptography;
    using System.Security.Cryptography.X509Certificates;

    public sealed class SignerWrapper
    {
        public string ToolPath { get; }

        /// <summary>
        /// Constructor
        /// </summary>
        public SignerWrapper(string toolPath)
        {
            ToolPath = toolPath;
        }

        public void SignFile(string fileName, string scenario)
        {
            SignFiles(new List<string> { fileName }, scenario);
        }

        public void SignFiles(IEnumerable<string> fileNames, string scenario)
        {
            if (!LongFile.Exists(ToolPath))
            {
                throw new SignerWrapperException(string.Format(CultureInfo.InvariantCulture, "Unable to find {0}", ToolPath));
            }

            // override phone scenarios with non-phone
            switch(scenario)
            {
                case "WpOem": scenario = "Whdv"; break;
                case "WpOemPageHash": scenario = "WhdvPage"; break;
                case "CSWP2FileHash": scenario = "MicrosoftCorporation"; break;
                case "WscvWpFileHash": scenario = "WindowsSystemComponent"; break;
                case "WscvWpPageHash": scenario = "WindowsSystemComponentPagehash"; break;
                case "HalWp": scenario = "HalExtension"; break;
            }

            var proc = new ProcessExecutor()
            {
                NoLogging = true,
                TraceOutput = false
            };

            var listFile = LongPath.GetTempFileName();
            LongFile.WriteAllLines(listFile, fileNames, System.Text.Encoding.Unicode);

            var args = string.Format(CultureInfo.InvariantCulture, "authenticode -s {0} -i -f {1}", scenario, listFile);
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
                throw new SignerWrapperException(string.Join(System.Environment.NewLine, messageLines));
            }
        }
    }
}
