// ----------------------------------------------------------------------------------------
// <copyright file="IDomainInfo.cs" company="Microsoft">
//      Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Signing
{
    /// <summary>
    /// An interface defining a DomainInfo provider
    /// </summary>
    public interface IDomainInfo
    {
        /// <summary>
        /// Gets the name of the Active Directory domain the user is on.
        /// Will throw an exception if used while on Azure Active Directory
        /// </summary>
        /// <returns>The name of the domain the user is currently on</returns>
        string GetActiveDirectoryDomainName();

        /// <summary>
        /// Gets the name of the current user.
        /// </summary>
        /// <returns></returns>
        string GetUserName();
    }
}