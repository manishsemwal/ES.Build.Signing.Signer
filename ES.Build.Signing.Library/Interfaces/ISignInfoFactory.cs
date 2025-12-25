// <copyright file="ISignInfoFactory.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Library;

using System.Collections.Generic;

/// <summary>
/// An interface defining a SignInfo factory
/// </summary>
public interface ISignInfoFactory
{
    /// <summary>
    /// Creates a new SignInfo for StrongName signing use.
    /// </summary>
    /// <param name="fileName">Name of file signinfo is for</param>
    /// <param name="signingType">SigningType used for this signing operation</param>
    /// <returns>SignInfo representing the file</returns>
    /// <remarks>
    /// StrongName siging does not consume binaryId for CodeAuthorization as Authenticode
    /// signing does so there is no need to generate these values as they impact how
    /// job batching in PRSS signing tools functions.
    /// </remarks>
    SignInfo CreateStrongNameSignInfo(
        string fileName,
        SigningType signingType
        );

    /// <summary>
    /// Creates a new SignInfo with binaryId and codeAuthorization set
    /// </summary>
    /// <param name="fileName">Name of file signinfo is for</param>
    /// <param name="binaryId">binaryId string used to generate hash</param>
    /// <param name="codeAuthorization">Code Authorization string</param>
    /// <param name="scenarioName">Signing scenario named used to sign this file</param>
    /// <param name="signingType">SigningType used for this signing operation</param>
    /// <returns>SignInfo representing the file</returns>
    SignInfo CreateSignInfo(
        string fileName,
        string? binaryId,
        string codeAuthorization,
        string scenarioName,
        SigningType signingType
        );

    /// <summary>
    /// Creates a new SignInfo with binaryId and codeAuthorization set
    /// </summary>
    /// <param name="fileMetadata">MetaData of file signinfo is for</param>
    /// <param name="binaryId">binaryId string used to generate hash</param>
    /// <param name="codeAuthorization">Code Authorization string</param>
    /// <param name="scenarioName">Signing scenario named used to sign this file</param>
    /// <param name="signingType">SigningType used for this signing operation</param>
    /// <returns>SignInfo representing the file</returns>
    SignInfo CreateSignInfo(
        FileMetadata fileMetadata,
        string binaryId,
        string codeAuthorization,
        string scenarioName,
        SigningType signingType
        );

    /// <summary>
    /// Writes the unique entries in the collection of signinfo objects
    /// </summary>
    /// <param name="signInfos"></param>
    void WriteUniqueSignInfos(
        IEnumerable<SignInfo> signInfos
        );
}