// <copyright file="StrongNameSigner.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

// Ignore Spelling: urt authen

namespace ES.Build.Signing.Library;

using ES.Build.Signing.Data.Extensions;

/// <summary>
/// The class responsible for performing the strong name signing operations.
/// </summary>
public class StrongNameSigner
{
    private readonly ISignInfoFactory SignInfoFactory;
    private readonly IStrongNameTestSign StrongNameTestSign;
    private readonly IPrsIdProvider PrsIdProvider;
    private readonly IStrongNameReleaseSign StrongNameReleaseSign;
    private readonly IAuthenticodeFlightSign AuthenticodeFlightSign;
    private readonly IAuthenticodeReleaseSign AuthenticodeReleaseSign;
    private readonly IDeferredSign DeferredSign;

    public StrongNameSigner(
        ISignInfoFactory infoFactory,
        IStrongNameTestSign snTestSign,
        IPrsIdProvider idProvider,
        IStrongNameReleaseSign snReleaseSign,
        IAuthenticodeFlightSign authenFlightSign,
        IAuthenticodeReleaseSign authenReleaseSign,
        IDeferredSign deferred)
    {
        SignInfoFactory = infoFactory;
        StrongNameTestSign = snTestSign;
        PrsIdProvider = idProvider;
        StrongNameReleaseSign = snReleaseSign;
        AuthenticodeFlightSign = authenFlightSign;
        AuthenticodeReleaseSign = authenReleaseSign;
        DeferredSign = deferred;
    }

    /// <summary>
    /// Signs the specified files appropriately.
    /// </summary>
    /// <param name="signingType">The type of signing to perform.</param>
    /// <param name="key">The name of the key used for test signing.</param>
    /// <param name="files">The files to sign.</param>
    /// <returns>True if the files were successfully signed, false otherwise.</returns>
    public bool Sign(
        SigningType? signingType,
        string key,
        List<string> files)
    {
        DateTime startTime = DateTime.UtcNow;

        try
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                throw new ArgumentException("Key is null or whitespace.", nameof(key));
            }

            if (files.IsNullOrEmpty())
            {
                throw new ArgumentException($"No files to sign. Please see '{LogConstants.SigningWiki}' for help.");
            }

            List<string> nonExistantFiles = files.Where(file => !RetryFileHelper.FileExists(file)).ToList();
            if (nonExistantFiles.Count != 0)
            {
                Log.Error(ErrorCodes.FileAccessError, $"Unable to find or access the following files: {Environment.NewLine + string.Join(Environment.NewLine, nonExistantFiles)}");
                return false;
            }

            // Convert the provided signing type if any
            SigningType actualType = ResolveSigningType(signingType);

            // Signing gets file lists with duplicate entries.  Duplicate entries would cause
            // file in use exceptions in parallel operations.  Remove the duplicates and log
            // the existence of the duplicates to allow later cleanup of the producers.
            List<string> distinctFiles = files.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            if (distinctFiles.Count != files.Count)
            {
                Log.Info("StrongNameSigner::Sign files list contains duplicates");
                List<string> orderedFiles = [.. files.OrderBy(file => file)];

                for (int index = 0; index < orderedFiles.Count - 1; index++)
                {
                    if (string.Equals(orderedFiles[index], orderedFiles[index + 1], StringComparison.OrdinalIgnoreCase))
                    {
                        // Use TraceInfomation as TraceWarning would be a build break.
                        Log.Info($"File '{orderedFiles[index]}' and '{orderedFiles[index + 1]}' seen as duplicates");
                    }
                }

                files = distinctFiles;
            }

            // Build SignInfo files for each file we'll attempt to sign
            List<SignInfo> signInfos = [];
            foreach (string fileName in files)
            {
                signInfos.Add(SignInfoFactory.CreateStrongNameSignInfo(
                    fileName,
                    actualType
                    ));
            }

            Log.Info("Beginning strong name signing process...");
            bool signSuccessful = false;

            // Before post-build integration, sn_sign.pl that calls ntsign.cmd filters out any file whose strong name signing key is not "windows".
            if (key.Equals("windows", StringComparison.OrdinalIgnoreCase))
            {
                if (actualType == SigningType.NoSigning)
                {
                    Log.Info("StrongNameSigner::Sign signing type NoSigning, returning without signing.");
                    // Nothing to do, just return
                    signSuccessful = true;
                }
                else
                {
                    // Test signing should always happen, even before release signing. If test signing fails, don't bother release signing.
                    signSuccessful = StrongNameTestSign.StrongNameSign(key, signInfos, SigningType.TestSignOnly);
                    if (signSuccessful &&
                        (actualType == SigningType.ReleaseSignAlways))
                    {
                        // If deferred signing is enabled, filter the list of binaries based on
                        // inclusion/exclusion list and the list of servicing files
                        if (DeferredSign.IsEnabled())
                        {
                            signInfos = [.. DeferredSign.FilterSignInfos(signInfos)];
                        }

                        if (signInfos.Count == 0 && DeferredSign.IsEnabled())
                        {
                            Log.Info("Skipping signing as all files met deferred signing filters.");
                            signSuccessful = true;
                        }
                        else
                        {
                            PrsId prsId = PrsIdProvider.GetStrongNamePrsId(actualType);
                            if (prsId.Id is null) // If we don't have a PRS ID, we can't sign.
                            {
                                Log.Error(ErrorCodes.PrsIdInvalidError, $"Unable to find PRS ID for signing type '{actualType}'.");
                                signSuccessful = false;
                            }
                            else
                            {
                                signSuccessful = StrongNameReleaseSign.StrongNameSign(prsId.Id, signInfos, actualType);
                            }
                        }
                    }
                }

                if (signSuccessful)
                {
                    Log.Info("Strong name signing process completed successfully.");
                }
                else
                {
                    Log.Info("Strong name signing process failed.");
                }
            }
            else
            {
                Log.Info($"Provided key '{key}' was not 'windows'. Skipping strong name signing.");
                signSuccessful = true;
            }

            return signSuccessful;
        }
        finally
        {
            DateTime endTime = DateTime.UtcNow;
            Log.Info($"Strong Name signing elapsed execution time: {endTime.Subtract(startTime).TotalMilliseconds} ms");
        }
    }

    private SigningType ResolveSigningType(SigningType? inputSigningType)
    {
        SigningType signingType = PrsIdProvider.GetSigningTypeByPolicy();
        bool officialBuild = !string.IsNullOrEmpty(Variables.OfficialBuildMachine);

        if (inputSigningType.HasValue)
        {
            signingType = inputSigningType.Value;
        }

        // The following checks make sure build remotes are not configured wrong for signing.  Removing these would result in a
        // number of broken builds when someone tries to use "build" rather than "bcz" or one of the other build remote aliases
        else if (signingType.RequiresEnvironmentVariables() && AuthenticodeFlightSign.IsEnvironmentFlightSignConfigured())
        {
            if (officialBuild && (signingType != SigningType.FlightSignAlways))
            {
                throw new SignerException($"Environment variables for flight Sign do not match policy file value of {signingType}");
            }
        }
        else if (signingType.RequiresEnvironmentVariables() && AuthenticodeReleaseSign.IsEnvironmentReleaseSignConfigured())
        {
            if (officialBuild && (signingType != SigningType.ReleaseSignAlways))
            {
                throw new SignerException($"Environment variables for Release Sign do not match policy file value of {signingType}");
            }
        }
        else
        {
            if (officialBuild && (signingType != SigningType.TestSignOnly))
            {
                throw new SignerException($"Environment variables do not match policy file value of {signingType}");
            }
        }

        return signingType;
    }
}