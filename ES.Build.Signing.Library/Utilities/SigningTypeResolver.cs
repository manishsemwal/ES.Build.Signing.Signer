// <copyright file="SigningTypeResolver.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Library;

using ES.Build.Signing.Data.Extensions;

/// <summary>
/// Class to help resolve signing type.
/// </summary>
public class SigningTypeResolver
{
    /// <summary>
    /// Resolve signing type based on input signing type and the signing policy name coming from build config.
    /// </summary>
    /// <param name="inputSigningType">Input signing type to be resolved.</param>
    /// <param name="prsIdProvider">PrsIdProvider used for providing PRS IDs.</param>
    /// <param name="authenticodeFlightSign">Implementation used for flight signing.</param>
    /// <param name="authenticodeReleaseSign">Implementation used for production signing.</param>
    /// <returns>Resolved signing type.</returns>
    /// <exception cref="SignerException"></exception>
    public static SigningType ResolveSigningType(
        SigningType? inputSigningType,
        IPrsIdProvider prsIdProvider,
        IAuthenticodeFlightSign authenticodeFlightSign,
        IAuthenticodeReleaseSign authenticodeReleaseSign)
    {
        SigningType signingType = prsIdProvider.GetSigningTypeByPolicy();
        if (inputSigningType.HasValue)
        {
            signingType = inputSigningType.Value.SanitizeSigningType();
        }

        bool officialBuild = !string.IsNullOrEmpty(Variables.OfficialBuildMachine);

        // The following checks make sure build remotes are not configured wrong for signing.  Removing these would result in a
        // number of broken builds when someone tries to use "build" rather than "bcz" or one of the other build remote aliases
        if (officialBuild)
        {
            if (signingType.RequiresEnvironmentVariables())
            {
                if (signingType == SigningType.FlightSignAlways)
                {
                    if (authenticodeFlightSign.IsEnvironmentFlightSignConfigured() is false)
                    {
                        throw new SignerException($"Environment variables for flight Sign do not match policy file value of {signingType}");
                    }
                }
                else if (signingType == SigningType.ReleaseSignAlways)
                {
                    if (authenticodeReleaseSign.IsEnvironmentReleaseSignConfigured() is false)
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

        return signingType;
    }
}