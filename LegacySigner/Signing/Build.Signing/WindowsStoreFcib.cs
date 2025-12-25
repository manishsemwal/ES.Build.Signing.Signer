// <copyright file="WindowsStoreFcib.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace Microsoft.Build.Signing
{
    using System;
    using System.Globalization;
    using System.IO;
    using System.Security.Cryptography.X509Certificates;
    using Microsoft.Internal.Windows.Tools.Build.Utilities;

    public class WindowsStoreFcib
    {
        /// <summary>
        /// Gets the source file path for the fcib
        /// </summary>
        private string SourceFile{ get; }

        /// <summary>
        /// Gets the destination path for the fcib after inspection and/or signing
        /// </summary>
        public string DestinationFile { get; }

        /// <summary>
        /// Gets the working location to used to sign this file
        /// </summary>
        public string SigningIntermedateFile { get; private set;  }

        /// <summary>
        /// Gets if the file needs signing
        /// </summary>
        public bool NeedResigning => !String.IsNullOrEmpty(SigningIntermedateFile);

        /// <summary>
        /// Sets the functor used to inspect this FCIB.  Defaults to CheckCertificateChainsToStoreRoot but
        /// can be set for unit testing
        /// </summary>
        public Func<X509Certificate2, bool> ResignInspector { get; set; }

        /// <summary>
        /// Constructor for WindowsStoreFcib
        /// </summary>
        /// <param name="sourceFile"></param>
        /// <param name="destinationFile"></param>
        public WindowsStoreFcib(string sourceFile, string destinationFile)
        {
            if (sourceFile == null)
            {
                throw new ArgumentNullException(nameof(sourceFile));
            }

            if (destinationFile == null)
            {
                throw new ArgumentNullException(nameof(destinationFile));
            }

            if (!LongFile.Exists(sourceFile))
            {
                throw new FileNotFoundException(string.Format(CultureInfo.CurrentCulture, "File '{0}' does not exist", sourceFile));
            }

            SourceFile = sourceFile;
            DestinationFile = destinationFile;

            ResignInspector = CheckCertificateChainsToStoreRoot;
        }

        /// <summary>
        /// Runs the insepctor and creates any required intermediate file for signing
        /// </summary>
        public void InspectForResign()
        {
            var cert = CertFromFile(SourceFile);

            if (ResignInspector(cert))
            {
                SigningIntermedateFile = LongPath.GetTempFileName();
                if (LongFile.Exists(SigningIntermedateFile))
                {
                    LongFile.Delete(SigningIntermedateFile);
                }
                LongFile.Copy(SourceFile, SigningIntermedateFile, true);
            }
        }

        public static bool CheckCertificateChainsToStoreRoot(X509Certificate2 cert)
        {
            if (cert == null)
            {
                return false;
            }

            using (var chain = X509Chain.Create())
            {
                // Build the chain but we don't care if the chain is not trusted by windows
                chain.Build(cert);

                // We need at least a root, intermediate and a leaf for a valid store signature
                if (chain.ChainElements.Count >= 3)
                {
                    //Look at the last cert for root
                    var rootCert = chain.ChainElements[chain.ChainElements.Count - 1].Certificate;

                    if ((rootCert.SubjectName.Name != null) &&
                        (rootCert.SubjectName.Name.Contains("Microsoft Root Certificate Authority 2011")))
                    {
                        //Look at the second to last cert for the intermediate
                        var intermediateCert = chain.ChainElements[chain.ChainElements.Count - 2].Certificate;

                        if ((intermediateCert.SubjectName.Name != null) &&
                            (intermediateCert.SubjectName.Name.Contains("Microsoft MarketPlace PCA 2011")))
                        {
                            return true;
                        }
                    }
                }
            }
            return false;
        }

        /// <summary>
        /// Moves the soruce or signed intermediate to final destination
        /// </summary>
        public void MoveToDestination()
        {
            if (!String.IsNullOrEmpty(SigningIntermedateFile))
            {
                // The file might exist from previous build, if so remove the target file
                if (LongFile.Exists(DestinationFile))
                {
                    LongFile.Delete(DestinationFile);
                }
                LongFile.Move(SigningIntermedateFile, DestinationFile);
            }
            else
            {
                // Overwrite is allowed in cases of rebuild
                LongFile.Copy(SourceFile, DestinationFile, true);
            }
        }

        /// <summary>
        /// Gets the X509Certificate2 representing the signature on a signed file
        /// </summary>
        /// <param name="filename"></param>
        /// <returns>null if no valid signature exists on the file or the X509Certificate2
        /// if a usable signature is found</returns>
        public static X509Certificate2 CertFromFile(string filename)
        {
            try
            {
                using (var cert = X509Certificate.CreateFromSignedFile(filename))
                {
                    return new X509Certificate2(cert);
                }
            }

            // ReSharper disable once EmptyGeneralCatchClause - file was validated before call
            catch
            {
                return null;
            }
        }
    }
}
