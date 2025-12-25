// <copyright file="AuthenticodeSigner.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace Microsoft.Build.Signing
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.Linq;
    using Microsoft.Internal.Windows.Tools.Build.Utilities;

    public enum SigningResult
    {
        /// <summary>
        /// Unknown result
        /// </summary>
        Unknown,
        /// <summary>
        /// Passed AllowList checks
        /// </summary>
        AllowListOk,
        /// <summary>
        /// signing succeeded
        /// </summary>
        Success,
        /// <summary>
        /// Failure of any type
        /// </summary>
        Failure
    }

    /// <summary>
    /// The class responsible for performing the authenticode signing operations.
    /// </summary>
    public class AuthenticodeSigner
    {
#pragma warning disable IDE1006 // Naming Styles
        private string prsPerfMinKey = "signing.prssimulation.minmilliseconds";
#pragma warning restore IDE1006 // Naming Styles
#pragma warning disable IDE1006 // Naming Styles
        private string prsPerfMaxKey = "signing.prssimulation.maxmilliseconds";
#pragma warning restore IDE1006 // Naming Styles
        public const string DisabledScenarioKey = "signing.policy.disabledscenarios";
        public const string FilteringStageKey = "signing.policy.filtersigning";

        private string[] DisabledScenarios;

        private IBuildConfigProvider BuildConfig { get; }
        private IAllowListVerifier AllowListVerifier { get; }
        private ISignInfoFactory SignInfoFactory { get; }
        private IAuthenticodeReleaseSign AuthenticodeReleaseSign { get; }
        private IAuthenticodeTestSign AuthenticodeTestSign { get; }
        private IAuthenticodeFlightSign AuthenticodeFlightSign { get; }
        private IScenarioFilterProvider ScenarioFilterProvider { get; }
        private IDeferredSign DeferredSign { get; }

        public AuthenticodeSigner(
            IBuildConfigProvider buildConfig,
            IAllowListVerifier allowList,
            ISignInfoFactory infoFactory,
            IAuthenticodeReleaseSign authenRelease,
            IAuthenticodeTestSign authenTest,
            IAuthenticodeFlightSign authenFlight,
            IScenarioFilterProvider scenFilter,
            IDeferredSign deferred)
        {
            BuildConfig = buildConfig;
            AllowListVerifier = allowList;
            SignInfoFactory = infoFactory;
            AuthenticodeReleaseSign = authenRelease;
            AuthenticodeTestSign = authenTest;
            AuthenticodeFlightSign = authenFlight;
            ScenarioFilterProvider = scenFilter;
            DeferredSign = deferred;

            DisabledScenarios = buildConfig.GetConfig(DisabledScenarioKey, string.Empty)
                .Split(",".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < DisabledScenarios.Length; i++)
            {
                DisabledScenarios[i] = DisabledScenarios[i].Trim();
            }
        }

        /// <summary>
        /// Signs the specified files with the details in the scenario.
        /// </summary>
        /// <param name="signingType">The type of signing to perform.</param>
        /// <param name="scenarioHandle">The scenario handle.</param>
        /// <param name="files">The files to sign.</param>
        /// <returns>True if the files were successfully signed, false otherwise.</returns>
        public bool Sign(SigningType signingType, ScenarioHandle scenarioHandle, IEnumerable<string> files)
        {
            if (scenarioHandle == null)
            {
                throw new ArgumentNullException(nameof(scenarioHandle));
            }

            if (scenarioHandle.SigningType != signingType)
            {
                throw new ArgumentException("signingType and scenarioHandle.SigningType must match");
            }
            return Sign(scenarioHandle, files);
        }

        /// <summary>
        /// Signs the specified files with the details in the scenario.
        /// </summary>
        /// <param name="scenarioHandle">The scenario handle.</param>
        /// <param name="files">The files to sign.</param>
        /// <returns>True if the files were successfully signed, false otherwise.</returns>
        public bool Sign(ScenarioHandle scenarioHandle, IEnumerable<string> files)
        {
            DateTime startTime = DateTime.UtcNow;
            SigningResult signSuccessful = SigningResult.Unknown;
            List<SignInfo> signInfos = new List<SignInfo>();

            try
            {
                if (scenarioHandle == null)
                {
                    throw new ArgumentNullException(nameof(scenarioHandle));
                }

                if (DisabledScenarios.Contains(scenarioHandle.Scenario.Name, StringComparer.OrdinalIgnoreCase))
                {
                    scenarioHandle.SigningType = SigningType.NoSigning;
                }

                if (files == null || !files.Any())
                {
                    Trace.TraceError("No files to sign.");
                    return false;
                }

                if (string.Equals("all",
                    BuildConfig.GetConfig(FilteringStageKey, string.Empty),
                       StringComparison.OrdinalIgnoreCase))
                {
                    if (FilterSigning(scenarioHandle))
                    {
                        signSuccessful = SigningResult.Success;
                        return true;
                    }
                }

                IEnumerable<string> nonExistantFiles = files.Where(file => !LongFile.Exists(file));
                if (nonExistantFiles.Any())
                {
                    SignerErrors.SGNR0005(Environment.NewLine + string.Join(Environment.NewLine, nonExistantFiles));
                    return false;
                }

                // Signing gets file lists with duplicate entries.  Duplicate entries would cause
                // file in use exceptions in parallel operations.  Remove the duplicates and log
                // the existence of the duplicates to allow later cleanup of the producers.
                IEnumerable<string> distinctFiles = files.Distinct(StringComparer.OrdinalIgnoreCase);
                if (distinctFiles.Count() != files.Count())
                {
                    Trace.TraceInformation("AuthenticodeSigner::Sign files list contains duplicates");
                    List<string> orderedFiles = files.OrderBy(file => file).ToList<string>();

                    for (int index = 0; index < orderedFiles.Count - 1; index++)
                    {
                        if (string.Equals(
                                orderedFiles[index],
                                orderedFiles[index + 1],
                                StringComparison.OrdinalIgnoreCase))
                        {
                            // Use TraceInfomation as TraceWarning would be a build break.
                            Trace.TraceInformation(
                                "File '{0}' and '{1}' seen as duplicates",
                                orderedFiles[index],
                                orderedFiles[index + 1]);
                        }
                    }

                    files = distinctFiles;
                }

                Trace.TraceInformation(
                    "Beginning authenticode signing process for " + scenarioHandle.SigningType.ToString());

                // First check for certificates with AllowList and files not on the list
                signSuccessful = scenarioHandle.CertificateInfos.All(
                    certificateInfo =>
                        AllowListVerifier.VerifyAllowList(
                            certificateInfo,
                            files,
                            scenarioHandle.SigningType == SigningType.TestSignOnly)
                    )
                    ? SigningResult.AllowListOk
                    : signSuccessful = SigningResult.Failure;
                // No need to write a generic error as VerifyAllowList writes a specific error

                // Build SignInfo files for each file we'll attempt to sign
                foreach (string fileName in files)
                {
                    signInfos.Add(
                        SignInfoFactory.CreateSignInfo(
                            fileName,
                            scenarioHandle.BinaryId,
                            string.Empty,
                            scenarioHandle.Scenario.Name,
                            scenarioHandle.SigningType
                            ));
                }

                // Second do test signing if applicable
                if (signSuccessful != SigningResult.Failure)
                {
                    // Skip test signing if we were specifically asked to
                    if (scenarioHandle.SigningType == SigningType.TestSignOnly &&
                        scenarioHandle.SkipTest == false ||
                        AuthenticodeReleaseSign.IsEnvironmentSmartSignConfigured())
                    {
                        signSuccessful = AuthenticodeTestSign.AuthenticodeSign(
                            scenarioHandle,
                            signInfos)
                            ? SigningResult.Success
                            : SigningResult.Failure;
                    }
                }

                // If deferred signing is enabled, filter the list of binaries based on 
                // inclusion/exclusion list and the list of servicing files 
                if (signInfos.Any() &&
                    signSuccessful != SigningResult.Failure &&
                    DeferredSign.IsEnabled() &&
                    scenarioHandle.SigningType != SigningType.TestSignOnly)
                {
                    signInfos = DeferredSign.FilterSignInfos(signInfos).ToList();

                    if (!signInfos.Any())
                    {
                        Trace.TraceInformation("Skipping signing as all files met deferred signing filters.");
                    }
                }

                // Third do production signing if requested
                if (signInfos.Any() &&
                    signSuccessful != SigningResult.Failure &&
                    scenarioHandle.SigningType != SigningType.TestSignOnly &&
                    scenarioHandle.SigningType != SigningType.NoSigning)
                {
                    if ((scenarioHandle.PrsId != null) && (scenarioHandle.PrsId.Id != 0))
                    {
                        SimulatePrsPerf();

                        switch (scenarioHandle.SigningType)
                        {
                            case SigningType.FlightSignBuildConfigured:
                                throw new SignerException(FormattableString.Invariant($"Unexpected signing type {scenarioHandle.SigningType}"));
                            //break;
                            case SigningType.FlightSignAlways:
                                signSuccessful = AuthenticodeFlightSign.AuthenticodeDigestSign(
                                    scenarioHandle,
                                    signInfos)
                                    ? SigningResult.Success
                                    : SigningResult.Failure;
                                break;
                            case SigningType.ReleaseSignBuildConfigured:
                                throw new SignerException(FormattableString.Invariant($"Unexpected signing type {scenarioHandle.SigningType}"));
                            //break;
                            case SigningType.ReleaseSignAlways:
                                if (FilterSigning(scenarioHandle))
                                {
                                    signSuccessful = SigningResult.Success;
                                }
                                else
                                {
                                    signSuccessful = AuthenticodeReleaseSign.AuthenticodeSign(
                                        scenarioHandle,
                                        signInfos)
                                        ? SigningResult.Success
                                        : SigningResult.Failure;
                                }
                                break;
                            default:
                                Trace.TraceError(
                                    "Authenticode signing does not support SigningType '{0}'",
                                    scenarioHandle.SigningType.ToString());
                                signSuccessful = SigningResult.Failure;
                                break;
                        }
                    }
                    else
                    {
                        Trace.TraceInformation("Skipping production signing per signing policy");
                    }
                }

                // Final status of signing
                if (signSuccessful == SigningResult.Success)
                {
                    if (scenarioHandle.SkipSigninfoGeneration == false)
                    {
                        SignInfoFactory.WriteUniqueSignInfos(signInfos);
                    }
                }

                return (signSuccessful != SigningResult.Failure);
            }
            catch (Exception e)
            {
                Trace.TraceInformation("Failing authenticode signing based on exception {0}", e);
                signSuccessful = SigningResult.Failure;
                throw;
            }
            finally
            {
                string traceMessage;
                switch (signSuccessful)
                {
                    case SigningResult.Success:
                        traceMessage = "Process completed successfully.";
                        break;
                    case SigningResult.Failure:
                        traceMessage = "Signing process failed.";
                        break;
                    case SigningResult.AllowListOk:
                        traceMessage = "Process did not sign based on configuration.";
                        break;
                    default:
                        traceMessage = "Internal error.";
                        break;
                }
                DateTime endTime = DateTime.UtcNow;
                Trace.TraceInformation(
                    "Authenticode signing elapsed execution time: {0} ms. {1}",
                    endTime.Subtract(startTime).TotalMilliseconds, traceMessage);
            }
        }

        public bool FilterSigning(ScenarioHandle scenarioHandle)
        {
            // If we are filtering scenarios that is a fast path out
            var filterScenarios = ScenarioFilterProvider.GetScenarios(scenarioHandle.Architecture)?.ToList() ?? new List<Scenario>();
            if (filterScenarios.Any() && !filterScenarios.Contains(scenarioHandle.Scenario))
            {
                Trace.TraceInformation("Skipping signing as scenario {0} did not match the scenario filter.", scenarioHandle.Scenario.Name);
                return true;
            }
            if (string.Equals(scenarioHandle.Architecture, "any", StringComparison.OrdinalIgnoreCase))
            {
                filterScenarios = ScenarioFilterProvider.GetScenarios(Environment.GetEnvironmentVariable("_BuildArch"))?.ToList() ?? new List<Scenario>();
                if (filterScenarios.Any() && !filterScenarios.Contains(scenarioHandle.Scenario))
                {
                    Trace.TraceInformation("Skipping signing as scenario {0} did not match the scenario filter.", scenarioHandle.Scenario.Name);
                    return true;
                }
            }
            return false;
        }

        private void SimulatePrsPerf()
        {
            int prsPerfMin = 0;
            int prsPerfMax = 0;

            try
            {
                string minValue = BuildConfig.GetConfig(prsPerfMinKey);
                if (!string.IsNullOrEmpty(minValue))
                {
                    if (!int.TryParse(minValue, out prsPerfMin))
                    {
                        prsPerfMin = 0;
                    }
                }
            }
            catch { }

            try
            {
                string maxValue = BuildConfig.GetConfig(prsPerfMaxKey);
                if (!string.IsNullOrEmpty(maxValue))
                {
                    if (!int.TryParse(maxValue, out prsPerfMax))
                    {
                        prsPerfMax = 0;
                    }
                }
            }
            catch { }

            if ((prsPerfMin > 0) || (prsPerfMax > 0))
            {
                Random rand = new Random();
                int simulatedPrsDelayInMs = rand.Next(prsPerfMin, Math.Max(prsPerfMin, prsPerfMax));

                Trace.TraceInformation("PrsPerfSimulation generated sleep of {0} ms", simulatedPrsDelayInMs);
                System.Threading.Thread.Sleep(simulatedPrsDelayInMs);
            }
        }
    }
}
