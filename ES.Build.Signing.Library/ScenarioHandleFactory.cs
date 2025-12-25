// <copyright file="ScenarioHandleFactory.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Library;

using System;
using System.Collections.Generic;
using System.Configuration;
using System.Linq;
using ES.Build.Signing.Data.DataModels;
using ES.Build.Signing.Data.Extensions;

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
    /// Initializes a new instance of the &lt;see cref="ScenarioHandleFactory"/&gt; class.
    /// </summary>
    /// <param name="scenarioProvider">The scenario provider.</param>
    /// <param name="infoProvider">The Certificate info provider.</param>
    /// <param name="idProvider">Prs ID provider.</param>
    /// <param name="authenticodeFlightSign">Authenticode Flight sign.</param>
    /// <param name="authenticodeReleaseSign">Authenticode Release sign.</param>
    public ScenarioHandleFactory(
        IScenarioProvider? scenarioProvider = null,
        ICertificateInfoProvider? infoProvider = null,
        IPrsIdProvider? idProvider = null,
        IAuthenticodeFlightSign? authenticodeFlightSign = null,
        IAuthenticodeReleaseSign? authenticodeReleaseSign = null)
    {
        if (Variables.EkuValuesFilePath is null)
        {
            throw new SignerException($"Cannot create a {nameof(CertificateInfoProvider)} without {nameof(Variables.EkuValuesFilePath)}.");
        }
        if (Variables.CertificateInfoFolderPath is null)
        {
            throw new SignerException($"Cannot create a {nameof(CertificateInfoProvider)} without {nameof(Variables.CertificateInfoFolderPath)}.");
        }
        if (Variables.EsrpFailedLogPath is null)
        {
            throw new SignerException($"Cannot create a {nameof(EsrpSigner)} without {nameof(Variables.EsrpFailedLogPath)}.");
        }
        if (Variables.EsrpPerformanceLogPath is null)
        {
            throw new SignerException($"Cannot create a {nameof(EsrpSigner)} without {nameof(Variables.EsrpPerformanceLogPath)}.");
        }
        if (Variables.EsrpDefaultConfig is null)
        {
            throw new SignerException($"Cannot create a {nameof(EsrpSigner)} without {nameof(Variables.EsrpDefaultConfig)}.");
        }
        ScenarioProvider = scenarioProvider ?? new ScenarioProvider(Variables.ScenariosFilePath ?? string.Empty);
        CertificateInfoProvider = infoProvider ?? new CertificateInfoProvider(new EkuValueProvider(Variables.EkuValuesFilePath), Variables.CertificateInfoFolderPath);
        PrsIdProvider = idProvider ?? new PrsIdProvider();
        ProcessHelper processHelper = new();
        SigningTelemetry signingTelemetry = new();
        SignCertificateFileAndStoreWrapper certificateFileAndStoreWrapper = new();
        EsrpSigner esrpSigner = new(processHelper, signingTelemetry, certificateFileAndStoreWrapper, Variables.EsrpFailedLogPath, Variables.EsrpPerformanceLogPath, Variables.EsrpDefaultConfig);
        AuthenticodeFlightSign = authenticodeFlightSign ?? new SignTool(processHelper, signingTelemetry, esrpSigner, new ThumbprintProvider(certificateFileAndStoreWrapper), new ToolWrapperFactory());
        AuthenticodeReleaseSign = authenticodeReleaseSign ?? new PrsSign(esrpSigner);
    }

    /// <summary>
    /// Creates a scenario handle based off the scenario description.
    /// </summary>
    /// <param name="scenarioDescription">The scenario description.</param>
    /// <returns>A scenario handle based off the scenario description.</returns>
    public ScenarioHandle Create(ScenarioDescription scenarioDescription)
    {
        ArgumentNullException.ThrowIfNull(scenarioDescription);

        // Need to populate architecture default before hand, in case a different set of certificates should be used based off the architecture.
        string? architecture = scenarioDescription.Architecture ?? Variables._BuildArch;
        Scenario scenario = ScenarioProvider.GetScenario(scenarioDescription);

        List<CertificateInfo?> certificateInfos = [];
        if (!string.IsNullOrWhiteSpace(architecture) &&
            scenario?.ArchitectureCertificateInfos is not null &&
            scenario.ArchitectureCertificateInfos.Exists(c => c.ArchitectureType.ToString().EqualsIgnoreCase(architecture)))
        {
            List<ArchitectureCertificateInfo> architectureCertificateInfos = scenario.ArchitectureCertificateInfos.Where(c => c.ArchitectureType.ToString().EqualsIgnoreCase(architecture)).ToList();
            foreach (ArchitectureCertificateInfo a in architectureCertificateInfos)
            {
                certificateInfos.AddRange(a.CertificateInfos.Select(CertificateInfoProvider.GetCertificateInfo));
            }
        }
        else if (scenario?.CertificateInfos is not null)
        {
            certificateInfos.AddRange(scenario.CertificateInfos.Select(CertificateInfoProvider.GetCertificateInfo));
        }

        if (certificateInfos.IsNullOrEmpty())
        {
            throw new ArgumentException($"Unable to find certificates for architecture '{architecture}'.", nameof(scenarioDescription));
        }

        // Always pay attention to the override for root, but if not default to using whatever is specified in the certificate info XML before using the default.
        CertificateInfo? rootCertificateInfo =
            certificateInfos.FirstOrDefault(certificateInfo =>
                certificateInfo?.ReleaseCertificateDetails is not null &&
                !string.IsNullOrWhiteSpace(certificateInfo.ReleaseCertificateDetails.Root));

        string? certificateRoot = scenarioDescription.CertificateRoot ??
            (rootCertificateInfo is null ?
                Variables.DefaultCertificateRoot :
                rootCertificateInfo?.ReleaseCertificateDetails?.Root);

        // RS2 release hack for deployment team.  They use signer with the type FlightSignAlways which they really need to mean
        // at a minimum flight sign but release sign if that is how the branch is configured.  At the same time mobile
        // hands back to windows signing infra using FlightSignAlways and ReleaseSignAlways and TestSignOnly based on the environment variables
        // that control signing in windows migrated to mobile.  So if there is ever a disconnect between what the policy gave us and
        // what we were asked for on the command line for type we know we probably in the deployment teams scenario and can be at a minimum
        // the policy definition

        SigningType signingType = PrsIdProvider.GetSigningTypeByPolicy();
        bool officialBuild = !string.IsNullOrWhiteSpace(Variables.OfficialBuildMachine);

        if (scenarioDescription.SigningType.HasValue)
        {
            scenarioDescription.SigningType = scenarioDescription.SigningType.Value.SanitizeSigningType();
            if ((scenarioDescription.SigningType.Value == SigningType.FlightSignAlways) && (signingType != scenarioDescription.SigningType.Value) && (signingType == SigningType.ReleaseSignAlways))
            {
                Log.Info($"Moving to signing type {signingType} from the provided {scenarioDescription.SigningType.Value} to solve packing issue where they requested FligthSignAlways but wanted Flight or production signing.");
            }

            //NoSigning can not be overridden if read from policy
            else if (signingType != SigningType.NoSigning)
            {
                signingType = scenarioDescription.SigningType.Value;
            }
        }

        // The following checks make sure build remotes are not configured wrong for signing.  Removing these would result in a
        // number of broken builds when someone tries to use "build" rather than "bcz" or one of the other build remote aliases
        if (officialBuild)
        {
            if (signingType.RequiresEnvironmentVariables())
            {
                if (signingType == SigningType.FlightSignAlways)
                {
                    if (AuthenticodeFlightSign.IsEnvironmentFlightSignConfigured() is false)
                    {
                        throw new SignerException($"Environment variables for flight Sign do not match policy file value of {signingType}");
                    }
                }
                else if (signingType == SigningType.ReleaseSignAlways)
                {
                    if (AuthenticodeReleaseSign.IsEnvironmentReleaseSignConfigured() is false)
                    {
                        throw new SignerException($"Environment variables for Release Sign do not match policy file value of {signingType}");
                    }
                }
                else
                {
                    throw new SignerException($"Environment variables do not match policy file value of {signingType}");
                }
            }
        }

        ScenarioHandle scenarioHandle = new()
        {
            Scenario = scenario,
            TimeStamp = scenarioDescription.TimeStamp,
            SkipTest = scenarioDescription.SkipTest,
            CertificateRoot = certificateRoot,
            SkipMarkerChecks = scenarioDescription.SkipMarkerChecks,
            SkipSigninfoGeneration = scenarioDescription.SkipSignInfoGeneration,
            Architecture = string.IsNullOrWhiteSpace(scenarioDescription.Architecture) ? "any" : scenarioDescription.Architecture,
            SigningType = signingType
        };

        // Only load policy if we need policy
        if (scenarioHandle.SigningType.CanUseEsrpSigning())
        {
            if (scenarioHandle.Scenario is null)
            {
                throw new SignerException($"ESRP signing requires scenario but no scenario was defined.");
            }
            if (scenarioHandle.Scenario.EkuType is null)
            {
                throw new SignerException($"Scenario {scenarioHandle.Scenario?.Name} requires EKU Type but no EKU Type was found.");
            }
            if (scenarioHandle.Scenario.Algorithm is null)
            {
                throw new SignerException($"Scenario {scenarioHandle.Scenario?.Name} requires Algorithm but no Algorithm was found.");
            }
            if (scenarioHandle.Scenario.Hash is null)
            {
                throw new SignerException($"Scenario {scenarioHandle.Scenario?.Name} requires Hash but no Hash was found.");
            }
            if (scenarioHandle.CertificateRoot is null)
            {
                throw new SignerException($"Scenario {scenarioHandle.Scenario?.Name} requires Certificate Root but no Certificate Root was found.");
            }

            scenarioHandle.PrsId = PrsIdProvider.GetPrsId(
                scenarioHandle.Scenario.EkuType,
                scenarioHandle.Scenario.Algorithm.Value,
                scenarioHandle.Scenario.Hash.Value,
                scenarioHandle.CertificateRoot,
                // Don't use the scenarioHandle Architecture here as it will be "any" or a specific passed
                // in value
                architecture,
                scenarioHandle.SigningType);

            // TODO: This will eventually replace the need for the PrsId object and associated policy and COPS files.
            // For now, this will be an experimental feature that will need to go through thorough testing.
            if (Variables.UseScenarioFileSignPolicies)
            {
                if (scenarioHandle.Scenario.SignPolicies.IsNullOrEmpty())
                {
                    throw new ConfigurationErrorsException($"Failed to load {nameof(scenarioHandle.Scenario.SignPolicies)} from scenarios file.");
                }

                scenarioHandle.PrsOperationData = PrsIdProvider.GetPrsOperationData(
                    scenario.SignPolicies,
                    scenarioHandle.CertificateRoot,
                    architecture,
                    scenarioHandle.SigningType);
            }
        }

        // Update the BinaryFileIdHash based on the provided BinaryId (implies we're called through the real)
        // or the name of the scenario (to support developer build)
        if (!string.IsNullOrEmpty(scenarioDescription.BinaryId))
        {
            scenarioHandle.BinaryId = scenarioDescription.BinaryId;
        }

        foreach (CertificateInfo? certificateInfo in certificateInfos)
        {
            if (certificateInfo is not null)
            {
                certificateInfo.ReleaseCertificateDetails ??= new ReleaseCertificateDetails();
                certificateInfo.ReleaseCertificateDetails.Root = certificateRoot;
                scenarioHandle.CertificateInfos.Add(certificateInfo);
            }
        }

        return scenarioHandle;
    }
}