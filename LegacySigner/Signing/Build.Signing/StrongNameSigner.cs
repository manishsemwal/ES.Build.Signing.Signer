// <copyright file="StrongNameSigner.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace Microsoft.Build.Signing
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.Globalization;
    //using System.IO; Use Long versions of Path, Directory, and File
    using System.Linq;
    using Microsoft.Build.Signing.Properties;
    using Internal.Windows.Tools.Build.Utilities;

    /// <summary>
    /// The class responsible for performing the strong name signing operations.
    /// </summary>
    public class StrongNameSigner
    {
        private ISignInfoFactory SignInfoFactory { get; }
        private IStrongNameTestSign StrongNameTestSign { get; }
        private IPrsIdProvider PrsIdProvider { get; }
        private IStrongNameReleaseSign StrongNameReleaseSign { get; }
        private IAuthenticodeFlightSign AuthenticodeFlightSign { get; }
        private IAuthenticodeReleaseSign AuthenticodeReleaseSign { get; }
        private IDeferredSign DeferredSign { get; }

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
        /// <param name="urtVersion">The URT version. Can be null or empty (will default).</param>
        /// <param name="files">The files to sign.</param>
        /// <returns>True if the files were successfully signed, false otherwise.</returns>
        public bool Sign(
            SigningType? signingType,
            string key,
            string urtVersion,
            IEnumerable<string> files)
        {
            DateTime startTime = DateTime.UtcNow;

            try
            {
                if (string.IsNullOrWhiteSpace(key))
                {
                    throw new ArgumentException("Key is null or whitespace.", nameof(key));
                }

                if (files == null || !files.Any())
                {
                    throw new ArgumentException(string.Format(CultureInfo.InvariantCulture, "No files to sign. Please see '{0}' for help.", Settings.Default.SigningWiki));
                }

                IEnumerable<string> nonExistantFiles = files.Where(file => !LongFile.Exists(file));
                if (nonExistantFiles.Any())
                {
                    SignerErrors.SGNR0005(Environment.NewLine + string.Join(Environment.NewLine, nonExistantFiles));
                    return false;
                }

                // Convert the provided signing type if any
                SigningType actualType = ResolveSigningType(signingType);

                // Signing gets flie lists with duplciate entries.  Duplicate entries would cause
                // file in use exceptions in parallel operations.  Remove the duplicates and log
                // the existence of the duplicates to allow later cleanup of the producers.
                IEnumerable<string> distinctFiles = files.Distinct(StringComparer.OrdinalIgnoreCase);
                if (distinctFiles.Count() != files.Count())
                {
                    Trace.TraceInformation("StrongNameSigner::Sign files list contains duplicates");
                    List<string> orderedFiles = files.OrderBy(file => file).ToList<string>();

                    for (int index = 0; index < orderedFiles.Count - 1; index++)
                    {
                        if (string.Equals(orderedFiles[index], orderedFiles[index + 1], StringComparison.OrdinalIgnoreCase))
                        {
                            // Use TraceInfomation as TraceWarning would be a build break.
                            Trace.TraceInformation("File '{0}' and '{1}' seen as duplicates",
                                orderedFiles[index],
                                orderedFiles[index + 1]);
                        }
                    }

                    files = distinctFiles;
                }

                // Build SignInfo files for each file we'll attempt to sign
                List<SignInfo> signInfos = new List<SignInfo>();
                foreach (string fileName in files)
                {
                    signInfos.Add(SignInfoFactory.CreateStrongNameSignInfo(
                        fileName
                        ));
                }

                Trace.TraceInformation("Beginning strong name signing process...");
                bool signSuccessful = false;

                // Before post-build integration, sn_sign.pl that calls ntsign.cmd filters out any file whose strong name signing key is not "windows".
                if (key.Equals("windows", StringComparison.OrdinalIgnoreCase))
                {
                    if (actualType == SigningType.NoSigning)
                    {
                        Trace.TraceInformation("StrongNameSigner::Sign signing type NoSigning, returning without signing.");
                        // Nothing to do, just return
                        signSuccessful = true;
                    }
                    else
                    {
                        // Test signing should always happen, even before release signing. If test signing fails, don't bother release signing.
                        StrongNameTestSign.UrtVersion = urtVersion;
                        PrsId prsId = PrsIdProvider.GetPrsId(StrongNameTestSign.UrtVersion, actualType); // Use test signer's UrtVersion as it will return a default if urtVersion was null.

                        signSuccessful = StrongNameTestSign.StrongNameSign(key, signInfos);
                        if (signSuccessful &&
                            (actualType == SigningType.ReleaseSignAlways))
                        {
                            // If deferred signing is enabled, filter the list of binaries based on 
                            // inclusion/exclusion list and the list of servicing files
                            if (DeferredSign.IsEnabled())
                            {
                                signInfos = DeferredSign.FilterSignInfos(signInfos).ToList();
                            }

                            if (!signInfos.Any() && DeferredSign.IsEnabled())
                            {
                                Trace.TraceInformation("Skipping signing as all files met deferred signing filters.");
                                signSuccessful = true;
                            }
                            else
                            {
                                signSuccessful = StrongNameReleaseSign.StrongNameSign(prsId.Id, signInfos);
                            }
                        }
                    }

                    if (signSuccessful)
                    {
                        Trace.TraceInformation("Strong name signing process completed successfully.");
                    }
                    else
                    {
                        Trace.TraceError("Strong name signing process failed.");
                    }
                }
                else
                {
                    Trace.TraceInformation("Provided key '{0}' was not 'windows'. Skipping strong name signing.", key);
                    signSuccessful = true;
                }

                return signSuccessful;
            }
            finally
            {
                DateTime endTime = DateTime.UtcNow;
                Trace.TraceInformation("Strong Name signing elapsed execution time: {0} ms", endTime.Subtract(startTime).TotalMilliseconds);
            }
        }

        private SigningType ResolveSigningType(SigningType? inputSigningType)
        {
            SigningType signingType = PrsIdProvider.GetSigningTypeByPolicy();
            var officialBuild = !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("OFFICIAL_BUILD_MACHINE"));

            if (inputSigningType.HasValue)
            {
                switch (inputSigningType.Value)
                {
                    case SigningType.FlightSignBuildConfigured:
                        signingType = SigningType.FlightSignAlways;
                        break;
                    case SigningType.ReleaseSignBuildConfigured:
                        signingType = SigningType.ReleaseSignAlways;
                        break;
                    default:
                        signingType = inputSigningType.Value;
                        break;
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

            return signingType;
        }
    }
}
