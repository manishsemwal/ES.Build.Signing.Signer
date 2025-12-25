// ----------------------------------------------------------------------------------------
// <copyright file="PrsIdProvider.cs" company="Microsoft">
//      Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Signing.Razzle
{
    using Microsoft.Build.Signing.Razzle.Properties;
    using Microsoft.Internal.Windows.Tools.Build.Utilities;
    using System;
    using System.Diagnostics;
    using System.Globalization;
    //using System.IO; Use Long versions of Path, Directory, and File
    using System.Linq;
    using System.Xml.Linq;

    /// <summary>
    /// A provider class for PRS identifiers.
    /// </summary>
    public sealed class PrsIdProvider : IPrsIdProvider
    {
        private const string PolicyFileNameKey = "signing.policy.file";
        private const string PolicyNameKey = "signing.policy.name";

        private const string ProductionName = @"Production";
        private const string PreproductionName = @"Preproduction";
        private const string FlightName = @"Flight";
        private const string TestName = @"Test";
        private const string NoSigningName = @"NoSigning";

        private IBuildConfigProvider BuildConfig { get; }

        public PrsIdProvider(IBuildConfigProvider buildConfig)
        {
            BuildConfig = buildConfig;
            PolicyFileName = buildConfig.GetConfig(PolicyFileNameKey);
        }

        /// <summary>
        /// Holds the name of the policy file to read
        /// </summary>
        private string PolicyFileName { get; }

        /// <summary>
        /// Holds the read in policy data
        /// </summary>
        private XDocument PolicyData { get; set; }

        /// <summary>
        /// Gets the policy PRS identifier.
        /// </summary>
        /// <param name="ekuType">Type of the EKU.</param>
        /// <param name="algorithmType">Type of the algorithm.</param>
        /// <param name="hashType">Type of the hash.</param>
        /// <param name="certificateRoot">The certificate root.</param>
        /// <param name="architecture">The architecture.</param>
        /// <param name="signingType">Signing type used</param>
        /// <returns>The policy PRS identifier.</returns>
        public PrsId GetPrsId(string ekuType, AlgorithmType algorithmType, HashType hashType, string certificateRoot, string architecture, SigningType signingType)
        {
            // Get the CopsID set with the given inputs
            CopsIDs copsIDs = GetCopsIDs(ekuType, algorithmType, hashType, certificateRoot, architecture);

            // If the set wasn't found with the given architecture, try again with "any" if "any" wasn't already attempted
            if(copsIDs == null)
            {
                copsIDs = GetCopsIDs(ekuType, algorithmType, hashType, certificateRoot, "any");
            }


            PrsId prsId = null;
            string policyName = PolicyName(signingType);

            // Construct the PrsID
            if (copsIDs != null)
            {
                prsId = new PrsId
                {
                    Policy = policyName
                };

                // Pick which PrsID to include
                switch(policyName)
                {
                    case ProductionName:
                        prsId.Id = copsIDs.Production;
                        break;
                    case PreproductionName:
                        prsId.Id = copsIDs.Preproduction;
                        break;
                    case FlightName:
                        prsId.Id = copsIDs.Flight;
                        break;
                }
            }
            else
            {
                Trace.TraceError("Unable to find PRS ID matching scenario details: EKU '{0}', Alg '{1}', Hash '{2}', Root '{3}', Arch '{4}' for policy '{5}' in policy file '{6}'",
                    ekuType,
                    algorithmType,
                    hashType,
                    certificateRoot,
                    architecture,
                    policyName,
                    PolicyFileName
                    );

                //Build a default object.  Id of 0 means do not sign
                prsId = new PrsId
                {
                    Id = 0,
                    Policy = "Unmapped"
                };
            }

            return prsId;
        }

        /// <summary>
        /// Gets the policy PRS identifier.
        /// </summary>
        /// <param name="urtVersion">The URT version.</param>
        /// <param name="signingType">Signign type used</param>
        /// <returns>The policy PRS identifier.</returns>
        public PrsId GetPrsId(string urtVersion, SigningType signingType)
        {
            if (string.IsNullOrWhiteSpace(urtVersion))
            {
                throw new ArgumentException("URT version is null or whitespace.", nameof(urtVersion));
            }

            return new PrsId
            {
                Id = urtVersion.EqualsIgnoreCase("1.1") ? Settings.Default.UrtOneCertId : Settings.Default.UrtAboveOneCertId,
                Policy = PolicyName(signingType)
            };
        }

        /// <summary>
        /// Gets the CopsIDs for the given tuple
        /// </summary>
        /// <param name="ekuType">Type of the EKU.</param>
        /// <param name="algorithmType">Type of the algorithm.</param>
        /// <param name="hashType">Type of the hash.</param>
        /// <param name="certificateRoot">The certificate root.</param>
        /// <param name="architecture">The architecture.</param>
        /// <returns>The CopsIDs for the given tuple, or null if not found</returns>
        public CopsIDs GetCopsIDs(string ekuType, AlgorithmType algorithmType, HashType hashType, string certificateRoot, string architecture)
        {
            if (PolicyData == null)
            {
                if (!LongFile.Exists(PolicyFileName))
                {
                    throw new System.IO.FileNotFoundException(
                        string.Format(CultureInfo.InvariantCulture, "Unable to find policy file:{0}", PolicyFileName), PolicyFileName);
                }
                else
                {
                    this.PolicyData = XDocument.Load(PolicyFileName);
                }
            }

            // Find the signingscenario that matches all the given inputs
            XElement signingScenario = PolicyData.Element("SigningPolicy").Elements("SigningScenario").Where(element =>
                                            element.Attribute("Eku").Value.EqualsIgnoreCase(ekuType) &&
                                            element.Attribute("Alg").Value.EqualsIgnoreCase(algorithmType.ToString()) &&
                                            element.Attribute("HashType").Value.EqualsIgnoreCase(hashType.ToString()) &&
                                            element.Attribute("Root").Value.EqualsIgnoreCase(certificateRoot) &&
                                            element.Attribute("Arch").Value.EqualsIgnoreCase(architecture))
                                            .SingleOrDefault();

            if (signingScenario != null)
            {
                CopsIDs newPolicyIDs = new CopsIDs();
                XElement policyElement = signingScenario.Element("PRSID");

                try
                {
                    newPolicyIDs.Production = long.Parse(policyElement.Element("Production").Value, CultureInfo.InvariantCulture);
                    newPolicyIDs.Preproduction = long.Parse(policyElement.Element("Preproduction").Value, CultureInfo.InvariantCulture);
                    newPolicyIDs.Flight = long.Parse(policyElement.Element("Flight").Value, CultureInfo.InvariantCulture);

                }
                catch // One of the elements is missing
                {
                    throw new SignerException(string.Format(CultureInfo.InvariantCulture, "Unable to load PRSID set"));
                }

                return newPolicyIDs;
            }
            else
            {
                return null;
            }
        }

        /// <summary>
        /// Gets the signing type by policy.
        /// </summary>
        /// <returns></returns>
        public SigningType GetSigningTypeByPolicy()
        {
            string unused;
            SigningType signingType;
            LoadPolicyFromConfig(out unused, out signingType);
            return signingType;
        }

        private string PolicyName(SigningType signingType)
        {
            SigningType loadedPolicyType;
            string loadedPolicyName;
            LoadPolicyFromConfig(out loadedPolicyName, out loadedPolicyType);
            var resolvedPolicyname = loadedPolicyName;

            if (loadedPolicyType != SigningType.NoSigning)
            {
                // And see if the signing type overrides the policy value
                switch (signingType)
                {
                    case SigningType.TestSignOnly:
                        resolvedPolicyname = TestName;
                        break;
                    // If asked for flight signing, always pick flight policy name
                    case SigningType.FlightSignAlways:
                    case SigningType.FlightSignBuildConfigured:
                        resolvedPolicyname = FlightName;
                        break;
                    // If asked for release signing we always want Preproduction or production
                    // but if the policy wasn't that, move to preproduction
                    case SigningType.ReleaseSignAlways:
                    case SigningType.ReleaseSignBuildConfigured:
                        if (!string.Equals(ProductionName, loadedPolicyName, StringComparison.Ordinal))
                        {
                            resolvedPolicyname = PreproductionName;
                        }
                        break;
                }
            }

            Trace.TraceInformation("Loaded policy '{0}' final policy '{1}'", loadedPolicyName, resolvedPolicyname);

            return resolvedPolicyname;
        }

        private void LoadPolicyFromConfig(out string policyName, out SigningType signingType)
        {
            signingType = SigningType.TestSignOnly;
            policyName = BuildConfig.GetConfig(PolicyNameKey);

            // Make sure the value matches one of the "allowed" strings since the timebuild merged config
            // file can have different casing than what the XML parser allows
            if (policyName.EqualsIgnoreCase(ProductionName))
            {
                policyName = ProductionName;
                signingType = SigningType.ReleaseSignAlways;
            }
            else if (policyName.EqualsIgnoreCase(PreproductionName))
            {
                policyName = PreproductionName;
                signingType = SigningType.ReleaseSignAlways;
            }
            else if (policyName.EqualsIgnoreCase(FlightName))
            {
                policyName = FlightName;
                signingType = SigningType.FlightSignAlways;
            }
            else if (policyName.EqualsIgnoreCase(TestName))
            {
                policyName = TestName;
                signingType = SigningType.TestSignOnly;
            }
            else if (policyName.EqualsIgnoreCase(NoSigningName))
            {
                policyName = NoSigningName;
                signingType = SigningType.NoSigning;
            }
            else
            {
                throw new System.IO.InvalidDataException(
                    FormattableString.Invariant(
                        $"PolicyName config value can only be '{ProductionName}', '{PreproductionName}', '{FlightName}', '{TestName}' or '{NoSigningName}' but was '{policyName}'"));
            }
        }
    }
}
