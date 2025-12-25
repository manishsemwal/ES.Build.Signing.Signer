// ----------------------------------------------------------------------------------------
// <copyright file="IStrongNameSign.cs" company="Microsoft">
//      Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Signing
{
    using System.Collections.Generic;

    /// <summary>
    /// An interface defining a class that performs strong name signing.
    /// </summary>
    /// <typeparam name="T">The type of key parameter needed for strong name signing. E.G. In test signing this is a key path, in release signing this is a cert ID.</typeparam>
    public interface IStrongNameSign<in T>
    {
        /// <summary>
        /// Signs the specified files with the provided key.
        /// </summary>
        /// <param name="key">The key to sign the files with.</param>
        /// <param name="signInfos">Data required to sign files.</param>
        /// <returns>True if the files were successfully signed, false otherwise.</returns>
        bool StrongNameSign(T key, IEnumerable<SignInfo> signInfos);
    }
}
