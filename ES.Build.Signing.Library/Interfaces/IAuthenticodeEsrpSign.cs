// <copyright file="IAuthenticodeEsrpSign.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Library;

/// <summary>
/// An interface defining a class that performs authenticode release signing.
/// </summary>
public interface IAuthenticodeEsrpSign : IAuthenticodeSign, IStrongNameReleaseSign
{
    /// <summary>
    /// Indicates if Esrp is enabled for a signing type
    /// </summary>
    /// <param name="signingType">SigningType to check for</param>
    /// <returns>True if enabled at any level for provided signingtype otherwise false</returns>
    bool EsrpEnabled(SigningType signingType);

    /// <summary>
    /// Get esrp scan results for a list of input files.
    /// </summary>
    /// <param name="inputFiles">The input files to scan.</param>
    /// <returns>True if scan is complete, otherwise false</returns>
    bool EsrpScan(List<string> inputFiles);
}