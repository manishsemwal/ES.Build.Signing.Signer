// <copyright file="PrsIdProvider.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Library;

using ES.Build.Signing.Data.Enums;

/// <summary>
/// A provider class for PRS identifiers.
/// </summary>
public sealed class PrsIdProvider : IPrsIdProvider
{
    // TODO: We should get rid of these and use SigningType and fix the configs
    private const string ProductionName = @"Production";

    private const string PreproductionName = @"Preproduction";
    private const string FlightName = @"Flight";
    private const string TestName = @"Test";
    private const string NoSigningName = @"NoSigning";

    public PrsIdProvider()
    {
        ArgumentNullException.ThrowIfNull(Variables.SigningPolicyFile);
        SigningPolicyFilePath = Variables.SigningPolicyFile;
    }

    /// <summary>
    /// Gets the signing policy file path
    /// </summary>
    private string? SigningPolicyFilePath { get; }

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
    public PrsId? GetPrsId(string ekuType, AlgorithmType algorithmType, HashType hashType, string certificateRoot, string? architecture, SigningType signingType)
    {
        // Get the CopsID set with the given inputs
        CopsIDs? copsIDs = GetCopsIDs(ekuType, algorithmType, hashType, certificateRoot, architecture);

        // If the set wasn't found with the given architecture, try again with "any" if "any" wasn't already attempted
        if (copsIDs is null)
        {
            copsIDs = GetCopsIDs(ekuType, algorithmType, hashType, certificateRoot, "any");
        }

        PrsId? prsId = null;
        string? policyName = PolicyName(signingType);

        // Construct the PrsID
        if (copsIDs is not null)
        {
            prsId = new PrsId
            {
                Policy = policyName
            };

            // Pick which PrsID to include
            switch (policyName)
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

                case TestName:
                    prsId.Id = copsIDs.Test;
                    break;
            }
        }
        else
        {
            List<KVP> kvpCollection =
            [
                new KVP(nameof(algorithmType), algorithmType.ToString()),
                new KVP(nameof(architecture), architecture),
                new KVP(nameof(certificateRoot), certificateRoot),
                new KVP(nameof(ekuType), ekuType),
                new KVP(nameof(hashType), hashType.ToString()),
                new KVP(nameof(policyName), policyName),
                new KVP(nameof(SigningPolicyFilePath), SigningPolicyFilePath),
            ];
            Log.Error(ErrorCodes.PrsIDError, "Unable to find PRS ID matching scenario details", kvpCollection);

            //Build a default object. Id of "disabled" means do not sign
            prsId = new PrsId
            {
                Id = GenericConstants.DisabledPrsId,
                Policy = "Unmapped"
            };
        }

