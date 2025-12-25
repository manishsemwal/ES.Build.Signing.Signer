// ---------------------------------------------------------------------------
// <copyright file="OemInfResign.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ---------------------------------------------------------------------------

namespace Microsoft.Internal.Windows.Tools.Signing.OemResign
{
    using System;
    using System.ComponentModel;
    using System.Globalization;
    using Build.Utilities;
    using Microsoft.Internal.Windows.Tools.Signing.OemInfResign;

    /// <summary>
    /// Command line tool to call into OemCabResignLib.
    /// This class contains the InfResign verb used to test
    /// Inf resigning
    /// </summary>
    [Description(@"Oem Inf Resigning tool")]
    public class InfResign : OptionsParser
    {
        /// <summary>
        /// Sets the path to directory root containing Infs
        /// </summary>
        [Description("Path to infs folder(s) to resign")]
        [Aliases("si")]
        [DefaultValue("")]
        public string OemInfsPath { get; set; }

        /// <summary>
        /// Gets or sets the list of files to send to PRSS for signing
        /// </summary>
        [Description("Destination path of signed infs")]
        [Aliases("dest")]
        [DefaultValue("")]
        public string Destination { get; set; }

        /// <summary>
        /// Gets or sets the list of files to send to PRSS for signing
        /// </summary>
        [Description("Oem scenario to resign inf with")]
        [Aliases("os")]
        [DefaultValue("")]
        public string OemScenario { get; set; }

        [Description("Path to hashutil.exe")]
        [Aliases("hu")]
        [DefaultValue("%sdxroot%\\tools\\x86\\hashutil.exe")]
        public string HashUtilPath { get; set; }

        [Description("Path to inf2cat.exe")]
        [Aliases("ic")]
        [DefaultValue("%OSBuildToolsRoot%\\inf2cat\\inf2cat.exe")]
        public string Inf2CatPath { get; set; }

        [Description("Path to signer.cmd")]
        [Aliases("s")]
        [DefaultValue("%sdxroot%\\tools\\signer.cmd")]
        public string SignerPath { get; set; }

        [Description("Path to urtrun64.cmd")]
        [Aliases("uu")]
        [DefaultValue("%sdxroot%\\tools\\urtrun64.cmd")]
        public string Urtrun64Path { get; set; }

        [Description("Target Architecture for signed Inf packages")]
        [Aliases("ta")]
        [DefaultValue("x86")]
        public string InfTargetArch { get; set; }

        [Description("List of Filenames that should not be signed")]
        [Aliases("fx")]
        [DefaultValue("")]
        public string[] FileExceptions { get; set; }

        /// <summary>
        /// Calls OemResignLib
        /// </summary>
        /// <returns></returns>
        protected override int Run()
        {
            var oemInfResignLib = new OemInfResignLib(OemInfsPath, Destination, OemScenario, FileExceptions)
            {
                HashUtilPath = Environment.ExpandEnvironmentVariables(HashUtilPath),
                Inf2CatPath = Environment.ExpandEnvironmentVariables(Inf2CatPath),
                SignerPath = Environment.ExpandEnvironmentVariables(SignerPath),
                Urtrun64Path = Environment.ExpandEnvironmentVariables(Urtrun64Path),
            };

            var stopWatch = System.Diagnostics.Stopwatch.StartNew();
            oemInfResignLib.Resign();
            Console.WriteLine(string.Format(CultureInfo.InvariantCulture, "Processed all infs found in {0}", stopWatch.Elapsed));
            return 0;
        }
    }
}