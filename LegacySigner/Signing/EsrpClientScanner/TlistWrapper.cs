
namespace Microsoft.Internal.Windows.Tools.Signing.EsrpClientScanner
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using Microsoft.Build.Common.OsgTools;

    public interface ITlistWrapper
    {
        List<string> PidsForProcess(string processFilter);

        string PidCommandLine(string pid);
    };

    public class TlistWrapper : ITlistWrapper
    {
        public static string TlistCmdLineFilter = "cmdline:";

        /// <summary>
        /// Method that uses hashutil.exe to determine if file is signed with /PH option
        /// </summary>
        /// <param name="fileName">Filename to check if it is signed with /PH option</param>
        /// <returns>True if file is signed with /PH, false otherwise.</returns>
        public virtual List<string> PidsForProcess(string processFilter)
        {
            var returnSet = new List<string>();
            var proc = new ProcessExecutor()
            {
                NoLogging = true,
                TraceOutput = false
            };
            var args = string.Format(CultureInfo.InvariantCulture, "-t");
            var result = proc.ExecuteProcess("tlist", args);

            if (!result)
            {
                throw new ApplicationException("Failed to run tlist");
            }

            foreach (var line in proc.ProcessOutput)
            {
                var lowerline = line.ToLower();
                if (lowerline.Contains(processFilter))
                {
                    var tid = lowerline.Split('(')[1].Trim(')');
                    returnSet.Add(tid);
                }
            }
            return returnSet;
        }

        /// <summary>
        /// Method returns command line pulled from tlist tool based on pid
        /// </summary>
        /// <param name="pid">Process Identifier</param>
        /// <returns></returns>
        public virtual string PidCommandLine(string pid)
        {
            var proc = new ProcessExecutor()
            {
                NoLogging = true,
                TraceOutput = false
            };
            var args = string.Format(CultureInfo.InvariantCulture, "{0}", pid);
            var result = proc.ExecuteProcess("tlist", args);

            if (!result)
            {
                // ReSharper disable once ConditionIsAlwaysTrueOrFalse
                throw new ApplicationException("Failed to run tlist");
            }

            foreach (var line in proc.ProcessOutput)
            {
                var lowerline = line.ToLower();
                if (lowerline.Contains(TlistCmdLineFilter))
                {
                    var cmdLine = lowerline.Substring(
                        lowerline.IndexOf(TlistCmdLineFilter) + TlistCmdLineFilter.Length).Trim();
                    return cmdLine;
                }
            }
            throw new ApplicationException("unable to find command line for tid");
        }
    }
}
