// ----------------------------------------------------------------------------------------
// <copyright file="OfficialBuildBootstrapFunctions.cs" company="Microsoft">
//      Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Signing
{
    using Microsoft.Internal.Windows.Tools.Build.Utilities;
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.Linq;
    using System.Security.Cryptography.X509Certificates;

    /// <summary>
    /// A class defining the functions used in OfficialBuildBootstrap
    /// </summary>
    public class OfficialBuildBootstrapFunctions
    {
        private ILoadedCertificateInfoProvider LoadedCertificateInfoProvider { get; }
        private ICertificateFileAndStoreWrapper CertificateFileAndStoreWrapper { get; }

        public OfficialBuildBootstrapFunctions(
            ILoadedCertificateInfoProvider loadedInfoProvider,
            ICertificateFileAndStoreWrapper certWrapper)
        {
            LoadedCertificateInfoProvider = loadedInfoProvider;
            CertificateFileAndStoreWrapper = certWrapper;
        }

        /// <summary>
        /// Emit information about when the certificates are expiring
        /// </summary>
        public void DumpCertificateExpirationDetails()
        {
            // Build the Dictionary
            Dictionary<string, Dictionary<string, X509Certificate2Collection>> certTypeDictionary = new Dictionary<string, Dictionary<string, X509Certificate2Collection>>
            {
                {"Root",  GetRootCertificateDictionary()},
                {"Intermediate", GetIntermediateCertificateDictionary()},
                {"Test", GetTestCertificateDictionary() },
            };

            Trace.TraceInformation("Certificate Expiration Information");

            // Iterate over each CertificateType
            foreach (var certTypePair in certTypeDictionary)
            {
                string certType = certTypePair.Key;
                Trace.TraceInformation($"'{certType}' Certificates");

                Dictionary<string, X509Certificate2Collection> certFilePathDictionary = certTypePair.Value;
                // Iterate over each FilePath,X509Certificate2Collection pair
                foreach (var certFilePathPair in certFilePathDictionary)
                {
                    string filePath = certFilePathPair.Key;
                    X509Certificate2Collection certCollection = certFilePathPair.Value;

                    // Emit the telemetry for each certificate in the collection
                    foreach (X509Certificate2 cert in certCollection)
                    {
                        Trace.TraceInformation(FormattableString.Invariant($"Thumbprint: '{cert.Thumbprint}' | Expiration: '{cert.NotAfter}' | FilePath: '{filePath}'"));
                    }
                }
            }
        }

        /// <summary>
        /// Gets the dictionary for the root-certificates
        /// </summary>
        public Dictionary<string, X509Certificate2Collection> GetRootCertificateDictionary()
        {
            List<LoadedCertificateInfo> rootCertInfos = LoadedCertificateInfoProvider.GetLoadedCertificateInfosForRootCertificates();
            return GetCertificateDictionaryUsingCertInfos(rootCertInfos);
        }

        /// <summary>
        /// Gets the dictionary for the intermediate-certificates
        /// </summary>
        public Dictionary<string, X509Certificate2Collection> GetIntermediateCertificateDictionary()
        {
            List<LoadedCertificateInfo> interCertInfos = LoadedCertificateInfoProvider.GetLoadedCertificateInfosForIntermediateCertificates();
            return GetCertificateDictionaryUsingCertInfos(interCertInfos);
        }

        /// <summary>
        /// Gets the dictionary for the test-certificates
        /// </summary>
        public Dictionary<string, X509Certificate2Collection> GetTestCertificateDictionary()
        {
            List<LoadedCertificateInfo> testCertInfos = LoadedCertificateInfoProvider.GetLoadedCertificateInfosForTestCertificates();

            // Remove TestCertificates without thumbprints. These do not have accompanying .pfx files yet so they aren't installed
            testCertInfos.RemoveAll(x => string.IsNullOrEmpty(x.Thumbprint));

            return GetCertificateDictionaryUsingCertInfos(testCertInfos);
        }

        /// <summary>
        /// Builds a dictionary of certificates using their certinfos
        /// </summary>
        /// <param name="certInfos">CertInfos to use for dictionary entries</param>
        public Dictionary<string, X509Certificate2Collection> GetCertificateDictionaryUsingCertInfos(List<LoadedCertificateInfo> certInfos)
        {
            var StoreCertDictionary = new Dictionary<Tuple<StoreName, StoreLocation>, X509Certificate2Collection>();
            var toReturn = new Dictionary<string, X509Certificate2Collection>();

            foreach(LoadedCertificateInfo certInfo in certInfos)
            {
                if(!StoreCertDictionary.ContainsKey(certInfo.StorePair))
                {
                    StoreCertDictionary[certInfo.StorePair] = CertificateFileAndStoreWrapper.GetCertificateCollectionFromStore(certInfo.StoreName.ToString(), certInfo.StoreLocation);
                }
                if(!toReturn.ContainsKey(certInfo.CertificatePath))
                {
                    toReturn[certInfo.CertificatePath] = new X509Certificate2Collection();
                }

                X509Certificate2Collection foundCertificate = StoreCertDictionary[certInfo.StorePair].Find(X509FindType.FindByThumbprint, certInfo.Thumbprint, false);
                if(foundCertificate.Count != 0)
                {
                    toReturn[certInfo.CertificatePath].Add(foundCertificate[0]);
                }
            }

            return toReturn;
        }
    }
}