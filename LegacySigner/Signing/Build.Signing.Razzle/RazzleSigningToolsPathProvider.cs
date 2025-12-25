// ----------------------------------------------------------------------------------------
// <copyright file="RazzleSigningToolsPathProvider.cs" company="Microsoft">
//      Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

// Ignore Spelling: Razzle Nuget Vsix Esrp

namespace Microsoft.Build.Signing.Razzle
{
    using System;
    using System.Globalization;

    /// <summary>
    /// A class providing a Razzle realization of an sn.exe path provider.
    /// </summary>
    public sealed class RazzleSigningToolsPathProvider : PathProviderBase, ISigningToolsPathProvider
    {
        /// <summary>
        /// Gets the sn.exe path.
        /// </summary>
        /// <param name="urtVersion">The URT version.</param>
        /// <returns>
        /// The sn.exe path from Toolpaths.json if found; the sn.exe path from Properties.Settings otherwise.
        /// </returns>
        public string SnToolPath(string urtVersion)
        {
            if (string.IsNullOrWhiteSpace(urtVersion))
            {
                throw new ArgumentException("URT version is null or whitespace.", "urtVersion");
            }
            else if (float.TryParse(urtVersion, out var s) && s >= 4)
            {
                urtVersion = "4.LATEST";
            }

            switch (urtVersion.ToUpperInvariant())
            {
                case "4.LATEST":
                    return GetCommandForSymbol("SN_NET40", "SnNet40Path");
                case "2.0":
                    return GetCommandForSymbol("SN_NET20", "SnNet20Path");
                case "1.1":
                    return GetCommandForSymbol("SN_NET11", "SnNet11Path");
                default:
                    throw new NotSupportedException(string.Format(CultureInfo.InvariantCulture, "The provided URT version {0} is not supported.", urtVersion));
            }
        }

        /// <summary>
        /// Gets the 64-bit sn.exe path.
        /// </summary>
        /// <param name="urtVersion">The URT version.</param>
        /// <returns>
        /// The sn.exe path from Toolpaths.json if found; the sn.exe path from Properties.Settings otherwise.
        /// </returns>
        public string Sn64ToolPath(string urtVersion)
        {
            if (string.IsNullOrWhiteSpace(urtVersion))
            {
                throw new ArgumentException("URT version is null or whitespace.", "urtVersion");
            }

            if (urtVersion.Equals("4.latest", StringComparison.OrdinalIgnoreCase)
                || float.TryParse(urtVersion, out var f) && f >= 4)
            {
                return GetCommandForSymbol("SN_64_NET40", "Sn64Net40Path");
            }

            throw new NotSupportedException(string.Format(CultureInfo.InvariantCulture, "The provided 64-bit URT version {0} is not supported.", urtVersion));
        }

        /// <summary>
        /// Returns the resolved path to SignTool.exe.
        /// </summary>
        /// <returns>The SignTool path specified in ToolPaths.json if found; the SignTool path specified in Properties.Settings otherwise.</returns>
        public string SignToolPath()
        {
            return GetCommandForSymbol("SIGNTOOL", "SignToolPath");
        }

        /// <summary>
        /// Returns the resolved CoseSignTool.exe path.
        /// </summary>
        /// <returns>The CoseSignTool path specified in ToolPaths.json if found; the CoseSignTool path specified in Properties.Settings otherwise.</returns>
        public string CoseSignToolPath()
        {
            return GetCommandForSymbol("COSESIGNTOOL", "CoseSignToolPath");
        }

        /// <summary>
        /// Returns the resolved Nuget.exe path.
        /// </summary>
        /// <returns>The Nuget path specified in ToolPaths.json if found; the Nuget path specified in Properties.Settings otherwise.</returns>
        public string NugetExePath()
        {
            return GetCommandForSymbol("NUGET", "NuGetExePath");
        }

        /// <summary>
        /// Returns the resolved VsixSignTool.exe path.
        /// </summary>
        /// <returns>The VsixSignTool path specified in ToolPaths.json if found; the VsixSignTool path specified in Properties.Settings otherwise.</returns>
        public string VsixSignToolPath()
        {
            return GetCommandForSymbol("VSIXSIGNTOOL", "VsixSignToolPath");
        }

        /// <summary>
        /// Returns the resolved EsrpClient.exe path.
        /// </summary>
        /// <returns>The EsrpClient path specified in ToolPaths.json if found; the EsrpClient path specified in Properties.Settings otherwise.</returns>
        public string EsrpClientPath()
        {
            return GetCommandForSymbol("ESRPCLIENT", "EsrpClientPath");
        }

        /// <summary>
        /// Returns the resolved urtrun64.cmd path.
        /// </summary>
        /// <returns>The urtrun64.cmd path specified in ToolPaths.json if found; the urtrun64.cmd path specified in Properties.Settings otherwise.</returns>
        public string UrtRunPath64()
        {
            return GetCommandForSymbol("URTRUN64", "UrtRunPath64");
        }
    }
}
