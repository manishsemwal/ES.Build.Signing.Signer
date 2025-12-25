// ----------------------------------------------------------------------------------------
// <copyright file="DeferredSign.cs" company="Microsoft">
//      Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Signing.Razzle
{
    using Microsoft.Build.Signing.Razzle.Properties;
    using Microsoft.Internal.Windows.Tools.Build.Utilities;
    using System;
    using System.Collections.Generic;
    using System.ComponentModel.Composition;
    //using System.IO; Use Long versions of Path, Directory, and File
    using System.Linq;
    using System.Text.RegularExpressions;


    /// <summary>
    /// Filters files sent to release signing by the deferred signing logic
    /// </summary>
    public sealed class DeferredSign : IDeferredSign
    {
        public const string WsdDelaySign = "WSD_DELAYSIGN";
        private readonly string SigningFilterOptionsFilePath;

        private IEnumerable<Regex> FileExclusionPatterns = Enumerable.Empty<Regex>();
        private IEnumerable<Regex> FileInclusionPatterns = Enumerable.Empty<Regex>();
        private ISigningTelemetry SigningTelemetry { get; }

        public DeferredSign(string signingFilterOptionsFilePath, ISigningTelemetry signingTelemetry = null)
        {
            if (String.IsNullOrWhiteSpace(signingFilterOptionsFilePath))
            {
                throw new ArgumentException("Invalid Deferred signing options file path.");
            }

            this.SigningTelemetry = signingTelemetry;
            this.SigningFilterOptionsFilePath = Environment.ExpandEnvironmentVariables(signingFilterOptionsFilePath);
        }

        /// <summary>
        /// Filters the files sent to release signing based on the deferred signing configuration
        /// </summary>
        public IEnumerable<SignInfo> FilterSignInfos(IEnumerable<SignInfo> signInfos)
        {
            SetupDeferredSignFilterConfig();
            return FilterFileNames(signInfos);
        }

        /// <summary>
        /// Checks if deferred signing is enabled
        /// </summary>
        public bool IsEnabled()
        {
            string envDelayedSign = Environment.GetEnvironmentVariable(DeferredSign.WsdDelaySign);
            // Sign less is available if WSD_DELAYED_SIGN environment variable is true and configuration file exists
            return !String.IsNullOrWhiteSpace(envDelayedSign) && LongFile.Exists(this.SigningFilterOptionsFilePath);
        }

        #region Helper Methods
        private IEnumerable<SignInfo> FilterFileNames(IEnumerable<SignInfo> files)
        {
            var signingType = files.FirstOrDefault().SigningType;
            var filteredFiles = files.Where(f =>
               // Filter out the file if it matches any exclusion filters ...
               !FileExclusionPatterns.Any(r => r.IsMatch(LongPath.GetFileName(f.FileName)))
               // ... unless it matches an inclusion filter.
               || FileInclusionPatterns.Any(r => r.IsMatch(LongPath.GetFileName(f.FileName)))
            ).ToList();

            var deferedSignFiles = files
                 .Select(x => x.FileName)
                 .Except(filteredFiles.Select(x => x.FileName))
                 .ToList();
            this.DeferredSignOperationTelemetry(deferedSignFiles, signingType, DeferredSign.WsdDelaySign);

            return filteredFiles;
        }

        private void SetupDeferredSignFilterConfig()
        {
            string jsonString = String.Empty;
            try
            {
                jsonString = LongFile.ReadAllText(this.SigningFilterOptionsFilePath);
            }
            catch(System.IO.FileNotFoundException){
                //proceed silently if file not found, this will ignore [Sign Less] filtering
            }

            SigningFilterOptions signingFilterOptions = Newtonsoft.Json.JsonConvert.DeserializeObject<SigningFilterOptions>(jsonString);

            if(signingFilterOptions != null)
            {
                if(signingFilterOptions.Exclusions != null && signingFilterOptions.Exclusions.Any())
                {
                    FileExclusionPatterns = signingFilterOptions.Exclusions.Select(e => new Regex(e, RegexOptions.IgnoreCase | RegexOptions.Singleline));
                }
                if(signingFilterOptions.Inclusions != null && signingFilterOptions.Inclusions.Any())
                {
                    FileInclusionPatterns = signingFilterOptions.Inclusions.Select(e => new Regex(e, RegexOptions.IgnoreCase | RegexOptions.Singleline));
                }
            }
        }

        /// <summary>
        /// Emits telemetry about a deferredsign operation
        /// </summary>
        /// <param name="files">Files list to be signed</param>
        /// <param name="signType">The type of signing to perform</param>
        /// <param name="scenarioName">The deferred sign scenario names</param>
        private void DeferredSignOperationTelemetry(List<string> files, SigningType signType, string scenarioName)
        {
            if (files?.Count > 0 && this.SigningTelemetry != null)
            {
                this.SigningTelemetry.WriteSigningOperationTelemetry(files, signType, scenarioName, true, new TimeSpan());
            }
        }
        #endregion
    }

    public class SigningFilterOptions
    {
        public IEnumerable<string> Exclusions { get; set; }
        public IEnumerable<string> Inclusions { get; set; }
    }
}