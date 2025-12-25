// ----------------------------------------------------------------------------------------
// <copyright file="SnVerifier.cs" company="Microsoft">
//      Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Signing.Razzle
{
    using System;
    using System.ComponentModel.Composition;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.Linq;
    using System.Diagnostics.CodeAnalysis;

    public sealed class SignInfoFactory : ISignInfoFactory
    {
        private IRelativePathProvider RelativePathProvider { get; }

        /// <summary>
        /// Initializes a new instance of the <see cref="SignInfoFactory"/> class.
        /// </summary>
        public SignInfoFactory(IRelativePathProvider pathProvider)
        {
            RelativePathProvider = pathProvider;
        }

        /// <summary>
        /// Creates a new SignInfo for StrongName signing use.
        /// </summary>
        /// <param name="fileName">Name of file signinfo is for</param>
        /// <returns>SignInfo representing the file</returns>
        public SignInfo CreateStrongNameSignInfo(
            string fileName
            )
        {
            SignInfo signInfo = GenerateSignInfo(
                fileName,
                false,
                string.Empty,
                string.Empty,
                string.Empty,
                SigningType.TestSignOnly
                );

            return (SignInfo)signInfo;
        }

        /// <summary>
        /// Creates a new SignInfo with binaryId and codeAuthorization set
        /// </summary>
        /// <param name="fileName">Name of file signinfo is for</param>
        /// <param name="binaryId">binaryId string used to generate hash</param>
        /// <param name="codeAuthorization">Code Authorization string</param>
        /// <param name="scenarioName">Signing scenario named used to sign this file</param>
        /// <param name="signingType">SigningType used for this signing operation</param>
        /// <returns>SignInfo representing the file</returns>
        public SignInfo CreateSignInfo(
            string fileName,
            string binaryId,
            string codeAuthorization,
            string scenarioName,
            SigningType signingType
            )
        {
            SignInfo signInfo = GenerateSignInfo(
                fileName,
                true,
                binaryId,
                codeAuthorization,
                scenarioName,
                signingType
                );

            return (SignInfo)signInfo;
        }

        /// <summary>
        /// Writes out unique signinfo files
        /// </summary>
        /// <param name="signInfos">Set of signinfo to write files for</param>
        public void WriteUniqueSignInfos(
            IEnumerable<SignInfo> signInfos
            )
        {
            if(signInfos == null)
            {
                throw new ArgumentNullException(nameof(signInfos));
            }

            var distinctSignInfos = signInfos.Distinct();

            foreach(SignInfo signInfo in distinctSignInfos)
            {
                try
                {
                    signInfo.Write();
                }
                catch (Exception e)
                {
                    Trace.TraceInformation("Caugh exception while writing signinfo file {0}: {1}", signInfo.SignInfoFileName, e);
                    throw;
                }
            }
        }

        /// <summary>
        /// Helper function to create the SignInfo
        /// </summary>
        [SuppressMessage("Microsoft.Naming", "CA2204", Justification = "_BuildArch is a particular environment variable")]
        [SuppressMessage("Microsoft.Globalization", "CA1308", Justification = "Changing BinaryId calculation to use ToUpper is a breaking change")]
        public SignInfo GenerateSignInfo(
            string fileName,
            bool embedBinaryId,
            string binaryIdOverride,
            string codeAuthorization,
            string scenarioName,
            SigningType signingType)
        {
            return new SignInfo(
                fileName,
                embedBinaryId,
                binaryIdOverride,
                codeAuthorization,
                scenarioName,
                signingType,
                RelativePathProvider);
        }
    }
}
