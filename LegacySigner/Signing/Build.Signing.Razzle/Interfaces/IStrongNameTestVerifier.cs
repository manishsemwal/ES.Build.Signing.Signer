// ----------------------------------------------------------------------------------------
// <copyright file="IStrongNameTestVerifier.cs" company="Microsoft">
//      Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Signing.Razzle
{
    /// <summary>
    /// An interface defining a verifier for strong name test signing.
    /// </summary>
    public interface IStrongNameTestVerifier
    {
        /// <summary>
        /// Verifies the file signed.
        /// </summary>
        /// <param name="file">The file.</param>
        /// <param name="urtVersion">The URT version to verify the files using.</param>
        /// <returns>True if the file is signed, false otherwise.</returns>
        bool VerifyFileSigned(string file, string urtVersion);
    }
}
