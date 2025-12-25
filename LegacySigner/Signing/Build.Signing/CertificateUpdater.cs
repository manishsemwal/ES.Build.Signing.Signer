// <copyright file="CertificateUpdater.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>


namespace Microsoft.Build.Signing
{
    using Internal.Windows.Tools.Build.Utilities;
    using Properties;
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.Globalization;
    using System.Linq;
    using System.Security.Cryptography.X509Certificates;
    using Newtonsoft.Json;
    using System.Xml.Linq;
    using System.Xml;
    using Common.OsgTools;
    using System.IO;

    /// <summary>
    /// A class defining a certificate updater.
    /// </summary>
    public class CertificateUpdater
    {
        private const string INFFilesDirectoryName = "INF-Files";
        private const string REQFilesDirectoryName = "REQ-Files";
        private const string ECCFilesDirectoryName = "ECC";
        private const string CheckedInCertificatesFriendlyNameTag = "-CIC";
        private const string INFFileExtension = ".inf";
        private const string CertificateRequestFileExtension = ".req";
        private const string PkitaCertificatesFileExtension = ".cer";

        private ITestCertificatePasswordProvider TestCertificatePasswordProvider { get; }
        private ICertificateFileAndStoreWrapper CertificateFileAndStoreWrapper { get; }
        private ICertificateInfoProvider CertificateInfoProvider { get; }
        private IProcessExecutor ProcessExecutor { get; }

        public CertificateUpdater(
            ITestCertificatePasswordProvider passwordProvider,
            ICertificateFileAndStoreWrapper certWrapper,
            ICertificateInfoProvider certInfoProvider,
            IProcessExecutor processExec)
        {
            TestCertificatePasswordProvider = passwordProvider;
            CertificateFileAndStoreWrapper = certWrapper;
            CertificateInfoProvider = certInfoProvider;
            ProcessExecutor = processExec;
        }

        /// <summary>
        /// Generates the certificate request files at the given location
        /// </summary>
        /// <param name="targetDirectory">Directory the certificate request files will be created at</param>
        public void GenerateCertificateRequests(string targetDirectory)
        {
            // Check that the directory exists
            if (!LongDirectory.Exists(targetDirectory))
            {
                throw new ArgumentException(string.Format(CultureInfo.InvariantCulture, "Directory \"{0}\" does not exist", targetDirectory));
            }

            // Set the paths to the directories that will hold the .inf and .req files
            string infFilesDirectory = LongPath.Combine(targetDirectory, INFFilesDirectoryName);
            string reqFilesDirectory = LongPath.Combine(targetDirectory, REQFilesDirectoryName);

            // Setup the directories where the request files will go
            SetupRequestFilesDirectories(infFilesDirectory, reqFilesDirectory);

            // Generate the .inf files
            GenerateINFFiles(infFilesDirectory);

            // Generate the .req files
            GenerateREQFiles(infFilesDirectory, reqFilesDirectory);

            Trace.TraceInformation(string.Format(CultureInfo.InvariantCulture, "\nGeneration Successful. Request files can be found at \"{0}\"", reqFilesDirectory));
        }

