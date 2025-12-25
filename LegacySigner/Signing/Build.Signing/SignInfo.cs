// <copyright file="SignInfo.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace Microsoft.Build.Signing
{
    using System;
    using System.Diagnostics;
    //using System.IO; Use Long versions of Path, Directory, and File
    using System.Runtime.Serialization;
    using System.Security.Cryptography;
    using Microsoft.Build.Signing.Properties;
    using Microsoft.Internal.Windows.Tools.Build.Utilities;
    using System.Globalization;

    /// <summary>
    /// SignInfo class and data file
    /// </summary>
    [DataContract]
    public class SignInfo : IEquatable<SignInfo>
    {
        /// <summary>
        /// Constructor for unit tests
        /// </summary>
        /// <param name="fileName">The file name.</param>
        public SignInfo(string fileName) => FileName = fileName;

        /// <summary>
        /// Constructor for unit tests
        /// </summary>
        /// <param name="fileName">The file name.</param>
        /// <param name="binaryIdHash">A placeholder string to set the BinaryIdHash value with.</param>
        public SignInfo(string fileName, string binaryIdHash)
        {
            FileName = fileName;
            BinaryIdHash = binaryIdHash;
        }

        /// <summary>
        /// Constructor for TestSignInfoFactoryProvider
        /// </summary>
        public SignInfo(
            string fileName,
            string binaryIdOverride,
            string codeAuthorization,
            string scenarioName,
            SigningType signingType)
        {
            FileName = fileName;
            BinaryId = binaryIdOverride;
            CodeAuthorization = codeAuthorization;
            SigningScenario = scenarioName;
            SigningType = signingType;
        }

        /// <summary>
        /// Constructor used by SignInfoFactory
        /// </summary>
        /// <param name="fileName">Name of file signinfo is for</param>
        /// <param name="binaryId">binaryId string used to generate hash</param>
        /// <param name="codeAuthorization">Code Authorization string</param>
        /// <param name="scenarioName">Signing scenario named used to sign this file</param>
        /// <param name="signingType">SigningType used for this signing operation</param>
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA2204", Justification = "_BuildArch is a particular environment variable")]
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Globalization", "CA1308", Justification = "Changing BinaryId calculation to use ToUpper is a breaking change")]
        public SignInfo(
            string fileName,
            bool embedBinaryId,
            string binaryIdOverride,
            string codeAuthorization,
            string scenarioName,
            SigningType signingType,
            IRelativePathProvider pathProvider)
        {
            if (fileName == null)
            {
                throw new ArgumentNullException(nameof(fileName));
            }

            FileName = fileName;

            // Generate a signinfo file name that doesn't change
            string expandedSignInfoPublishPath = GetSignInfoPublishPath();

            // make the relative path all lower case as we want to be able to handle varied casing
            // as the windows filesystem does casing
            string relativePath = pathProvider.RelativePath(fileName, false);

            // Filename should end in .signinfo
            relativePath += ".signinfo";

            // Merge into final filename
            SignInfoFileName = LongPath.Combine(expandedSignInfoPublishPath, relativePath);

            // Disable if we've been asked to by setting all variables to empty string
            if (!embedBinaryId)
            {
                CodeAuthorization = string.Empty;
                BinaryId = string.Empty;
                BinaryIdHash = string.Empty;
                SigningScenario = "strongname";
                SigningType = signingType;
            }
            // for certain file types we never need to generate BinaryId as it can never be used in a platform manifest
            else if (Settings.Default.ExcludeSignInfoExtensions.Contains(LongPath.GetExtension(fileName)))
            {
                Trace.TraceInformation("Not writing signinfo file due to excluded extensions for file {0}",
                    fileName);
                CodeAuthorization = string.Empty;
                BinaryId = string.Empty;
                BinaryIdHash = string.Empty;
            }
            else
            {
                if (!string.IsNullOrEmpty(binaryIdOverride))
                {
                    BinaryId = binaryIdOverride;
                }
                // If we are building an official build or we are building under BuildXL produce binaryid
                else if (!string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("OFFICIAL_BUILD_MACHINE")) ||
                    !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("BUILDINGINDATT")))
                {
                    string arch = Environment.GetEnvironmentVariable("_BuildArch");
                    if(string.IsNullOrEmpty(arch))
                    {
                        throw new System.IO.InvalidDataException("_BuildArch must be a valid environment variable");
                    }

                    // On an official build use the relative path of the file to _NTTREE.  If the path is not
                    // relative to _NTTREE then
                    BinaryId = arch + pathProvider.RelativePath(fileName, true).ToLower(CultureInfo.InvariantCulture);
                }
                else
                {
                    // On test builds or non-official builds use this value
                    BinaryId = "DebugFileId";
                }

                BinaryIdHash = ComputeBinaryIDHash(BinaryId);

                CodeAuthorization = string.IsNullOrEmpty(codeAuthorization) ? string.Empty : codeAuthorization;
                SigningScenario = scenarioName;
                SigningType = signingType;
            }
        }

        private static string ComputeBinaryIDHash(string binaryId)
        {
            using (SHA256Managed sha256 = new SHA256Managed())
            {
                byte[] hash = sha256.ComputeHash(System.Text.Encoding.Unicode.GetBytes(binaryId));
                return Convert.ToBase64String(hash);
            }
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA2204", Justification = "SignInfoPublishRoots is a particular configuration item name")]
        private static string GetSignInfoPublishPath()
        {
            string[] rootList = Settings.Default.SignInfoPublishRoots.Split(new[] {';'}, StringSplitOptions.RemoveEmptyEntries);

            foreach (string root in rootList)
            {
                string value = Environment.GetEnvironmentVariable(root);

                if (!string.IsNullOrWhiteSpace(value))
                {
                    return LongPath.Combine(value, Settings.Default.SignInfoRelativePublishPath);
                }
            }

            throw new SignerException("SignInfoPublishRoots setting in app's config file does not contain any valid roots");
        }

        /// <summary>
        /// Causes the data represented by the SignInfo class to be writen out to disk
        /// </summary>
        /// <exception cref="FileNotFoundException">The source file cannot be found</exception>
        /// <exception cref="UnauthorizedAccessException">The output directory is read-only or you don't have permission to write to it</exception>
        public void Write()
        {
            // We only write out the file if we have data to put in it.
            if (string.IsNullOrEmpty(BinaryId) && string.IsNullOrEmpty(CodeAuthorization))
            {
                return;
            }

            Trace.TraceInformation("Writing signinfo file:" + SignInfoFileName + " BinaryId:" + BinaryId +
                " CodeAuth:" + CodeAuthorization);

            // Get the full file hash of the file after all signing changes are done
            using (SHA256Managed sha256 = new SHA256Managed())
            {
                using (System.IO.FileStream stream = LongFile.OpenRead(FileName))
                {
                    FullFileHash = sha256.ComputeHash(stream);
                }
            }

            string signInfoDirectory = LongPath.GetDirectoryName(SignInfoFileName);
            if (!string.IsNullOrWhiteSpace(signInfoDirectory))
            {
                LongDirectory.CreateDirectory(signInfoDirectory);
            }

            using (System.IO.FileStream writer = LongFile.OpenWrite(SignInfoFileName))
            {
                DataContractSerializer serializer = new DataContractSerializer(typeof(SignInfo));
                serializer.WriteObject(writer, this);
            }
        }

        public bool Equals(SignInfo other)
        {
            if(other == null)
            {
                return false;
            }

            // If the binary id or the code authorization don't match just return
            if ((!string.Equals(BinaryId, other.BinaryId, StringComparison.OrdinalIgnoreCase)) ||
                (!string.Equals(CodeAuthorization, other.CodeAuthorization, StringComparison.OrdinalIgnoreCase)) ||
                (!string.Equals(SignInfoFileName, other.SignInfoFileName, StringComparison.OrdinalIgnoreCase)))
            {
                return false;
            }
            return true;
        }

        public override int GetHashCode()
        {
            string hashBase = BinaryId + CodeAuthorization + SignInfoFileName;
            if(string.IsNullOrEmpty(hashBase))
            {
                return 0;
            }
            return hashBase.GetHashCode();
        }

        public string FileName { get; }

        public string SignInfoFileName { get; set; }

        [DataMember]
        public string BinaryId { get; set; }

        [DataMember]
        public string BinaryIdHash { get; private set;  }

        [DataMember]
        public string CodeAuthorization { get; set; }

        [DataMember]
        public string SigningScenario { get; set; }

        [DataMember]
        public SigningType SigningType { get; set; }

        /// <summary>
        /// Do not change the type of this as fxcop demands.  The consumer implementation is at
        /// onecore\sdktools\secureboot\platformmanifest\signinfo.cs and there are checked in .signinfo
        /// that require update if the format changes.
        /// </summary>
        [DataMember]
        public byte[] FullFileHash { get; private set;  }
    }
}
