// ----------------------------------------------------------------------------------------
// <copyright file="IRelativePathProvider.cs" company="Microsoft">
//      Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Signing
{
    /// <summary>
    /// An interface defining a RelativePathProvider
    /// </summary>
    public interface IRelativePathProvider
    {
        /// <summary>
        /// Gets or sets the URT version.
        /// </summary>
        string RelativePath(string fileName, bool foldInstrumentationPaths);
    }
}