        return prsId;
    }

    /// <inheritdoc/> 
    public EsrpOperationSet GetPrsOperationData(List<PolicyConfiguration> policySets, string certificateRoot, string? architecture, SigningType signingType)
        => GetPrsOperationDataInternal(policySets, certificateRoot, architecture, signingType);

    private static EsrpOperationSet GetPrsOperationDataInternal(List<PolicyConfiguration> policySets, string certificateRoot, string? architecture, SigningType signingType)
    {
        PolicyConfiguration? esrpPolicies = policySets.FirstOrDefault(ps =>
            ps.Root.EqualsIgnoreCase(certificateRoot) &&
            ps.Arch.EqualsIgnoreCase(architecture));

        esrpPolicies ??= policySets.FirstOrDefault(ps =>
            ps.Root.EqualsIgnoreCase(certificateRoot) &&
            ps.Arch.EqualsIgnoreCase("any"));

        ArgumentNullException.ThrowIfNull(esrpPolicies);

        string policyName = PolicyName(signingType)
            ?? throw new ArgumentException(null, nameof(signingType));

        return policyName switch
        {
            ProductionName => esrpPolicies.Production,
            PreproductionName => esrpPolicies.Preproduction,
            FlightName => esrpPolicies.Flight,
            TestName => esrpPolicies.Test,
            _ => throw new ArgumentException(null, nameof(signingType))
        };
    }

    /// <summary>
    /// Gets the policy PRS identifier.
    /// </summary>
    /// <param name="signingType">Signing type used</param>
    /// <returns>The policy PRS identifier.</returns>
    public PrsId GetStrongNamePrsId(SigningType signingType)
    {
        return new PrsId
        {
            Id = Variables.StrongNameCopsId,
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
    public CopsIDs? GetCopsIDs(string ekuType, AlgorithmType algorithmType, HashType hashType, string certificateRoot, string? architecture)
    {
        if (SigningPolicyFilePath is null)
        {
            throw new SignerException("Unable to load PRSID set because SigningPolicyFilePath is null");
        }

        Log.Info($"Attempting to deserialize {SigningPolicyFilePath}");
        SigningPolicy? signingPolicy = SigningPolicy.Deserialize(SigningPolicyFilePath);
        if (signingPolicy is null)
        {
            throw new SignerException($"Unable to load PRSID set because we could not deserialize signing policy {SigningPolicyFilePath}");
        }

        Log.Info($"Attempting to find scenario match for {ekuType} {algorithmType} {hashType} {certificateRoot} {architecture}");
        SigningPolicyScenario? signingScenario = signingPolicy.SigningScenarioCollection?.FirstOrDefault(s =>
            s is not null &&
            s.Eku.EqualsIgnoreCase(ekuType) &&
            s.Alg.EqualsIgnoreCase(algorithmType.ToString()) &&
            s.HashType.EqualsIgnoreCase(hashType.ToString()) &&
            s.Root.EqualsIgnoreCase(certificateRoot) &&
            s.Arch.EqualsIgnoreCase(architecture)
        );

        if (signingScenario?.PRSID is not null)
        {
            Log.Info($"Found scenario match {nameof(signingScenario.PRSID.Production)}:{signingScenario.PRSID.Production}; {nameof(signingScenario.PRSID.Preproduction)}:{signingScenario.PRSID.Preproduction}; {nameof(signingScenario.PRSID.Flight)}:{signingScenario.PRSID.Flight}; {nameof(signingScenario.PRSID.Test)}:{signingScenario.PRSID.Test}");
            return new()
            {
                Production = signingScenario.PRSID.Production,
                Preproduction = signingScenario.PRSID.Preproduction,
                Flight = signingScenario.PRSID.Flight,
                Test = signingScenario.PRSID.Test
            };
        }

        return null;
    }

    /// <summary>
    /// Gets the signing type by policy.
    /// </summary>
    /// <returns></returns>
    public SigningType GetSigningTypeByPolicy()
    {
        LoadPolicyFromConfig(out _, out SigningType signingType);
        return signingType;
    }

    internal static string? PolicyName(SigningType signingType)
    {
        LoadPolicyFromConfig(out string? loadedPolicyName, out SigningType loadedPolicyType);
        string? resolvedPolicyname = loadedPolicyName;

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
                    resolvedPolicyname = FlightName;
                    break;
                // If asked for release signing we always want Preproduction or production
                // but if the policy wasn't that, move to preproduction
                case SigningType.ReleaseSignAlways:
                    if (!string.Equals(ProductionName, loadedPolicyName, StringComparison.Ordinal))
                    {
                        resolvedPolicyname = PreproductionName;
                    }
                    break;
            }
        }

        Log.Info($"Loaded policy '{loadedPolicyName}' final policy '{resolvedPolicyname}'");

        return resolvedPolicyname;
    }

    private static void LoadPolicyFromConfig(out string? policyName, out SigningType signingType)
    {
        signingType = SigningType.TestSignOnly;
        policyName = Variables.SigningPolicyName;

        if (string.IsNullOrWhiteSpace(policyName))
        {
            throw new InvalidDataException($"PolicyName config value can only be '{ProductionName}', '{PreproductionName}', '{FlightName}', '{TestName}' or '{NoSigningName}' but was '{policyName}'");
        }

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
            throw new InvalidDataException($"PolicyName config value can only be '{ProductionName}', '{PreproductionName}', '{FlightName}', '{TestName}' or '{NoSigningName}' but was '{policyName}'");
        }
    }
}