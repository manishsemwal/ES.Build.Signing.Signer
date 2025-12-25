// <copyright file="NTDepots.cs" company="Microsoft">
//      Copyright (c) Microsoft. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Common.OsgTools.Depots
{
    using System.Collections.Generic;

    /// <summary>
    /// Based on perllib\MS\SD\NTDepots.pm
    /// </summary>
    public class NTDepots
    {
        /// <summary>
        /// The list of dev depots.
        /// </summary>
        public static readonly List<string> DevDepots = new List<string>
        {
            "admin",
            "amcore",
            "analog",
            "avcore",
            "base",
            "com",
            "drivers",
            "ds",
            "en-us",
            "enduser",
            "hub",
            "inbox",
            "inetcore",
            "inetsrv",
            "iot",
            "minio",
            "minkernel",
            "mincore",
            "multimedia",
            "nanoserver",
            "net",
            "onecore",
            "onecoreuap",
            "pcshell",
            "printscan",
            "redist",
            "sdktools",
            "server",
            "servercommon",
            "services",
            "shell",
            "shellcommon",
            "termsrv",
            "ua",
            "vm",
            "wearable",
            "windows",
            "xbox"
        };
    }
}
