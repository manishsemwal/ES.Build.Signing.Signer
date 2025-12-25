// ----------------------------------------------------------------------------------------
// <copyright file="ScenarioHandleFactory.cs" company="Microsoft">
//      Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Signing.Razzle
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel.Composition;
    using System.Diagnostics;
    using System.Globalization;
    using System.Linq;
    using Microsoft.Build.Signing.Razzle.Properties;

    /// <summary>
    /// A factory class for scenario handles.
    /// </summary>
    public sealed class ScenarioHandleFactory : IScenarioHandleFactory
    {
        private IScenarioProvider ScenarioProvider { get; }
        private ICertificateInfoProvider CertificateInfoProvider { get; }
        private IPrsIdProvider PrsIdProvider { get; }
        private IAuthenticodeFlightSign AuthenticodeFlightSign { get; }
        private IAuthenticodeReleaseSign AuthenticodeReleaseSign { get; }

        /// <summary>
        /// Initializes a new instance of the <see cref="ScenarioHandleFactory"/> class.
        /// </summary>
        public ScenarioHandleFactory(
            IScenarioProvider scenProvider,
            ICertificateInfoProvider infoProvider,
            IPrsIdProvider idProvider,
            IAuthenticodeFlightSign authenFlightSign,
            IAuthenticodeReleaseSign authenReleaseSign)
        {
            ScenarioProvider = scenProvider;
            CertificateInfoProvider = infoProvider;
            PrsIdProvider = idProvider;
            AuthenticodeFlightSign = authenFlightSign;
            AuthenticodeReleaseSign = authenReleaseSign;
        }

        /// <summary>
        /// Creates a scenario handle based off the scenario description.
        /// </summary>
        /// <param name="scenarioDescription">The scenario description.</param>
        /// <returns>A scenario handle based off the scenario description.</returns>
        public ScenarioHandle Create(ScenarioDescription scenarioDescription)
        {
            if (scenarioDescription == null)
            {
                throw new ArgumentNullException(nameof(scenarioDescription));
            }

            // Need to populate architecture default before hand, in case a different set of certificates should be used based off the architecture.
            string architecture = scenarioDescription.Architecture ?? Environment.GetEnvironmentVariable("_BuildArch");
            Scenario scenario = ScenarioProvider.GetScenario(scenarioDescription);

            // Get the CertificateInfo structures based on the certificate info names in the scenario considering architecture
            IEnumerable<CertificateInfo> certificateInfos =
                scenario.ArchitectureCertificateInfos != null && scenario.ArchitectureCertificateInfos.ContainsKey(architecture) ?
                                scenario.ArchitectureCertificateInfos[architecture].Select(CertificateInfoProvider.GetCertificateInfo).ToArray() :
                                scenario.CertificateInfos.Select(CertificateInfoProvider.GetCertificateInfo).ToArray();
            if (certificateInfos == null || !certificateInfos.Any())
            {
                throw new ArgumentException(string.Format(CultureInfo.InvariantCulture, "Unable to find certificates for architecture '{0}'.", architecture), nameof(scenarioDescription));
            }

            // Always pay attention to the override for root, but if not default to using whatever is specified in the certificate info XML before using the default.
            CertificateInfo rootCertificateInfo =
                certificateInfos.FirstOrDefault(certificateInfo => certificateInfo.ReleaseCertificateDetails != null && !string.IsNullOrWhiteSpace(certificateInfo.ReleaseCertificateDetails.Root));
            string certificateRoot = scenarioDescription.CertificateRoot ??
                (rootCertificateInfo == null ? Settings.Default.DefaultCertificateRoot : rootCertificateInfo.ReleaseCertificateDetails.Root);

            // RS2 release hack for deployment team.  They use signer with the type FlightSignAlways which they really need to mean
            // at a minimum flight sign but release sign if that is how the branch is configured.  At the same time mobile
            // hands back to windows signing infra using FlightSignAlways and ReleaseSignAlways and TestSignOnly based on the env variables
            // that control signing in windows migrated to mobile.  So if there is ever a disconnect between what the policy gave us and
            // what we were asked for on the command line for type we know we probably in the deployment teams scenario and can be at a minimum
            // the policy definition

            SigningType signingType = PrsIdProvider.GetSigningTypeByPolicy();
            var officialBuild = !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("OFFICIAL_BUILD_MACHINE"));

            if (scenarioDescription.SigningType.HasValue)
            {
                if ((scenarioDescription.SigningType.Value == SigningType.FlightSignAlways) && (signingType != scenarioDescription.SigningType.Value) && (signingType == SigningType.ReleaseSignAlways))
                {
                    Trace.TraceInformation(FormattableString.Invariant($"Moving to signing type {signingType} from the provided {scenarioDescription.SigningType.Value} to solve packing issue where they requested FligthSignAlways but wanted Flight or production signing."));
                }
                //NoSigning can not be overridden if read from policy
                else if(signingType != SigningType.NoSigning)
                {
                    switch (scenarioDescription.SigningType.Value)
                    {
                        case SigningType.FlightSignBuildConfigured:
                            signingType = SigningType.FlightSignAlways;
                            break;
                        case SigningType.ReleaseSignBuildConfigured:
                            signingType = SigningType.ReleaseSignAlways;
                            break;
                        default:
                            signingType = scenarioDescription.SigningType.Value;
                            break;
                    }
                }
            }
            // The following checks make sure build remotes are not configured wrong for signing.  Removing these would result in a
            // number of broken builds when someone tries to use "build" rather than "bcz" or one of the other build remote aliases
            else if (AuthenticodeFlightSign.IsEnvironmentFlightSignConfigured())
            {
                if (officialBuild && (signingType != SigningType.FlightSignAlways))
                {
                    throw new SignerException(FormattableString.Invariant($"Environment variables for flight Sign do not match policy file value of {signingType}"));
                }
            }
            else if (AuthenticodeReleaseSign.IsEnvironmentReleaseSignConfigured())
            {
                if (officialBuild && (signingType != SigningType.ReleaseSignAlways))
                {
                    throw new SignerException(FormattableString.Invariant($"Environment variables for Release Sign do not match policy file value of {signingType}"));
                }
            }
            else
            {
                if (officialBuild && (signingType != SigningType.TestSignOnly))
                {
                    throw new SignerException(FormattableString.Invariant($"Environment variables do not match policy file value of {signingType}"));
                }
            }

            ScenarioHandle scenarioHandle = new ScenarioHandle(scenario)
            {
                TimeStamp = scenarioDescription.TimeStamp,
                SkipTest = scenarioDescription.SkipTest,
                CertificateRoot = certificateRoot,
                SkipMarkerChecks = scenarioDescription.SkipMarkerChecks,
                SkipSigninfoGeneration = scenarioDescription.SkipSigninfoGeneration,
                Architecture = string.IsNullOrWhiteSpace(scenarioDescription.Architecture) ? "any" : scenarioDescription.Architecture,
                SigningType = signingType
            };

            // Only load policy if we need policy
            if (scenarioHandle.SigningType != SigningType.TestSignOnly)
            {
                scenarioHandle.PrsId = PrsIdProvider.GetPrsId(
                    scenarioHandle.Scenario.EkuType,
                    scenarioHandle.Scenario.Algorithm.Value,
                    scenarioHandle.Scenario.Hash.Value,
                    scenarioHandle.CertificateRoot,
                    // Don't use the scenarioHandle Architecture here as it will be "any" or a specific passed
                    // in value
                    architecture,
                    scenarioHandle.SigningType);
            }

            // Update the BinaryFileIdHash based on the provided BinaryId (implies we're called through the real)
            // or the name of the senario (to support developer build)
            if (!string.IsNullOrEmpty(scenarioDescription.BinaryId))
            {
                scenarioHandle.BinaryId = scenarioDescription.BinaryId;
            }

            foreach (CertificateInfo certificateInfo in certificateInfos)
            {
                certificateInfo.ReleaseCertificateDetails = certificateInfo.ReleaseCertificateDetails ?? new ReleaseCertificateDetails();
                certificateInfo.ReleaseCertificateDetails.Root = certificateRoot;
                scenarioHandle.CertificateInfos.Add(certificateInfo);
            }

            return scenarioHandle;
        }
    }
}
