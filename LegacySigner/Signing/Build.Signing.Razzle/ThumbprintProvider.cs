// ----------------------------------------------------------------------------------------
// <copyright file="ThumbprintProvider.cs" company="Microsoft">
// Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Signing.Razzle
{
    using Microsoft.Build.Signing.Razzle.Properties;
    using Microsoft.Internal.Windows.Tools.Build.Utilities;
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Security.Cryptography;
    using System.Security.Cryptography.X509Certificates;

    /// <summary>
    /// Provides thumbprint from store.
    /// </summary>
    public sealed class ThumbprintProvider : IThumbprintProvider
    {
        private ICertificateFileAndStoreWrapper CertificateFileAndStoreWrapper { get; }

        public ThumbprintProvider(ICertificateFileAndStoreWrapper certWrapper)
        {
            CertificateFileAndStoreWrapper = certWrapper;
        }

        /// <summary>
        /// Gets the thumbprint from store.
        /// </summary>
        /// <param name="subjectName">Subject from checked-in certificate *.xml file</param>
        /// <param name="enhancedKeyUsages">Ekus from checked-in certificate file</param>
        /// <param name="validOnly">check only valid certificates</param>
        /// <returns>
        /// Thumbprint from certificate matching the subject and ekus, false otherwise.
        /// </returns>
        public string GetTestCertThumbprint(string subjectName, ICollection<EnhancedKeyUsage> enhancedKeyUsages, bool validOnly = true)
        {
            HashSet<string> ekus = enhancedKeyUsages.Select(eku => eku.Value).ToHashSet();

            X509Certificate2Collection storeCerts = CertificateFileAndStoreWrapper.GetCertificateCollectionFromStore(StoreName.My.ToString(), StoreLocation.CurrentUser);
            //Find certs matching subject name.Last argument to find returns only valid certs when set to true. 
            X509Certificate2Collection matchingSubjectCerts = (X509Certificate2Collection)storeCerts.Find(X509FindType.FindBySubjectDistinguishedName, subjectName, validOnly);

            var matchingEkuCerts = new List<X509Certificate2>();
            
            int min = Int32.MaxValue;

            //Find certs with least excess Ekus.
            // For Example
            // SN=A, EKUs=Cs,Store,Appx,WP
            // SN=A, EKUs=Cs,Store,Appx.WP,Arm
            // SN=B, EKUs=Cs,Hal,OEM,Crit
            // SN=B, EKUs=Cs,Hal,OEM,Crit,Alpha,Vsix,Arm
            // Lets say the EKU requirement is SN=B and EKUs=Cs, you first find 3&4 with the SN=B, then 3 most closely matches because it has the "least" excess EKUs.
            for (int i = 0; i < matchingSubjectCerts.Count; i++)
            { 
                var storeCertEkus = matchingSubjectCerts[i].Extensions
                                    .Cast<X509Extension>()
                                    .Where(e => e.Oid.FriendlyName == "Enhanced Key Usage")
                                    .Cast<X509EnhancedKeyUsageExtension>()
                                    .Select(ekue => ekue.EnhancedKeyUsages)
                                    .Cast<OidCollection>()
                                    .SelectMany(oid => oid.Cast<Oid>().Select(o => o.Value))
                                    .ToHashSet();

                // Add certs from store with EKUs matching argument ekus and skip any we don't recognize.
                if (ekus.All(s => storeCertEkus.Contains(s)))
                {
                    if (storeCertEkus.Count < min)
                    {
                        matchingEkuCerts.Clear();
                        matchingEkuCerts.Add(matchingSubjectCerts[i]);
                    }
                    else if(storeCertEkus.Count == min)
                    {
                        matchingEkuCerts.Add(matchingSubjectCerts[i]);
                    }
                    min = Math.Min(min, storeCertEkus.Count);
                }
            }
            // Sort store certs and return cert with most valid not after date.
            return (matchingEkuCerts.OrderByDescending(cert => cert.NotAfter).FirstOrDefault()?.Thumbprint);
        }

        /// <summary>
        /// Gets the thumbprint of the specified certificate.
        /// </summary>
        /// <param name="certificateDetails">A CertificateInfo that specifies the certificate to check.</param>
        /// <returns>The thumbprint.</returns>
        public string GetThumbprintFromObjectRootFileOrCertStore(CertificateInfo certInfo, bool validOnly = true)
        {
            var thumbprintsFolderPath = Environment.ExpandEnvironmentVariables(Settings.Default.ThumbprintsFolderPath);
            var filePath = LongPath.Combine(thumbprintsFolderPath, SignTool.GetThumbprintFileName(certInfo));
            return GetThumbprintFromObjectRootFileOrCertStore(certInfo, filePath, validOnly);
        }

        /// <summary>
        /// Gets the thumbprint of the specified certificate.
        /// </summary>
        /// <param name="certificateDetails">A CertificateInfo that specifies the certificate to check.</param>
        /// <param name="filePath">A specific file to check for cached thumbprint information.</param>
        /// <returns>The thumbprint.</returns>
        public string GetThumbprintFromObjectRootFileOrCertStore(CertificateInfo certInfo, string filePath, bool validOnly)
        {
            if (LongFile.Exists(filePath))
            {
                return LongFile.ReadAllText(filePath).Trim();
            }
            else
            {
                return GetTestCertThumbprint(certInfo.Subject.ToString(), certInfo.Ekus, validOnly);
            }
        }
    }
}
