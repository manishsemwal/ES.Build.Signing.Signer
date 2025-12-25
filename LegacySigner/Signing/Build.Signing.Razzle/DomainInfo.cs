// ----------------------------------------------------------------------------------------
// <copyright file="DomainInfo.cs" company="Microsoft">
//      Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Signing.Razzle
{
    using System.ComponentModel.Composition;
    using System.DirectoryServices.ActiveDirectory;

    /// <summary>
    /// A class defining a DomainInfo provider
    /// </summary>
    public sealed class DomainInfo : IDomainInfo
    {
        /// <summary>
        /// Gets the name of the Active Directory domain the user is on.
        /// Will throw an exception if used while on Azure Active Directory
        /// </summary>
        /// <returns>The name of the domain the user is currently on</returns>
        public string GetActiveDirectoryDomainName()
        {
            return Domain.GetCurrentDomain().Name;
        }

        /// <summary>
        /// Gets the name of the current user.
        /// </summary>
        /// <returns></returns>
        public string GetUserName()
        {
            return System.Security.Principal.WindowsIdentity.GetCurrent().Name;
        }
    }
}