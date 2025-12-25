// ----------------------------------------------------------------------------------------
// <copyright file="PrsSign.cs" company="Microsoft">
//      Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Signing.Razzle
{
    using System;
    using System.Collections.Generic;
    using System.Collections.ObjectModel;
    using System.ComponentModel.Composition;
    using System.Diagnostics;
    using System.Globalization;
    //using System.IO; Use Long versions of Path, Directory, and File
    using System.Linq;
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;
    using Microsoft.Build.Common.OsgTools;
    using Microsoft.Build.Signing.Razzle.Properties;
    using Microsoft.Internal.Windows.Tools.Build.Utilities;

    /// <summary>
    /// The PRS signing release signer.
    /// </summary>
    public sealed class PrsSign : IAuthenticodeReleaseSign, IStrongNameReleaseSign
    {
        private const string PrsSigningFiles = "PrsSigningFiles";
        private const string PrsSigningRetry = "PrsSigningRetry";
        private const string ToolSubmitToPrs = "SubmitToPrs";

        public const string SmartSigningConfigKey = "signing.smartsign.enabled";
        public const string SmartSigningEnabledValue = "1";
        public const string SubmitToPrsMaxAttemptsConfigKey = "signing.prss.submittoprsmaxattempts";
        public const string PrsMinRetryWaitConfigKey = "signing.prss.minretrywaitseconds";
        public const string PrsMaxRetryWaitConfigKey = "signing.prss.maxretrywaitseconds";

        private IBuildConfigProvider BuildConfig { get; }
        private IAuthenticodeEsrpSign AuthenticodeEsrpSign { get; }

        public PrsSign(IBuildConfigProvider buildConfig, IAuthenticodeEsrpSign esrpSign)
        {
            BuildConfig = buildConfig;
            AuthenticodeEsrpSign = esrpSign;
        }

        /// <summary>
        /// Determines whether configured to perform release signing.
        /// </summary>
        /// <returns>
        /// True if the environment is configured, false otherwise.
        /// </returns>
        public bool IsEnvironmentReleaseSignConfigured()
        {
            const string PrsTrueValue = "ALL";
            string windowsPrsSign = Environment.GetEnvironmentVariable("_PRS_SIGN");
            return PrsTrueValue.EqualsIgnoreCase(windowsPrsSign);
        }

        /// <summary>
        /// Determines whether configured to perform smart signing.
        /// </summary>
        /// <returns>
        /// True if the environment is configured, false otherwise.
        /// </returns>
        public bool IsEnvironmentSmartSignConfigured()
        {
            var smartSignEnabled = BuildConfig.GetConfig(SmartSigningConfigKey);
            return SmartSigningEnabledValue.Equals(smartSignEnabled);
        }

        /// <summary>
        /// Signs the specified files with the information provided in the scenario handle.
        /// </summary>
        /// <param name="scenarioHandle">The scenario handle.</param>
        /// <param name="signInfos">Data required to sign files.</param>
        /// <returns>
        /// True if the files were successfully signed, false otherwise.
        /// </returns>
        public bool AuthenticodeSign(ScenarioHandle scenarioHandle, IEnumerable<SignInfo> signInfos)
        {
            if (scenarioHandle == null)
            {
                throw new ArgumentNullException(nameof(scenarioHandle));
            }

            Trace.TraceInformation("Beginning PRS signing...");
            var stopWatch = Stopwatch.StartNew();

            try
            {
                return AuthenticodeEsrpSign.AuthenticodeSign(scenarioHandle, signInfos);
            }
            finally
            {
                stopWatch.Stop();
                Trace.TraceInformation("Ending PRS signing : {0} milliseconds.\n", stopWatch.ElapsedMilliseconds);
            }
        }

        /// <summary>
        /// Signs the specified files with the provided key.
        /// </summary>
        /// <param name="key">The COPS ID to sign the files with.</param>
        /// <param name="signInfos">Data required to sign files.</param>
        /// <returns>True if the files were successfully signed, false otherwise.</returns>
        /// <remarks>The key is the certificate ID to send to PRS to sign the files with.</remarks>
        public bool StrongNameSign(long key, IEnumerable<SignInfo> signInfos)
        {
            return AuthenticodeEsrpSign.StrongNameSign(key, signInfos);
        }
    }
}
