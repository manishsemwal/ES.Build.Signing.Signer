// <copyright file="SigningTypeExtensions.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Data.Extensions;

using ES.Build.Signing.Data.Enums;

public static class SigningTypeExtensions
{
    /// <summary>
    /// Ensures input signing types are sanitized and removes obsolete types
    /// </summary>
    /// <param name="signingType">User input signing type</param>
    /// <returns>The correctly mapped signing type (no obsolete types)</returns>
    /// <exception cref="Exception">If the input signing type is not allowed, we throw</exception>
    public static SigningType SanitizeSigningType(this SigningType signingType) =>
        signingType switch
        {
            SigningType.FlightSignAlways => signingType,
            SigningType.ReleaseSignAlways => signingType,
            SigningType.TestSignOnly => signingType,
            SigningType.NoSigning => signingType,
#pragma warning disable CS0618 // Type or member is obsolete
            SigningType.FlightSignBuildConfigured => SigningType.FlightSignAlways,
            SigningType.ReleaseSignBuildConfigured => SigningType.ReleaseSignAlways,
#pragma warning restore CS0618 // Type or member is obsolete
            _ => throw new ArgumentException($"Unknown signing type: {signingType}", nameof(signingType))
        };

    /// <summary>
    /// Returns true if the signing type requires the use of ESRP
    /// </summary>
    /// <param name="signingType">The type.</param>
    /// <returns>Returns true if the signing type requires the use of ESRP</returns>
    public static bool RequiresEsrpSigning(this SigningType signingType) =>
        signingType switch
        {
            SigningType.FlightSignAlways => true,
            SigningType.ReleaseSignAlways => true,
            _ => false
        };

    /// <summary>
    /// Returns true if the signing type can use ESRP
    /// </summary>
    /// <param name="signingType">The type.</param>
    /// <returns>Returns true if the signing type can use ESRP</returns>
    public static bool CanUseEsrpSigning(this SigningType signingType) =>
        signingType switch
        {
            SigningType.FlightSignAlways => true,
            SigningType.ReleaseSignAlways => true,
            SigningType.TestSignOnly => true,
            _ => false
        };

    /// <summary>
    /// Returns true if the signing type is a valid type
    /// </summary>
    /// <param name="signingType">The type.</param>
    /// <returns>Returns true if the signing type is a valid type</returns>
    public static bool IsValidSigningType(this SigningType signingType) =>
        signingType switch
        {
            SigningType.TestSignOnly => true,
            SigningType.FlightSignAlways => true,
            SigningType.ReleaseSignAlways => true,
            SigningType.NoSigning => true,
            _ => false
        };

    /// <summary>
    /// Returns true if the signing type requires some environment variable to be set
    /// </summary>
    /// <param name="signing">The type.</param>
    /// <returns>Returns true if the signing type requires some environment variable to be set</returns>
    public static bool RequiresEnvironmentVariables(this SigningType signingType) =>
         signingType switch
         {
            SigningType.FlightSignAlways => true,
            SigningType.ReleaseSignAlways => true,
            _ => false
        };
}
