// ----------------------------------------------------------------------------------------
// <copyright file="IUrtRunPathProvider.cs" company="Microsoft">
//      Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

using System.Collections.Generic;
using System.Security.Cryptography.X509Certificates;

namespace Microsoft.Build.Signing
{
    /// <summary>
    /// An interface defining a IUrtRunPathProvider
    /// </summary>
    public interface IUrtRunPathProvider
    {
        /// <summary>
        /// Returns path to urtrun tool
        /// </summary>
        /// <returns>Path to tool</returns>
        string UrtRunToolPath();

        /// <summary>
        /// Returns path to urtrun tool
        /// </summary>
        /// <returns>Path to tool</returns>
        string UrtRun64ToolPath();
    }
}