        /// <summary>
        /// Updates the test-certificates with the files at the given location
        /// </summary>
        /// <param name="cerFilesDirectory">Directory containing certificate files</param>
        public void UpdateCertificateFiles(string cerFilesDirectory)
        {
            // Check if the input directory exists
            if (!LongDirectory.Exists(cerFilesDirectory))
            {
                throw new ArgumentException(string.Format(CultureInfo.InvariantCulture, "Directory \"{0}\" does not exist", cerFilesDirectory));
            }

            // Check if there are any certificate files in it
            string cerFilesSearchPattern = LongPath.ChangeExtension("*.", PkitaCertificatesFileExtension);
            List<string> cerFilePaths = LongDirectory.GetFiles(cerFilesDirectory, cerFilesSearchPattern).ToList();
            if (!cerFilePaths.Any())
            {
                throw new FileNotFoundException(string.Format(CultureInfo.InvariantCulture, "No certificate ({0}) files found in \"{1}\"", PkitaCertificatesFileExtension, cerFilesDirectory));
            }

            // Import the certificate files and add them to a list to know which to export later
            var importDictionary = new Dictionary<string, X509Certificate2>();
            foreach (string cerFilePath in cerFilePaths)
            {
                X509Certificate2 cert = CertificateFileAndStoreWrapper.GetCertificateFromFile(cerFilePath, null);
                X509Certificate2Collection certCollection = new X509Certificate2Collection { cert };

                CertificateFileAndStoreWrapper.InstallCertificates(certCollection, StoreName.My, StoreLocation.CurrentUser);

                // PKITA returns the public cert with the name of the req file but adding -SR <request#> so to get the
                // certificate name back we just remove everything starting at -SR.  If this does not get a scenario
                // name back then The call to GetCertificateInfo will fail
                var certName = LongPath.GetFileNameWithoutExtension(cerFilePath);
                var indexOfSr = certName.IndexOf("-SR", StringComparison.OrdinalIgnoreCase);
                indexOfSr = (indexOfSr > 0) ? indexOfSr : certName.Length; // In case the -SR has already been stripped off...
                certName = certName.Substring(0, indexOfSr);
                importDictionary.Add(certName, cert);
            }

            // Now export the certificates and update the thumbprints
            foreach (var importItem in importDictionary)
            {
                string certName = importItem.Key;
                X509Certificate2 certFile = importItem.Value;
                string certThumbprint = certFile.Thumbprint;

                // If this fails check the code above to resolve scneario name for .cer files is functioning as intended.  PKITA
                // has changed without notice before.
                CertificateInfo certInfo = CertificateInfoProvider.GetCertificateInfo(certName);

                string pfxFilePath = Environment.ExpandEnvironmentVariables(certInfo.TestCertificateDetails.CertificateFilePath);

                // Run RepairStore to ensure the private key is attached
                CertificateRepairstore(certThumbprint);

                // Export the certificate file
                ExportPFXFile(certThumbprint, pfxFilePath);

                // Update the thumbprint in the CertificateInfo XML file
                UpdateCertificateInfoXMLFile(certInfo.XMLFilePath, certThumbprint);
            }
        }

        internal static void UpdateCertificateInfoXMLFile(string certXMLPath, string certThumbprint)
        {
            // Update the xml document with the new thumbprint
            // This is done using xdocuments to preserve comments in the file that would be deleted if the serializer was used
            XDocument doc = XDocument.Load(certXMLPath);
            XNamespace ns = doc.Root.GetDefaultNamespace();
            XElement thumbprint = doc.Root.Element(ns + "TestCertificateDetails").Element(ns + "Thumbprint");
            thumbprint.Value = certThumbprint;
            XmlWriterSettings xws = new XmlWriterSettings { OmitXmlDeclaration = true, Indent = true };
            using (XmlWriter xw = XmlWriter.Create(certXMLPath, xws))
            {
                doc.Save(xw);
            }
        }

        /// <summary>
        /// Setup the directories that will hold the request files by deleting the existing directories (if needed) and then creating them
        /// </summary>
        internal static void SetupRequestFilesDirectories(string infFilesDirectory, string reqFilesDirectory)
        {
            if (LongDirectory.Exists(infFilesDirectory))
            {
                LongDirectory.Delete(infFilesDirectory, true);
            }
            LongDirectory.CreateDirectory(infFilesDirectory);
            LongDirectory.CreateDirectory(LongPath.Combine(infFilesDirectory, ECCFilesDirectoryName));

            if (LongDirectory.Exists(reqFilesDirectory))
            {
                LongDirectory.Delete(reqFilesDirectory, true);
            }
            LongDirectory.CreateDirectory(reqFilesDirectory);
            LongDirectory.CreateDirectory(LongPath.Combine(reqFilesDirectory, ECCFilesDirectoryName));
        }

        /// <summary>
        /// Creates the .inf file for each certificate
        /// </summary>
        internal void GenerateINFFiles(string infFilesDirectory)
        {
            List<CertificateInfo> toGenerate = CertificateInfoProvider.GetAllCertificateInfos();
            string eccInfFilesDirectory = Path.Combine(infFilesDirectory, "ECC");
            foreach (CertificateInfo certInfo in toGenerate)
            {
                // Skip making files for certificates not updated with PKITA
                if (certInfo.TestCertificateDetails.UpdateMethod != UpdateMethod.PKITA)
                {
                    continue;
                }

                string certificateName = LongPath.GetFileNameWithoutExtension(certInfo.TestCertificateDetails.CertificateFilePath);
                string infFilePath = LongPath.Combine(infFilesDirectory, LongPath.ChangeExtension(certificateName, INFFileExtension));
                if (certInfo.AlgorithmType == AlgorithmType.Ecc)
                {
                    infFilePath = LongPath.Combine(eccInfFilesDirectory, LongPath.ChangeExtension(certificateName, INFFileExtension));
                }

                CreateINFFile(certInfo, infFilePath);
            }
        }

