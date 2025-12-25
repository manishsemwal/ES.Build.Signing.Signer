// ---------------------------------------------------------------------------
// <copyright file="EsrpClientScanner.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ---------------------------------------------------------------------------

namespace Microsoft.Internal.Windows.Tools.Signing.EsrpClientScanner
{
    using System.ComponentModel;
    using Build.Utilities;

    /// <summary>
    /// EsrpClientScannerExe tool used to find esrpclient logs and copy them off to a share
    /// </summary>
    [Description(@"EsrpClient scanner tool")]
    public class EsrpClientScannerExe : OptionsParser
    {
        /// <summary>
        /// Gets or sets the location to copy esrpclient log files to
        /// </summary>
        [Description("Destination path of signed cabs")]
        [Aliases("dest")]
        [DefaultValue("")]
        public string Destination { get; set; }

        /// <summary>
        ///     The public entry point for a command line tool
        /// </summary>
        /// <param name="args">arguments to the program</param>
        /// <returns>
        ///     Returns an exit code
        /// </returns>
        /// <remarks>
        ///     This one line method is how the standard command line parser
        ///     feature is used.  All real work happens there and in the Run()
        ///     method above.  One should not do anything else within Main()
        ///     other than what is needed to create the object and run the
        ///     parser with the given arguments.
        /// </remarks>
        public static int Main(string[] args)
        {
            return Run<EsrpClientScannerExe>(args);
        }

        /// <summary>
        /// Calls OemResignLib
        /// </summary>
        /// <returns></returns>
        protected override int Run()
        {
            var logic = new EsrpClientScannerLogic();
            logic.Run(this.Destination);

            return 0;
        }
    }
}