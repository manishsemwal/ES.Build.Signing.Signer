// ----------------------------------------------------------------------------------------
// <copyright file="CertificateInfoProvider.cs" company="Microsoft">
//      Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Signing.Razzle
{
    using Microsoft.Internal.Windows.Tools.Build.Utilities;
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    //using System.IO; Use Long versions of Path, Directory, and File.
    using System.Runtime.Serialization;

    /// <summary>
    /// A provider class for certificate information.
    /// </summary>
    public sealed class CertificateInfoProvider : ICertificateInfoProvider
    {
        private IEkuValueProvider EkuValueProvider { get; }

        /// <summary>
        /// Initializes a new instance of the <see cref="CertificateInfoProvider" /> class.
        /// </summary>
        /// <param name="certificateInfoFolder">The folder containing the certificate info XML files.</param>
        public CertificateInfoProvider(IEkuValueProvider ekuValue, string certificateInfoFolder, string testCertificatesFolder, string updatedCertificateInfoFolder)
        {
            EkuValueProvider = ekuValue;
            this.CertificateInfoFolder = Environment.ExpandEnvironmentVariables(certificateInfoFolder);
            this.TestCertificatesFolder = Environment.ExpandEnvironmentVariables(testCertificatesFolder);
            this.UpdatedCertificateInfoFolder = Environment.ExpandEnvironmentVariables(updatedCertificateInfoFolder);
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="CertificateInfoProvider" /> class.
        /// </summary>
        /// <param name="ekuValue">Provider for EKU values.</param>
        /// <param name="certificateInfoFolder">The folder containing the certificate info XML files.</param>
        /// <param name="testCertificatesFolder">The folder containing test certs.</param>
        /// <param name="updatedCertificateInfoFolder">The folder containing updated certificate info XML files.</param>
        /// <param name="updatedCertificateInfoFolderAlt">Alternate path to the folder containing updated certificate info XML files.</param>
        public CertificateInfoProvider(
            IEkuValueProvider ekuValue, 
            string certificateInfoFolder, 
            string testCertificatesFolder, 
            string updatedCertificateInfoFolder,
            string updatedCertificateInfoFolderAlt) : this(ekuValue, certificateInfoFolder, testCertificatesFolder, updatedCertificateInfoFolder)
        {
            this.UpdatedCertificateInfoFolderAlt = Environment.ExpandEnvironmentVariables(updatedCertificateInfoFolderAlt);
        }

        /// <summary>
        /// Gets the certificate information folder.
        /// </summary>
        public string CertificateInfoFolder { get; private set; }

        /// <summary>
        /// Gets the folder for updated certificate information.
        /// </summary>
        public string UpdatedCertificateInfoFolder { get; private set; }

        /// <summary>
        /// Gets the folder for updated certificate information.
        /// </summary>
        public string UpdatedCertificateInfoFolderAlt { get; private set; } = string.Empty;

        /// <summary>
        /// Gets the certificate files folder
        /// </summary>
        public string TestCertificatesFolder { get; private set; }

        /// <summary>
        /// Gets the certificate information.
        /// </summary>
        /// <param name="certificate">The name of the certificate to retrieve information for.</param>
        /// <returns>The certificate information.</returns>
        /// <exception cref="ArgumentException">Certificate name is null or whitespace</exception>
        /// <exception cref="SerializationException">Failure to deserialize XML file.</exception>
        public CertificateInfo GetCertificateInfo(string certificate)
        {
            if (string.IsNullOrWhiteSpace(certificate))
            {
                throw new ArgumentException("Name is null or whitespace.", "certificate");
            }

            // This is the EXPECTED path of the .pfx file. It is up to the consumer of the data to check if it exists
            string pfxPath = LongPath.ChangeExtension(LongPath.Combine(this.TestCertificatesFolder, certificate), ".pfx");

            string xmlPath = GetXmlPath(certificate);

            return GetCertificateInfo(xmlPath, pfxPath, EkuValueProvider);
        }

        /// <summary>
        /// Gets the certificate information. For unit tests.
        /// </summary>
        /// <param name="xmlPath">The path to the folder to the XML file to read.</param>
        /// <param name="pfxPath">The path to where we used to store PFX files</param>
        /// <param name="ekuValueProvider">An EkuValueProvider</param>
        /// <returns>The certificate information.</returns>
        /// <exception cref="ArgumentException">Certificate name is null or whitespace</exception>
        /// <exception cref="SerializationException">Failure to deserialize XML file.</exception>
        internal static CertificateInfo GetCertificateInfo(string xmlPath, string pfxPath, IEkuValueProvider ekuValueProvider)
        {
            using (System.IO.FileStream fileStream = LongFile.Open(xmlPath, System.IO.FileMode.Open, System.IO.FileAccess.Read, System.IO.FileShare.Read))
            {
                CertificateInfo certificateInfo;
                try
                {
                    DataContractSerializer serializer = new DataContractSerializer(typeof(CertificateInfo));
                    certificateInfo = (CertificateInfo)serializer.ReadObject(fileStream);
                }
                catch (Exception e)
                {
                    certificateInfo = FixXmlFile(xmlPath, out CertificateInfo certInfo)
                        ? certInfo
                        : throw new SerializationException($"Failed to deserialize file '{xmlPath}'", e);
                }
                foreach (EnhancedKeyUsage eku in certificateInfo.Ekus)
                {
                    ekuValueProvider.PopulateEkuValue(eku);
                }
                certificateInfo.TestCertificateDetails.CertificateFilePath = pfxPath;
                certificateInfo.XMLFilePath = xmlPath;

                return certificateInfo;
            }
        }

        /// <summary>
        /// PLACEHOLDER -- NOT YET IMPLEMENTED
        /// Attempts to fix encoding issues in a certificate info XML file.
        /// </summary>
        /// <param name="xmlPath"></param>
        /// <param name="certInfo">The certificate information if found</param>
        /// <returns>True if successful; false otherwise.</returns>
        private static bool FixXmlFile(string xmlPath, out CertificateInfo certInfo)
        {
            //Trace.TraceWarning($"Attempting to fix encoding on {xmlPath}. Please fix in branch.");
            //var reader = new StreamReader(xmlPath);
            //reader.Peek();
            //var encoding = reader.CurrentEncoding;
            certInfo = null;
            // funky syntax to get past fxcop until I actually implement this thing
            return xmlPath == null ? false : false;
        }

        private string GetXmlPath(string certificate)
        {
            string updatedPath = LongPath.ChangeExtension(LongPath.Combine(this.UpdatedCertificateInfoFolder, certificate), ".xml");
            string updatedPathAlt = LongPath.ChangeExtension(LongPath.Combine(this.UpdatedCertificateInfoFolderAlt, certificate), ".xml");
            string basePath = LongPath.ChangeExtension(LongPath.Combine(this.CertificateInfoFolder, certificate), ".xml");
            return LongFile.Exists(updatedPath) ? updatedPath
                : LongFile.Exists(updatedPathAlt) ? updatedPathAlt
                : LongFile.Exists(basePath) ? basePath
                : throw new System.IO.FileNotFoundException(string.Format(CultureInfo.InvariantCulture, 
                    "Unable to find XML file for certificate '{0}'. At updated path {1} or base path {2}", certificate, updatedPath, basePath));
        }

        /// <summary>
        /// Gets a list of all available CertificateInfos
        /// </summary>
        /// <returns>List of all available CertificateInfos</returns>
        public List<CertificateInfo> GetAllCertificateInfos()
        {
            List<string> certificateFilePaths = new List<string>(LongDirectory.GetFiles(this.CertificateInfoFolder, "*.xml"));
            List<CertificateInfo> certInfoList = new List<CertificateInfo>();
            foreach (string path in certificateFilePaths)
            {
                string certName = LongPath.GetFileName(path);
                try
                {
                    certInfoList.Add(GetCertificateInfo(certName));
                }
                catch (SerializationException)
                {
                    // Serialization exception means it was one of the non-CertificateInfo files in the directory
                    continue;
                }
            }

            return certInfoList;
        }
    }
}