        /// <summary>
        /// Converts the <see cref="AlgorithmType"/> to a string compatible with INF formatting
        /// </summary>
        /// <param name="type">The algorithm type in the <see cref="CertificateInfo"/></param>
        /// <returns>An INF-compatible alogrithm string</returns>
        private static string AlgorithmTypeToInfFormat(AlgorithmType type)
        {
            switch (type)
            {
                case AlgorithmType.Ecc:
                case AlgorithmType.Sha2:
                    return "Sha256";
                default:
                    return type.ToString();
            }
        }

        /// <summary>
        /// Creates the .inf file for the given certificate at the given location
        /// </summary>
        /// <param name="certInfo">Certificate to create the .inf for</param>
        /// <param name="infFilepath">Path to where the .inf should be created</param>
        private static void CreateINFFile(CertificateInfo certInfo, string infFilepath)
        {
            // gather inf parameters
            string subject = certInfo.Subject?.ToString();
            string hashAlgorithm = AlgorithmTypeToInfFormat(certInfo.AlgorithmType);
            string keyAlgorithm = (certInfo.AlgorithmType == AlgorithmType.Ecc) ? "ECDSA_P256" : string.Empty;

            // if keyAlgorithm is empty we want to set this to blank so it isn't included as its optional
            string keyAlgorithmLine = (string.IsNullOrWhiteSpace(keyAlgorithm)) ? "" :
                FormattableString.Invariant($"{Environment.NewLine}KeyAlgorithm = {keyAlgorithm}");

            // The friendly name is used to store the certificate name, and the -CIC tag marks it as a checked-in-certificate
            string friendlyName = LongPath.GetFileNameWithoutExtension(certInfo.TestCertificateDetails.CertificateFilePath);
            friendlyName += CheckedInCertificatesFriendlyNameTag;

            string providerName = (certInfo.AlgorithmType == AlgorithmType.Ecc) ?
                "Microsoft Software Key Storage Provider" :
                "Microsoft Enhanced Cryptographic Provider v1.0";

            // typically key length is going to be 2048, except for ECC algorithms and predefined cases.
            int keyLength = (certInfo.AlgorithmType == AlgorithmType.Ecc) ? 256 : certInfo.KeyLength;
            if(keyLength == 0)
            {
                keyLength = 2048;
            }

            string ekuBlock = String.Join(
                Environment.NewLine,
                certInfo.Ekus.Select(eku => FormattableString.Invariant($"OID = {eku.Value}"))
            );

            string certificateTemplate = certInfo.TemplateName;

            // build the inf content
            string infContent =
                FormattableString.Invariant($"[NewRequest]{Environment.NewLine}") +
                FormattableString.Invariant($"Subject = \"{subject}\"{Environment.NewLine}") +
                FormattableString.Invariant($"HashAlgorithm = {hashAlgorithm}{keyAlgorithmLine}{Environment.NewLine}") +
                FormattableString.Invariant($"FriendlyName = \"{friendlyName}\"{Environment.NewLine}") +
                FormattableString.Invariant($"ProviderName = \"{providerName}\"{Environment.NewLine}") +
                FormattableString.Invariant($"ProviderType = 12{Environment.NewLine}") +
                FormattableString.Invariant($"KeyLength = {keyLength}{Environment.NewLine}") +
                FormattableString.Invariant($"KeySpec = 0x2{Environment.NewLine}") +
                FormattableString.Invariant($"KeyUsage = 0x80{Environment.NewLine}") +
                FormattableString.Invariant($"Exportable = TRUE{Environment.NewLine}") +
                FormattableString.Invariant($"RequestType = PKCS10{Environment.NewLine}") +
                Environment.NewLine +
                FormattableString.Invariant($"[EnhancedKeyUsageExtension]{Environment.NewLine}") +
                FormattableString.Invariant($"{ekuBlock}");

            // append certificate template if any
            if (!string.IsNullOrWhiteSpace(certificateTemplate))
            {
                infContent +=
                    FormattableString.Invariant($"{Environment.NewLine}{Environment.NewLine}") +
                    FormattableString.Invariant($"[RequestAttributes]{Environment.NewLine}") +
                    FormattableString.Invariant($"CertificateTemplate = \"{certificateTemplate}\"");
            }

            // write content to disk
            using (System.IO.StreamWriter sw = new System.IO.StreamWriter(infFilepath, false))
            {
                sw.Write(infContent);
            }
        }

