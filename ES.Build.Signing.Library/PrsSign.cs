// <copyright file="PrsSign.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Library;

using System;
using System.Collections.Generic;
using System.Diagnostics;

/// <summary>
/// The PRS signing release signer.
/// </summary>
public sealed class PrsSign(IAuthenticodeEsrpSign esrpSign) : IAuthenticodeReleaseSign, IStrongNameReleaseSign
{
    private const string PrsTrueValue = "ALL";
    public const string SmartSigningEnabledValue = "1";
    private IAuthenticodeEsrpSign AuthenticodeEsrpSign { get; } = esrpSign;

    /// <summary>
    /// Determines whether configured to perform release signing.
    /// </summary>
    /// <returns>
    /// True if the environment is configured, false otherwise.
    /// </returns>
    public bool IsEnvironmentReleaseSignConfigured()
    {
        return PrsTrueValue.EqualsIgnoreCase(Variables.PRSSign);
    }

    /// <summary>
    /// Determines whether configured to perform smart signing.
    /// </summary>
    /// <returns>
    /// True if the environment is configured, false otherwise.
    /// </returns>
    public bool IsEnvironmentSmartSignConfigured()
    {
        return SmartSigningEnabledValue.Equals(Variables.SigningSmartSignEnabled);
    }

    /// <summary>
    /// Signs the specified files with the information provided in the scenario handle.
    /// </summary>
    /// <param name="scenarioHandle">The scenario handle.</param>
    /// <param name="signInfos">Data required to sign files.</param>
    /// <returns>
    /// True if the files were successfully signed, false otherwise.
    /// </returns>
    public bool AuthenticodeSign(ScenarioHandle scenarioHandle, List<SignInfo> signInfos)
    {
        ArgumentNullException.ThrowIfNull(scenarioHandle);

        Log.Info("Beginning PRS signing...");
        Stopwatch stopWatch = Stopwatch.StartNew();

        try
        {
            return AuthenticodeEsrpSign.AuthenticodeSign(scenarioHandle, signInfos);
        }
        finally
        {
            stopWatch.Stop();
            Log.Info($"Ending PRS signing : {stopWatch.ElapsedMilliseconds} milliseconds.");
        }
    }

    /// <summary>
    /// Signs the specified files with the provided key.
    /// </summary>
    /// <param name="key">The COPS ID to sign the files with.</param>
    /// <param name="signInfos">Data required to sign files.</param>
    /// <param name="signingType">The signing level to sign with.</param>
    /// <returns>True if the files were successfully signed, false otherwise.</returns>
    /// <remarks>The key is the certificate ID to send to PRS to sign the files with.</remarks>
    public bool StrongNameSign(string key, List<SignInfo> signInfos, SigningType signingType)
    {
        return AuthenticodeEsrpSign.StrongNameSign(key, signInfos, signingType);
    }
}