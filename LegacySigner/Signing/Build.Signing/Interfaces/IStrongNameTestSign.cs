// ----------------------------------------------------------------------------------------
// <copyright file="IStrongNameTestSign.cs" company="Microsoft">
//      Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Signing
{
    /// <summary>
    /// An interface defining a class that performs strong name test signing.
    /// </summary>
    /// <remarks>The type of the key for signing is string, and represents the path to the key file used for test signing.</remarks>
    public interface IStrongNameTestSign : IStrongNameSign<string>
    {
        /// <summary>
        /// Gets or sets the URT version.
        /// </summary>
        string UrtVersion { get; set; }
    }
}
