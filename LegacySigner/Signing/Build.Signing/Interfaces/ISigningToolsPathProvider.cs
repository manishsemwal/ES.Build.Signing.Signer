// ----------------------------------------------------------------------------------------
// <copyright file="ISigningToolsPathProvider.cs" company="Microsoft">
//      Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

// Ignore Spelling: Esrp urt Nuget Vsix

namespace Microsoft.Build.Signing
{
    /// <summary>
    /// An interface defining a allow list verifier.
    /// </summary>
    public interface ISigningToolsPathProvider
    {
        /// <summary>
        /// Gets the path to sn.exe tool based on requested version.
        /// </summary>
        /// <param name="urtVersion">Universal Run Time version</param>
        /// <returns>Path to tool</returns>
        string SnToolPath(string urtVersion);

        /// <summary>
        /// Gets the path to 64 bit sn.exe tool based on requested version.
        /// </summary>
        /// <param name="urtVersion">Universal Run Time version</param>
        /// <returns>Path to tool</returns>
        string Sn64ToolPath(string urtVersion);

        /// <summary>
        /// Returns the resolved path to SignTool.exe.
        /// </summary>
        /// <returns>The SignTool path specified in ToolPaths.json if found; the SignTool path specified in Properties.Settings otherwise.</returns>
        string SignToolPath();

        /// <summary>
        /// Returns the resolved CoseSignTool.exe path.
        /// </summary>
        /// <returns>The CoseSignTool path specified in ToolPaths.json if found; the CoseSignTool path specified in Properties.Settings otherwise.</returns>
        string CoseSignToolPath();

        /// <summary>
        /// Returns the resolved Nuget.exe path.
        /// </summary>
        /// <returns>The nuget path specified in ToolPaths.json if found; the nuget path specified in Properties.Settings otherwise.</returns>
        string NugetExePath();

        /// <summary>
        /// Returns the resolved VsixSignTool.exe path.
        /// </summary>
        /// <returns>The VsixSignTool path specified in ToolPaths.json if found; the VsixSignTool path specified in Properties.Settings otherwise.</returns>
        string VsixSignToolPath();

        /// <summary>
        /// Returns the resolved EsrpClient.exe path.
        /// </summary>
        /// <returns>The EsrpClient path specified in ToolPaths.json if found; the EsrpClient path specified in Properties.Settings otherwise.</returns>
        string EsrpClientPath();

        /// <summary>
        /// Returns the resolved urtrun64.cmd path.
        /// </summary>
        /// <returns>The urtrun64.cmd path specified in ToolPaths.json if found; the urtrun64.cmd path specified in Properties.Settings otherwise.</returns>
        string UrtRunPath64();
    }
}
