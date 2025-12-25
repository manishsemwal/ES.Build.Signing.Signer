// ----------------------------------------------------------------------------------------
// <copyright file="BranchNameProvider.cs" company="Microsoft">
//      Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Signing.Razzle
{
    using System;
    using System.ComponentModel.Composition;

    /// <summary>
    /// A class defining a CertificateFileAndStoreWrapper
    /// Wraps operations dealing directly with certificate files and stores so they can be replaced during unit testing
    /// </summary>
    public sealed class BranchNameProvider : IBranchNameProvider
    {
        /// <remarks>
        /// Expected behavior 
        /// On IC machines, this will be set to GitEnlistment
        /// On Official Builds, it will be set to the building branch
        /// </remarks>
        private const string BranchNameEnvironmentVariable = "_BuildBranch";

        /// <summary>
        /// Gets the name of the parent official branch
        /// </summary>
        public string GetBranchName()
        {
            return Environment.GetEnvironmentVariable(BranchNameEnvironmentVariable);
        }
    }
}