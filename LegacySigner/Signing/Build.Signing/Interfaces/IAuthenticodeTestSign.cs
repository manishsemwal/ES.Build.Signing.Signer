// ----------------------------------------------------------------------------------------
// <copyright file="IAuthenticodeTestSign.cs" company="Microsoft">
//      Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Signing
{
    /// <summary>
    /// An interface defining a class that performs authenticode test signing.
    /// </summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Design", "CA1040", Justification = "Needed for MEF system")]
    public interface IAuthenticodeTestSign : IAuthenticodeSign
    {  }
}