        /// <summary>
        /// Use certreq command to create the .req files that will be given to PKITA
        /// </summary>
        internal void GenerateREQFiles(string infFilesDirectory, string reqFilesDirectory)
        {
            // Each .inf file will get a .req file
            List<string> infFileList = LongDirectory.GetFiles(infFilesDirectory, searchOption: SearchOption.AllDirectories).ToList();

            foreach (string infFile in infFileList)
            {
                // Create the path to the req file
                string reqFile = infFile.Replace(infFilesDirectory, reqFilesDirectory);
                reqFile = LongPath.ChangeExtension(reqFile, CertificateRequestFileExtension);

                // Run certreq command
                string arguments = string.Format(CultureInfo.InvariantCulture, "-new -policyserver ldap: \"{0}\" \"{1}\"", infFile, reqFile);
                ProcessResult result = ProcessExecutor.Execute(Tracer.TraceInformation, "certreq.exe", arguments);

                // Throw an exception if the command failed
                if (!result.Succeeded)
                {
                    throw new CommandException(string.Format(CultureInfo.InvariantCulture, "Certreq command failed for file \"{0}\"", reqFile));
                }
                // Throw an exception if the command succeeded, but the file can't be found
                if (!LongFile.Exists(reqFile))
                {
                    throw new System.IO.FileNotFoundException(string.Format(CultureInfo.InvariantCulture, "{0} file \"{1}\" could not be found after successful Certreq command", CertificateRequestFileExtension, reqFile));
                }
            }
        }

        /// <summary>
        /// Runs the Repairstore command agains the certificate with the given thumbprint
        /// Repairstore makes sure the private key is attached to the certificate
        /// </summary>
        /// <param name="certThumbprint">Thumbprint of the certificate to repair</param>
        internal void CertificateRepairstore(string certThumbprint)
        {
            string arguments = string.Format(CultureInfo.InvariantCulture, "-repairstore -user My \"{0}\"", certThumbprint);
            ProcessResult result = ProcessExecutor.Execute(Tracer.TraceInformation, "certutil", arguments);

            // Throw an exception if the command failed
            if (!result.Succeeded)
            {
                throw new CommandException(string.Format(CultureInfo.InvariantCulture, "Certutil Repairstore command failed for certificate with thumbprint \"{0}\"", certThumbprint));
            }
        }

        /// <summary>
        /// Uses the ExportPFX certutil command to export the installed certificate with the given thumbprint to the given filepath
        /// </summary>
        /// <param name="certThumbprint">Thumbprint of the installed certificate</param>
        /// <param name="pfxFilepath">Path to where the .pfx file will be exported to</param>
        internal void ExportPFXFile(string certThumbprint, string pfxFilepath)
        {
            // Delete the old .pfx if it already exists
            if (LongFile.Exists(pfxFilepath))
            {
                LongFile.Delete(pfxFilepath);
            }

            string arguments = string.Format(CultureInfo.InvariantCulture, "-exportpfx -user -protectto \"{0}\" -p \"{1}\" {2} \"{3}\"", Settings.Default.CertificateADGroups, TestCertificatePasswordProvider.GetPassword(StoreName.My.ToString()), certThumbprint, pfxFilepath);
            ProcessResult result = ProcessExecutor.Execute(Tracer.TraceInformation, "certutil", arguments);

            // Throw an exception if the command failed
            if (!result.Succeeded)
            {
                throw new CommandException(string.Format(CultureInfo.InvariantCulture, "Certutil ExportPFX command failed for file \"{0}\"", pfxFilepath));
            }
            // Throw an exception if the command succeeded, but the file can't be found
            if (!LongFile.Exists(pfxFilepath))
            {
                throw new System.IO.FileNotFoundException(string.Format(CultureInfo.InvariantCulture, ".pfx file \"{0}\" could not be found after successful ExportPFX command", pfxFilepath));
            }
        }
    }
}