// ---------------------------------------------------------------------------
// <copyright file="inf2catwrapper.cs" company="Microsoft">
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
    /// Class to wrap calling Inf2Cat.exe used to get info about certain files by running it.
    /// </summary>
    public class Inf2CatWrapper
    {
        public string Inf2CatTargetOS { get; private set; }
        public string UrtRun64Path { get; private set; }
        public string ToolPath { get; private set; }

        /// <summary>
        /// Constructor
        /// </summary>
        public Inf2CatWrapper(string urtrun64Path, string toolPath ,string targetArch)
        {
            ToolPath = toolPath;
            UrtRun64Path = urtrun64Path;
            Inf2CatTargetOS = SetTargetOS(targetArch);
        }

        /// <summary>
        /// Method that uses inf2cat.exe to recreate the catalog files for Inf in a folder
        /// </summary>
        /// <param name="folderName">Directory name containing inf files</param>
        public void Inf2Cat(string folderName)
        {
            if (!LongFile.Exists(UrtRun64Path))
            {
                throw new Inf2CatWrapperException(string.Format(CultureInfo.InvariantCulture, "Unable to find {0}", UrtRun64Path));
            }

            if (!LongFile.Exists(ToolPath))
            {
                throw new Inf2CatWrapperException(string.Format(CultureInfo.InvariantCulture, "Unable to find {0}", ToolPath));
            }

            var proc = new ProcessExecutor()
            {
                NoLogging = true,
                TraceOutput = true
            };

            var args = string.Format(CultureInfo.InvariantCulture, "4.Latest {0} /drv:{1} /os:{2} /uselocaltime /verbose" , ToolPath, folderName, Inf2CatTargetOS);
            var result = proc.ExecuteProcess(UrtRun64Path, args);

            if (!result)
            {
                // ReSharper disable once UseObjectOrCollectionInitializer
                var messageLines = new List<string>();
                messageLines.Add(string.Format(CultureInfo.InvariantCulture, "Running '{0} {1}' resulted in failure", ToolPath, args));
                messageLines.Add("Standard Output");
                messageLines.AddRange(proc.ProcessOutput);
                messageLines.Add("Standard Error");
                messageLines.AddRange(proc.ProcessError);
                throw new Inf2CatWrapperException(string.Join(System.Environment.NewLine, messageLines));
            }
        }

        /// <summary>
        /// Method that converts the target architecture value to the equivalanet target OS string used by inf2cat.exe
        /// </summary>
        /// <param name="targetArch">Target OS (x86, arm, amd64 or arm64)</param>
        private string SetTargetOS(string targetArch)
        {
            string inf2catTargetOS;

            if (string.IsNullOrWhiteSpace(targetArch))
            {
                System.Console.WriteLine("WARNING! 'Inf2CatTargetOS is not set");
                System.Console.WriteLine("WARNING! Defaulting Inf2Cat TargetOS to x86");
                targetArch = "x86";
            }

            // Convert to values that Inf2Cat.exe can understand
            switch (targetArch.ToLowerInvariant())
            {
                case "x86":
                    inf2catTargetOS = "10_rs4_x86";
                    break;
                case "amd64":
                    inf2catTargetOS = "10_rs4_x64";
                    break;
                case "arm":
                    inf2catTargetOS = "8_arm";
                    break;
                case "arm64":
                    inf2catTargetOS = "10_rs4_arm64";
                    break;
                default:
                    throw new Inf2CatWrapperException(string.Format(CultureInfo.InvariantCulture, "Can't set Inf2CatTargetOS, input value {0} is an invalid architecture", targetArch));
            }
            return inf2catTargetOS;
        }
    }
}
