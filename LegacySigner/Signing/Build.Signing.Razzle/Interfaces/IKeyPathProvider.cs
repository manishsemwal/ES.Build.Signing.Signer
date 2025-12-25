// ----------------------------------------------------------------------------------------
// <copyright file="IKeyPathProvider.cs" company="Microsoft">
//      Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Signing.Razzle
{
    /// <summary>
    /// Interface defining a provider for the path to the key file based off the name of the key.
    /// </summary>
    public interface IKeyPathProvider
    {
        /// <summary>
        /// Gets the path to the key file based off the key name.
        /// </summary>
        /// <param name="key">The key name.</param>
        /// <returns>The name of the key to get the file for.</returns>
        string GetKeyPath(string key);
    }
}
