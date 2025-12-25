// ---------------------------------------------------------------------------
// <copyright file="ResignPolicy.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ---------------------------------------------------------------------------

namespace Microsoft.Internal.Windows.Tools.Signing.OemResign
{
    using System;
    using Microsoft.Internal.Windows.Tools.Build.Utilities;
    using System.Collections.Generic;
    using System.Linq;
    using System.Security.Cryptography;
    using System.Security.Cryptography.X509Certificates;

    public sealed class ResignPolicy
    {
        /// <summary>
        /// EKU value for Windows Phone Hal
        /// </summary>
        private const string WpHalEku = "1.3.6.1.4.1.311.76.5.20";
        private const string IumEku = "1.3.6.1.4.1.311.10.3.37";

        private const string UapFirstPartyEku = "1.3.6.1.4.1.311.76.5.100";
        private const string UapSecondPartyEku = "1.3.6.1.4.1.311.76.5.200";
        private const string UapThirdPartyEku = "1.3.6.1.4.1.311.76.5.300";

        public string OemScenario { get; }

        private readonly Dictionary<string, List<string>> batches;

        private bool filesResigned = false;
        public bool FilesResigned
        {
            get { return filesResigned; }
        }

        /// <summary>
        /// Constructor
        /// </summary>
        public ResignPolicy(string oemScenario)
        {
            if (!string.Equals(oemScenario, "phone", StringComparison.OrdinalIgnoreCase))
            {
                throw new ArgumentOutOfRangeException(nameof(oemScenario));
            }
            OemScenario = oemScenario;

            batches = new Dictionary<string, List<string>>();
        }

        private List<string> ExtractEkuOiDs(X509Certificate2 cert)
        {
            // ReSharper disable once InconsistentNaming - OID is industry acronym
            List<string> ekuOIDs = new List<string>();
            try
            {
                foreach (var extension in cert.Extensions)
                {
                    if (string.Equals(extension.Oid.FriendlyName, "Enhanced Key Usage", StringComparison.InvariantCulture))
                    {
                        ekuOIDs.AddRange(from Oid oid in (extension as X509EnhancedKeyUsageExtension)?.EnhancedKeyUsages
                                         select oid.Value);
                    }
                }
            }
            catch
            {
                // ignored
            }

            return ekuOIDs;
        }

        private string ResignPolicyNameForFile(string fileName, HashUtilWrapper hashUtilWrapper)
        {
            X509Certificate2 cert2 = null;

            try
            {
                var cert = X509Certificate.CreateFromSignedFile(fileName);
                cert2 = new X509Certificate2(cert);
            }
            // ReSharper disable once EmptyGeneralCatchClause
            catch
            {
            }

            if (cert2 == null)
            {
                return string.Empty;
            }

            var ekuOids = ExtractEkuOiDs(cert2);

            if (ekuOids != null)
            {
                bool isPageHashSignature = false;

                // Appx / appxbundles can only be signed by the certificate that matches their manifest so any
                // resigning must match the EKU for the UAP apps and the common name
                var appxScenario = string.Empty;
                if (ekuOids.Contains(UapFirstPartyEku))
                {
                    appxScenario = "UapFirstParty";
                }
                if (ekuOids.Contains(UapSecondPartyEku))
                {
                    appxScenario = "UapSecondParty";
                }
                if (ekuOids.Contains(UapThirdPartyEku))
                {
                    appxScenario = "UapThirdParty";
                }

                if (!string.IsNullOrEmpty(appxScenario))
                {
                    Console.WriteLine("Cert subject name is:{0}", cert2.SubjectName.Name);
                    if (string.IsNullOrEmpty(cert2.SubjectName.Name) ||
                        -1 == cert2.SubjectName.Name.IndexOf("CN = Microsoft Corporation, O = Microsoft Corporation, L = Redmond, S = Washington, C = US", StringComparison.OrdinalIgnoreCase))
                    {
                        Console.WriteLine("Skipping resigning of {0} as the appx has subject name '{1}'", fileName, cert2.SubjectName.Name);
                        return string.Empty;
                    }
                    return appxScenario;
                }

                bool isHalSignature = ekuOids.Any(oid => string.Equals(WpHalEku, oid, StringComparison.OrdinalIgnoreCase));
                bool isIumSignature = ekuOids.Any(oid => string.Equals(IumEku, oid, StringComparison.OrdinalIgnoreCase));

                //Since the file is signed, check if it is signed with / PH option
                if (hashUtilWrapper.FileHasPageHashes(fileName))
                {
                    isPageHashSignature = true;
                }

                if (isHalSignature)
                {
                    return isPageHashSignature ? "HalWPPageHash" : "HalWP";
                }
                if (isIumSignature)
                {
                    return "IUMProtectedProcess";
                }

                return isPageHashSignature ? "WscvWpPageHash" : "WscvWpFileHash";
            }
            return string.Empty;
        }

        public void StageResignFile(string fileName, HashUtilWrapper hashUtilWrapper)
        {
            var signingScenario = ResignPolicyNameForFile(fileName, hashUtilWrapper);
            if (string.IsNullOrEmpty(signingScenario))
            {
                return;
            }

            // If file is read-only, reset its attributes
            var attributes = LongFile.GetAttributes(fileName);
            if ((attributes & System.IO.FileAttributes.ReadOnly) == System.IO.FileAttributes.ReadOnly)
            {
                LongFile.SetAttributes(fileName, attributes & ~System.IO.FileAttributes.ReadOnly);
            }

            if (!batches.ContainsKey(signingScenario))
            {
                batches[signingScenario] = new List<string>();
            }
            batches[signingScenario].Add(fileName);
        }

        public void ResignStagedFiles(SignerWrapper signer)
        {
            foreach (var key in batches.Keys)
            {
                signer.SignFiles(batches[key], key);
                filesResigned = true;
            }
        }
    }
}
