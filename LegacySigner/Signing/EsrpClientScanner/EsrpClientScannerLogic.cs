// ---------------------------------------------------------------------------
// <copyright file="EsrpClientScannerLogic.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ---------------------------------------------------------------------------


namespace Microsoft.Internal.Windows.Tools.Signing.EsrpClientScanner
{
    using System;
    using Build.Utilities;

    public class EsrpClientScannerLogic
    {
        public static string EsrpClientExeName = "esrpclient.exe";

        public void Run(string destinationFolder)
        {
            var tlistWrapper = new TlistWrapper();
            Run(destinationFolder, tlistWrapper);
        }

        public void Run(string destinationFolder, ITlistWrapper tlistWrapper)
        {
            this.MakeDestinationFolder(destinationFolder);

            var tidList = tlistWrapper.PidsForProcess(EsrpClientExeName);
            foreach (var tid in tidList)
            {
                var cmd = tlistWrapper.PidCommandLine(tid);

                var args = cmd.ToLower().Split('-');
                foreach (var arg in args)
                {
                    if (arg.StartsWith("f"))
                    {
                        var logFile = arg.Substring(1).Trim();
                        var destinationFile = LongPath.Combine(destinationFolder, LongPath.GetFileName(logFile));

                        Console.WriteLine("Copy log for tid {0} to {1}", tid, destinationFile);

                        LongFile.Copy(logFile,
                            destinationFile,
                            overwrite: true);
                    }
                }

                Console.WriteLine("EsrpClientScan done");
            }
        }

        /// <summary>
        /// Creates a sub folder if it doesn't exist
        /// </summary>
        /// <param name="destinationFolder"></param>
        public void MakeDestinationFolder(string destinationFolder)
        {
            if (!string.IsNullOrEmpty(destinationFolder))
            {
                if (!LongDirectory.Exists(destinationFolder))
                {
                    LongDirectory.CreateDirectory(destinationFolder);
                }
            }
        }

    }
}
