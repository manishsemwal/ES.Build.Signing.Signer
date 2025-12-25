// ----------------------------------------------------------------------------------------
// <copyright file="RazzleUrtRunPathProvider.cs" company="Microsoft">
//      Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Signing.Razzle
{
    /// <summary>
    /// A verifier for strong name test signing.
    /// </summary>
    public sealed class RazzleUrtRunPathProvider : PathProviderBase, IUrtRunPathProvider
    {
        /// <summary>
        /// Returns the resolved UrtRun path.
        /// </summary>
        /// <returns>The UrtRun path specified in ToolPaths.json if found; the UrtRun path specified in Properties.Settings otherwise.</returns>
        public string UrtRunToolPath() => GetCommandForSymbol("URT_RUN", "UrtRunPath");

        /// <summary>
        /// Returns the resolved UrtRun64 path.
        /// </summary>
        /// <returns>The UrtRun64 path specified in ToolPaths.json if found; the UrtRun64 path specified in Properties.Settings otherwise.</returns>
        public string UrtRun64ToolPath() => GetCommandForSymbol("URTRUN64", "UrtRunPath64");
    }
}
