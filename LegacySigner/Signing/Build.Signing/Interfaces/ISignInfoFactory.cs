// ----------------------------------------------------------------------------------------
// <copyright file="ISignInfoFactory.cs" company="Microsoft">
//      Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Signing
{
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
        /// <returns>SignInfo representing the file</returns>
        /// <remarks>
        /// StrongName siging does not consume binaryId for CodeAuthorization as Authenticode
        /// signing does so there is no need to generate these values as they impact how
        /// job batching in PRSS signing tools functions.
        /// </remarks>
        SignInfo CreateStrongNameSignInfo(
            string fileName
            );

        /// <summary>
        /// Creates a new SignInfo with binaryId and codeAuthorization set
        /// </summary>
        /// <param name="fileName">Name of file signinfo is for</param>
        /// <param name="binaryId">binaryId string used to generate hash</param>
        /// <param name="codeAuthorization"></param>
        /// <returns>SignInfo representing the file</returns>
        SignInfo CreateSignInfo(
            string fileName,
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
}
