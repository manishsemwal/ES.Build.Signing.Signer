// ----------------------------------------------------------------------------------------
// <copyright file="IAuthenticodeSign.cs" company="Microsoft">
//      Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Signing
{
    using System.Collections.Generic;

    /// <summary>
    /// An interface defining a class that performs authenticode signing.
    /// </summary>
    public interface IAuthenticodeSign
    {
        /// <summary>
        /// Signs the specified files with the information provided in the scenario handle.
        /// </summary>
        /// <param name="scenarioHandle">The scenario handle.</param>
        /// <param name="signInfos">Data required to sign files.</param>
        /// <returns>True if the files were successfully signed, false otherwise.</returns>
        bool AuthenticodeSign(ScenarioHandle scenarioHandle, IEnumerable<SignInfo> signInfos);
    }
}
