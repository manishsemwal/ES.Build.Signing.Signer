// ----------------------------------------------------------------------------------------
// <copyright file="IBranchNameProvider.cs" company="Microsoft">
//      Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

using System.Collections.Generic;

namespace Microsoft.Build.Signing
{
    /// <summary>
    /// An interface defining a BranchNameProvider
    /// </summary>
    public interface IBranchNameProvider
    {
        /// <summary>
        /// Gets the name of the parent official branch
        /// </summary>
        string GetBranchName();
    }
}