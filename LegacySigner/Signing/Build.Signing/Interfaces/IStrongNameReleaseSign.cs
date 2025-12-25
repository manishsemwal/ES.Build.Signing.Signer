// ----------------------------------------------------------------------------------------
// <copyright file="IStrongNameReleaseSign.cs" company="Microsoft">
//      Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Signing
{
    /// <summary>
    /// An interface defining a class that performs strong name release signing.
    /// </summary>
    /// <remarks>The type of the key for signing is an integer, and represents the cert ID used for release signing.</remarks>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Design", "CA1040", Justification = "Needed for MEF system")]
    public interface IStrongNameReleaseSign : IStrongNameSign<long>
    {
    }
}
