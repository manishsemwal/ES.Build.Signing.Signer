// ---------------------------------------------------------------------------
// <copyright file="OemCabResign.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ---------------------------------------------------------------------------

namespace Microsoft.Internal.Windows.Tools.Signing.OemResign
{
    using System;
    using System.ComponentModel;
    using System.Globalization;
    using Build.Utilities;
    using Microsoft.Internal.Windows.Tools.Signing.OemCabResign;

    /// <summary>
    /// Command line tool to call into OemCabResignLib.
    /// This class contains the CabResign verb used to test
    /// Cab resigning
    /// </summary>
    [Description(@"Oem Cab Resigning tool")]
    public class CabResign : OptionsParser
    {
        /// <summary>
        /// Gets or sets the list of files to send to PRSS for signing
        /// </summary>
        [Description("The list file of cabs to resign")]
        [Aliases("si")]
        [DefaultValue("")]
        public string[] OemCabs { get; set; }

        /// <summary>
        /// Gets or sets the list of files to send to PRSS for signing
        /// </summary>
        [Description("Destination path of signed cabs")]
        [Aliases("dest")]
        [DefaultValue("")]
        public string Destination { get; set; }

        /// <summary>
        /// Gets or sets the list of files to send to PRSS for signing
        /// </summary>
        [Description("Oem scenario to resign cab with")]
        [Aliases("os")]
        [DefaultValue("")]
        public string OemScenario { get; set; }

        [Description("Path to hashutil.exe")]
        [Aliases("hu")]
        [DefaultValue("%sdxroot%\\tools\\x86\\hashutil.exe")]
        public string HashUtilPath { get; set; }

        [Description("Path to makecat.exe")]
        [Aliases("mc")]
        [DefaultValue("%sdxroot%\\tools\\x86\\makecat.exe")]
        public string MakeCatPath { get; set; }

        [Description("Path to pkgsigntool.exe")]
        [Aliases("pst")]
        [DefaultValue("%_nttree%\\imagingtools\\pkgsigntool.exe")]
        public string PkgSignToolPath { get; set; }

        [Description("Path to signer.cmd")]
        [Aliases("s")]
        [DefaultValue("%sdxroot%\\tools\\signer.cmd")]
        public string SignerPath { get; set; }

        [Description("Path to urtrun.cmd")]
        [Aliases("uu")]
        [DefaultValue("%sdxroot%\\tools\\urtrun.cmd")]
        public string UrtrunPath { get; set; }

        /// <summary>
        /// Calls OemResignLib
        /// </summary>
        /// <returns></returns>
        protected override int Run()
        {
            var oemCabResignLib = new OemCabResignLib(OemCabs, Destination, OemScenario)
            {
                HashUtilPath = Environment.ExpandEnvironmentVariables(HashUtilPath),
                MakeCatPath = Environment.ExpandEnvironmentVariables(MakeCatPath),
                PkgSignToolPath = Environment.ExpandEnvironmentVariables(PkgSignToolPath),
                SignerPath = Environment.ExpandEnvironmentVariables(SignerPath),
                UrtrunPath = Environment.ExpandEnvironmentVariables(UrtrunPath),
            };

            var stopWatch = System.Diagnostics.Stopwatch.StartNew();
            oemCabResignLib.Resign();
            Console.WriteLine(string.Format(CultureInfo.InvariantCulture, "Processed {0} cabs in {1}", OemCabs.Length, stopWatch.Elapsed));
            return 0;
        }
    }
}
