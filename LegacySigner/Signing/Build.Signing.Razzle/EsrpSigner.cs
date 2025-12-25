// ----------------------------------------------------------------------------------------
// <copyright file="PrsSign.cs" company="Microsoft">
//      Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Signing.Razzle
{
    using Microsoft.Build.Common.OsgTools;
    using Microsoft.Build.Signing.Razzle.Properties;
    using Microsoft.Internal.Windows.Tools.Build;
    using Microsoft.Internal.Windows.Tools.Build.Utilities;
    using MS.Ess.EsrpClient.Contracts.Sign.V1;
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.Globalization;
    //using System.IO; Use Long versions of Path, Directory, and File
    using System.Linq;
    using System.Security.Cryptography;
    using System.Security.Cryptography.X509Certificates;
    using System.Text;
    using System.Threading;
    using static System.FormattableString;

    /// <summary>
    /// The PRS signing release signer.
    /// </summary>
    public sealed class EsrpSigner : IAuthenticodeEsrpSign
    {
        public const string EsrpClientFlightLoadConfigKey = "signing.prss.esrpclientflightloadpercentage";
        public const string EsrpClientMaxAttemptsConfigKey = "signing.prss.esrpclientmaxattempts";
        public const string EsrpClientAuthenticationConfigKey = "signing.prss.esrpclientauthjson";
        public const string EsrpClientPerformanceTargetConfigKey = "signing.prss.esrpclientperformancetarget";
        public const string EsrpClientLazyScan = "signing.prss.lazyscan";
        public const string PrsMinRetryWaitConfigKey = "signing.prss.minretrywaitseconds";
        public const string PrsMaxRetryWaitConfigKey = "signing.prss.maxretrywaitseconds";
        public const string WbaBuildGuidEnv = "WBA_BUILDGUID";
        public const string WbaBuildPlatformGuidEnv = "WBA_BUILDPLATFORMGUID";
        public const string WbaBuildBranchEnv = "WBA_BUILDBRANCH";
        public const string KeysetDoesNotExist = "System.Security.Cryptography.CryptographicException: Keyset does not exist";

        private const string SignedAttributesJoin = " /sa ";
        private const string RemoveMarkerCheckValue = "/rmc";
        private const string SignedAttributeName = "SIGNEDATTRIBUTE";
        private const string EsrpClientSaveLogConfigKey = "signing.policy.saveesrplog";

        public const int CspContainerTypeRSA = 1;
        public const int CspContainerTypeDSA = 13;

        private IBuildConfigProvider BuildConfig { get; }
        private IProcessExecutor ProcessExecutor { get; }
        private ISigningTelemetry SigningTelemetry { get; }
        private ICertificateFileAndStoreWrapper CertificateFileAndStoreWrapper { get; }
        private ISigningToolsPathProvider SigningToolsPathProvider { get; }

        public EsrpSigner(
            IBuildConfigProvider buildConfig,
            IProcessExecutor processExecutor,
            ISigningTelemetry signingTelemetry,
            ICertificateFileAndStoreWrapper certificateFileAndStoreWrapper,
            ISigningToolsPathProvider signingToolProvider,
            string esrpFailedLogPath,
            string esrpPerformanceLogPath,
            string esrpConfigPath)
        {
            BuildConfig = buildConfig;
            ProcessExecutor = processExecutor;
            SigningTelemetry = signingTelemetry;
            CertificateFileAndStoreWrapper = certificateFileAndStoreWrapper;
            SigningToolsPathProvider = signingToolProvider;
            EsrpFailedLogPath = esrpFailedLogPath;
            EsrpPerformanceLogPath = esrpPerformanceLogPath;
            EsrpConfigPath = esrpConfigPath;

            Random = new Random();
        }

        /// <summary>
        /// Get the path for where output files for failed signing operations go
        /// </summary>
        public string EsrpFailedLogPath { get; }

        /// <summary>
        /// Get the path for where output files for signing operations that missed performance target go
        /// </summary>
        public string EsrpPerformanceLogPath { get; }

        /// <summary>
        /// Gets or sets the path to the policy fragments
        /// </summary>
        public string EsrpConfigPath { get; }

        /// <summary>
        /// Random number generator used to determine if calls go to SubmitToPrs or EsrpClient
        /// </summary>
        private Random Random { get; }

        /// <summary>
        /// Gets the percentage of load migrated to Esrp from SubmitToPrs paths
        /// </summary>
        public int EsrpFlightLoadPercentage => int.Parse(BuildConfig.GetConfig(EsrpClientFlightLoadConfigKey, "0"), CultureInfo.InvariantCulture);

        /// <summary>
        ///  Gets the maximum attempts for signign iwth EsrpClient
        /// </summary>
        public int EsrpMaxAttempts => int.Parse(BuildConfig.GetConfig(EsrpClientMaxAttemptsConfigKey, "1"), CultureInfo.InvariantCulture);

        /// <summary>
        /// Gets the maximum wait time between retries.
        /// </summary>
        public int MaxRetryWaitSeconds => int.Parse(BuildConfig.GetConfig(PrsMaxRetryWaitConfigKey, "60"), CultureInfo.InvariantCulture);

        /// <summary>
        /// Gets the minimum wait time between retries.
        /// </summary>
        public int MinRetryWaitSeconds => int.Parse(BuildConfig.GetConfig(PrsMinRetryWaitConfigKey, "1"), CultureInfo.InvariantCulture);

        /// <summary>
        /// Gets or sets the performance taget for esrp signing.  Operations that run longer will have
        /// their output files saved but not marked as failure
        /// </summary>
        public TimeSpan EsrpPerformanceTarget => TimeSpan.Parse(BuildConfig.GetConfig(EsrpClientPerformanceTargetConfigKey, "00:02:00"), CultureInfo.InvariantCulture);

        /// <summary>
        /// Updates the supplied DynamicSigningData object.
        /// </summary>
        /// <param name="dynamicSigningData">The DynamicSigningData to update</param>
        /// <param name="certificateInfo">The certificate information</param>
        /// <param name="scenarioHandle">The scenario handle</param>
        public static void UpdateDynamicSigntoolParameters(ref DynamicSigningData dynamicSigningData, CertificateInfo certificateInfo, ScenarioHandle scenarioHandle)
        {
            foreach (var batch in dynamicSigningData.SignBatches)
            {
                IEnumerable<DynamicSigningOperation> signtoolOps = batch.SigningInfo.Operations
                    .Where(x =>
                        x.OperationCode.EqualsIgnoreCase("SigntoolSign") ||
                        x.OperationCode.EqualsIgnoreCase("SigntoolSignNoVerify")
                    );

                // Check if the sample file is an appx file and get the hash algorithm
                string appxAlgorithmOverride = string.Empty;
                string sampleFilePath = batch.SignRequestFiles.FirstOrDefault().SourceLocation;
                if (Utilities.HasIxPackageExtension(sampleFilePath) &&
                    Utilities.TryGetIxPackageHash(sampleFilePath, out HashAlgorithmName? appxHashName))
                {
                    appxHashName = appxHashName is null
                        ? HashAlgorithmName.SHA256
                        : appxHashName;
                    appxAlgorithmOverride = appxHashName.ToString();
                }

                foreach (var signtoolOp in signtoolOps)
                {
                    signtoolOp.Parameters["OpusName"] = certificateInfo.ReleaseCertificateDetails.DisplayName;
                    signtoolOp.Parameters["OpusInfo"] = certificateInfo.ReleaseCertificateDetails.Url.ToString();

                    // Only override file digest if it is present and appxAlgorithmOverride is not empty
                    if (signtoolOp.Parameters.TryGetValue("FileDigest", out _) &&
                        !string.IsNullOrEmpty(appxAlgorithmOverride))
                    {
                        signtoolOp.Parameters["FileDigest"] = $"/fd \"{appxAlgorithmOverride}\"";
                    }

                    if (scenarioHandle.SkipMarkerChecks)
                    {
                        signtoolOp.Parameters["RELAXEDMARKERCHECK"] = RemoveMarkerCheckValue;
                    }
                    if ((scenarioHandle.Scenario.SignedAttributes != null && scenarioHandle.Scenario.SignedAttributes.Any()))
                    {
                        var signedAttributes = string.Join(SignedAttributesJoin, scenarioHandle.Scenario.SignedAttributes);
                        if (signtoolOp.Parameters.Keys.Contains(SignedAttributeName))
                        {
                            signedAttributes = string.Join(SignedAttributesJoin, new string[] { signtoolOp.Parameters[SignedAttributeName], signedAttributes });
                        }
                        signtoolOp.Parameters[SignedAttributeName] = signedAttributes;
                    }
                }
            }
        }

        /// <summary>
        /// Updates the supplied StaticSigningData object.
        /// </summary>
        /// <param name="dynamicSigningData">The StaticSigningData to update</param>
        /// <param name="certificateInfo">The certificate information</param>
        /// <param name="scenarioHandle">The scenario handle</param>
        public static void UpdateStaticSigntoolParameters(ref StaticSigningData staticSignData, CertificateInfo certificateInfo, ScenarioHandle scenarioHandle)
        {
            foreach (var batch in staticSignData.SignBatches)
            {
                IEnumerable<StaticSigningOperation> signtoolOps = batch.SigningInfo.Operations
                    .Where(x =>
                        x.OperationCode.EqualsIgnoreCase("SigntoolSign") ||
                        x.OperationCode.EqualsIgnoreCase("SigntoolSignNoVerify")
                    );

                // Check if the sample file is an appx file and get the hash algorithm
                string appxAlgorithmOverride = string.Empty;
                string sampleFilePath = batch.SignRequestFiles.FirstOrDefault().SourceLocation;
                if (Utilities.HasIxPackageExtension(sampleFilePath) &&
                    Utilities.TryGetIxPackageHash(sampleFilePath, out HashAlgorithmName? appxHashName))
                {
                    appxHashName = appxHashName is null
                        ? HashAlgorithmName.SHA256
                        : appxHashName;
                    appxAlgorithmOverride = appxHashName.ToString();
                }

                foreach (var signtoolOp in signtoolOps)
                {
                    signtoolOp.Parameters["OpusName"] = certificateInfo.ReleaseCertificateDetails.DisplayName;
                    signtoolOp.Parameters["OpusInfo"] = certificateInfo.ReleaseCertificateDetails.Url.ToString();

                    // Only override file digest if it is present and appxAlgorithmOverride is not empty
                    if (signtoolOp.Parameters.TryGetValue("FileDigest", out _) &&
                        !string.IsNullOrEmpty(appxAlgorithmOverride))
                    {
                        signtoolOp.Parameters["FileDigest"] = $"/fd \"{appxAlgorithmOverride}\"";
                    }

                    if (scenarioHandle.SkipMarkerChecks)
                    {
                        signtoolOp.Parameters["RELAXEDMARKERCHECK"] = RemoveMarkerCheckValue;
                    }
                    if ((scenarioHandle.Scenario.SignedAttributes != null && scenarioHandle.Scenario.SignedAttributes.Any()))
                    {
                        var signedAttributes = string.Join(SignedAttributesJoin, scenarioHandle.Scenario.SignedAttributes);
                        if (signtoolOp.Parameters.Keys.Contains(SignedAttributeName))
                        {
                            signedAttributes = string.Join(SignedAttributesJoin, new string[] { signtoolOp.Parameters[SignedAttributeName], signedAttributes });
                        }
                        signtoolOp.Parameters[SignedAttributeName] = signedAttributes;
                    }
                }
            }
        }

        /// <summary>
        /// Authenticode signs files with ErpClient
        /// </summary>
        /// <param name="scenarioHandle">The scenario handle.</param>
        /// <param name="signInfos">Data required to sign files.</param>
        /// <returns>
        /// True if the files were successfully signed, false otherwise.
        /// </returns>
        public bool AuthenticodeSign(ScenarioHandle scenarioHandle, IEnumerable<SignInfo> signInfos)
        {
            //Update the generated document
            var certificateInfo = GetCertificateInfoFromScenarioHandle(scenarioHandle);
            var policyData = LoadPolicyFragment(scenarioHandle.PrsId.Id);
            string signingDataFile;

            var enableBinaryId = !Settings.Default.CertIdsNotSupportingBinaryId.Contains(scenarioHandle.PrsId.Id.ToString(CultureInfo.InvariantCulture));

            var dynamicSigningData = GenerateDynamicSigningData(policyData, certificateInfo.Subject.ToString(), enableBinaryId, signInfos);
            if (dynamicSigningData != null)
            {
                UpdateDynamicSigntoolParameters(ref dynamicSigningData, certificateInfo, scenarioHandle);
                signingDataFile = EsrpClientDynamicSignDataFile(dynamicSigningData);
            }
            else
            {
                var staticSignData = GenerateStaticSigningData(policyData, enableBinaryId, signInfos);
                UpdateStaticSigntoolParameters(ref staticSignData, certificateInfo, scenarioHandle);
                signingDataFile = EsrpClientStaticSignDataFile(staticSignData);
            }

            var filesToSign = signInfos.Select(x => x.FileName).ToList();

            
            return RunEsrpClient(signingDataFile, filesToSign, signInfos.First().SigningType, policyFileSigningTypeOverride: scenarioHandle.SigningType);
        }

        /// <summary>
        /// Strong name sign a set of file with EsrpClient
        /// </summary>
        /// <param name="key">CopsId used to sign with</param>
        /// <param name="signInfos"></param>
        /// True if the files were successfully signed, false otherwise.
        public bool StrongNameSign(long key, IEnumerable<SignInfo> signInfos)
        {
            var policyData = LoadPolicyFragment(key);
            var staticSignData = GenerateStaticSigningData(policyData, false, signInfos);
            var signingDataFile = EsrpClientStaticSignDataFile(staticSignData);
            var fileList = signInfos.Select(x => x.FileName).ToList();
            return RunEsrpClient(signingDataFile, fileList, signInfos.First().SigningType, policyFileSigningTypeOverride: SigningType.ReleaseSignAlways);
        }

        /// <summary>
        /// Get status of a group of scanning operations
        /// </summary>
        /// <param name="correlationId">Correlation ID string to pass into scan service for status</param>
        /// <returns>True if scan is complete, otherwise false</returns>
        public bool ScanGroupStatus(string correlationId)
        {
            //Update the generated document
            string scanResultFile = GenerateScanResultByGroupIdFile(correlationId);

            var esrpClientArgs = string.Format(CultureInfo.InvariantCulture, Environment.ExpandEnvironmentVariables(Settings.Default.EsrpClientScanResultByGroupIdFormat),
                SigningToolsPathProvider.EsrpClientPath(),
                EsrpClientAuthFile(),
                scanResultFile);

            return RunEsrpClientScan(esrpClientArgs);
        }

        /// <summary>
        /// Gets the certificate info associated with a scenario handle.
        /// </summary>
        /// <param name="scenarioHandle">The scenario handle.</param>
        /// <returns>The certificate info</returns>
        public static CertificateInfo GetCertificateInfoFromScenarioHandle(ScenarioHandle scenarioHandle)
        {
            CertificateInfo certificateInfo = scenarioHandle.CertificateInfos.OrderBy(certificate => certificate.HashAlgorithm).First(); // Use the first cert for PRS signing if there are multiple.
            if (certificateInfo.ReleaseCertificateDetails == null)
            {
                throw new InvalidOperationException("Unable to perform PRS signing without valid release certificate details.");
            }

            return certificateInfo;

        }

        /// <summary>
        /// Specifies whether ESRP signing is enabled for the current signing type
        /// </summary>
        /// <param name="signingType">The signing type</param>
        /// <returns>True if enabled; false otherwise</returns>
        public bool EsrpEnabled(SigningType signingType)
        {
            switch (signingType)
            {
                case SigningType.FlightSignAlways:
                case SigningType.FlightSignBuildConfigured:
                    return EsrpFlightLoadPercentage > 0;
                //break; // commented out as VS complains about unreachable code...
                case SigningType.ReleaseSignAlways:
                case SigningType.ReleaseSignBuildConfigured:
                    return true;
                //break; // commented out as VS complains about unreachable code...
                default:
                    return false;
            }
        }

        /// <summary>
        /// Returns the build configuration value for authentication json file or the default
        /// path if build configuration is not set
        /// </summary>
        /// <returns></returns>
        public string EsrpClientAuthenticationJsonFileName()
        {
            var authJsonFilename = BuildConfig.GetConfig(EsrpClientAuthenticationConfigKey, string.Empty);
            if (string.IsNullOrEmpty(authJsonFilename))
            {
                return LongPath.Combine(EsrpConfigPath, @"auth.json");
            }
            return Environment.ExpandEnvironmentVariables(authJsonFilename);
        }

        private string EsrpClientPolicyFile(SigningType signingType)
        {
            var policyFileName = @"policy.json";

            if (SigningType.FlightSignAlways == signingType)
            {
                // For some digest signed builds we'll want lazy scan on, so use a build config item to determine if its on or off
                var lazyScan = !string.IsNullOrEmpty(BuildConfig.GetConfig(EsrpClientLazyScan, string.Empty));
                if (lazyScan)
                {
                    policyFileName = @"Policy_DigestLazyScan.json";
                }
                else
                {
                    policyFileName = @"Policy_DigestOnly.json";
                }
            }

            var policyFile = LongPath.Combine(EsrpConfigPath, policyFileName);

            if (!LongFile.Exists(policyFile))
            {
                throw new System.IO.FileNotFoundException(
                    string.Format(CultureInfo.InvariantCulture, "Unable to find policy file {0}", policyFile));
            }

            return policyFile;
        }

        private string EsrpClientConfigFile()
        {
            var configFile = LongPath.Combine(EsrpConfigPath, @"config.json");

            if (!LongFile.Exists(configFile))
            {
                throw new System.IO.FileNotFoundException(
                    string.Format(CultureInfo.InvariantCulture, "Unable to find config policy file {0}", configFile));
            }

            return configFile;
        }

        private string EsrpClientAuthFile()
        {
            var authFile = EsrpClientAuthenticationJsonFileName();

            if (!LongFile.Exists(authFile))
            {
                throw new System.IO.FileNotFoundException(
                    string.Format(CultureInfo.InvariantCulture, "Unable to find authentication policy file {0}", authFile));
            }

            return authFile;
        }

        private static string EsrpClientDynamicSignDataFile(DynamicSigningData dynamicSignData)
        {
            var dstaticSignDataFile = CommonPathHelper.GenerateUniqueTempFilePath();
            var jsonMessage = Newtonsoft.Json.JsonConvert.SerializeObject(dynamicSignData, Newtonsoft.Json.Formatting.Indented);
            LongFile.WriteAllText(dstaticSignDataFile, jsonMessage);
            return dstaticSignDataFile;
        }

        private static string EsrpClientStaticSignDataFile(StaticSigningData staticSignData)
        {
            var staticSignDataFile = CommonPathHelper.GenerateUniqueTempFilePath();
            var jsonMessage = Newtonsoft.Json.JsonConvert.SerializeObject(staticSignData, Newtonsoft.Json.Formatting.Indented);
            LongFile.WriteAllText(staticSignDataFile, jsonMessage);
            return staticSignDataFile;
        }

        private static string EsrpClientTempFile()
        {
            var esrpOutputFile = CommonPathHelper.GenerateUniqueTempFilePath();
            return esrpOutputFile;
        }

        /// <summary>
        /// Creates the StaticSigningData object
        /// </summary>
        /// <param name="copsId">Identifier used to load signing operations</param>
        /// <param name="esrpConfigPath">The path to the policy fragments</param>
        /// <returns>The text of the policy file</returns>
        public static string LoadPolicyFragment(long copsId, string esrpConfigPath)
        {
            // Find the policy files in the folder next to where we run
            var policyFile = LongPath.Combine(
                esrpConfigPath,
                copsId.ToString(CultureInfo.InvariantCulture) + ".json");

            if (!LongFile.Exists(policyFile))
            {
                throw new System.IO.FileNotFoundException(
                    string.Format(CultureInfo.InvariantCulture, "Unable to locate or access: {0}", policyFile),
                    policyFile);
            }

            Trace.TraceInformation(string.Format(CultureInfo.InvariantCulture, "Loaded EsrpClient policy fragment {0}", policyFile));

            var policyText = LongFile.ReadAllText(policyFile);
            return policyText;
        }

        /// <summary>
        /// Creates the StaticSigningData object
        /// </summary>
        /// <param name="copsId">Identifier used to load signing operations</param>
        /// <returns>The text of the policy file</returns>
        public string LoadPolicyFragment(long copsId) => LoadPolicyFragment(copsId, EsrpConfigPath);


        /// <summary>
        /// Gets a EsrpClient scan result by groupid query document
        /// </summary>
        /// <param name="correlationId"></param>
        /// <returns></returns>
        private string GenerateScanResultByGroupIdFile(string correlationId)
        {
            var scanTemplateFile = LongPath.Combine(EsrpConfigPath, @"scan.json");

            if (!LongFile.Exists(scanTemplateFile))
            {
                throw new System.IO.FileNotFoundException(
                    string.Format(CultureInfo.InvariantCulture, "Unable to find config policy file {0}", scanTemplateFile));
            }

            var scanInfo = Newtonsoft.Json.JsonConvert.DeserializeObject<MS.Ess.EsrpClient.Contracts.Scan.V1.ScanResultByGroupIdRequest>(LongFile.ReadAllText(scanTemplateFile));
            var scanFile = CommonPathHelper.GenerateUniqueTempFilePath();

            ////Update based on build config values
            scanInfo.GroupId = correlationId;

            var jsonMessage = Newtonsoft.Json.JsonConvert.SerializeObject(scanInfo, Newtonsoft.Json.Formatting.Indented);
            LongFile.WriteAllText(scanFile, jsonMessage);

            return scanFile;
        }

        /// <summary>
        /// Creates the StaticSigningData object
        /// </summary>
        /// <param name="policyText">JSON operation data</param>
        /// <param name="subjectName">Subject name to use for dynamic operations</param>
        /// <param name="enableBinaryId">Enables passing BinaryId for this operation</param>
        /// <param name="signInfos">Set of files to create the StaticSigningData object for</param>
        /// <returns></returns>
        public static DynamicSigningData GenerateDynamicSigningData(string policyText, string subjectName, bool enableBinaryId, IEnumerable<SignInfo> signInfos)
        {
            var dynamicSigningOperations = Newtonsoft.Json.JsonConvert.DeserializeObject<DynamicSigningOperation[]>(policyText);
            // ReSharper disable once SimplifyLinqExpression - !any is not the same as all
            if (!dynamicSigningOperations.Any(t => !string.IsNullOrWhiteSpace(t.CertTemplateName)))
            {
                return null;
            }

            // TODO - remove the Authenticode_SignTool_FDSHA256 support once ESRP gets SigntoolSign fixed to support dynamic signing properly
            foreach (DynamicSigningOperation operations in dynamicSigningOperations
                .Where(x =>
                    x.OperationCode.EqualsIgnoreCase("SigntoolSign") ||
                    x.OperationCode.EqualsIgnoreCase("Authenticode_SignTool_FDSHA256")))
            {
                if (!string.IsNullOrWhiteSpace(operations.CertSubjectName))
                {
                    operations.CertSubjectName = subjectName;
                }
            }

            string groupId = null;
            try
            {
                groupId = BuildData.GetMasterBuildGuid().ToString();
            }
            catch
            {
                groupId = EventSourceRootedActivity.GetRelatedActivityId().ToString();
            }

            var dynamicSignData = new DynamicSigningData
            {
                Version = "1.0.0",
                GroupId = groupId,
                ContextData = GenerateContextData()
            };

            var signInfoGroups = signInfos.GroupBy(s => new { s.BinaryIdHash, s.CodeAuthorization })
                .Select(y => new
                {
                    y.Key.BinaryIdHash,
                    signInfos = y.ToList()
                }).ToArray();

            dynamicSignData.SignBatches = new DynamicSigningFileBatch[signInfoGroups.Length];

            for (var index = 0; index < signInfoGroups.Length; index++)
            {
                dynamicSignData.SignBatches[index] = new DynamicSigningFileBatch
                {
                    SigningInfo = new DynamicSigningInfo
                    {
                        Operations = CloneDynamicSigningOperations(dynamicSigningOperations)
                    },
                    DestinationRootDirectory = string.Empty,
                    DestinationLocationType = MS.Ess.EsrpClient.Contracts.Common.FileLocationType.Unc,
                    SourceRootDirectory = string.Empty,
                    SourceLocationType = MS.Ess.EsrpClient.Contracts.Common.FileLocationType.Unc,

                    SignRequestFiles = signInfoGroups[index].signInfos.Select(x => new FileEntry
                    {
                        // EsrpClient handles long paths internally
                        SourceLocation = LongPath.GetFullPath(x.FileName),
                        CustomerCorrelationId = groupId,
                    }).ToArray(),
                };

                if (string.IsNullOrEmpty(signInfoGroups[index].BinaryIdHash))
                {
                    continue;
                }

                // Now update the Operations block with the per group data
                IEnumerable<DynamicSigningOperation> signtoolOps = dynamicSignData.SignBatches[index].SigningInfo.Operations
                    .Where(x =>
                        x.OperationCode.EqualsIgnoreCase("SigntoolSign") ||
                        x.OperationCode.EqualsIgnoreCase("SigntoolSignNoVerify")
                    );

                foreach (var signtoolOp in signtoolOps)
                {
                    if (enableBinaryId && !string.IsNullOrEmpty(signInfoGroups[index].BinaryIdHash))
                    {
                        var signedAttribute = @"/sa 1.3.6.1.4.1.311.10.3.28 " + signInfoGroups[index].BinaryIdHash;
                        if (signtoolOp.Parameters.Keys.Contains(SignedAttributeName))
                        {
                            signedAttribute = string.Join(" ", new string[] { signtoolOp.Parameters[SignedAttributeName], signedAttribute });
                        }
                        signtoolOp.Parameters[SignedAttributeName] = signedAttribute;
                    }
                }
            }

            return dynamicSignData;
        }

        /// <summary>
        /// Makes a deep copy of the DynamicSigningOperation structure
        /// </summary>
        /// <param name="source"></param>
        /// <returns></returns>
        private static DynamicSigningOperation[] CloneDynamicSigningOperations(DynamicSigningOperation[] source)
        {
            var clone = new DynamicSigningOperation[source.Length];

            for (var index = 0; index < source.Length; index++)
            {
                clone[index] = new DynamicSigningOperation
                {
                    KeyCode = source[index].KeyCode,
                    OperationCode = source[index].OperationCode,
                    Parameters = new Dictionary<string, string>(),
                    CertSubjectName = source[index].CertSubjectName,
                    CertTemplateName = source[index].CertTemplateName
                };

                foreach (var key in source[index].Parameters.Keys)
                {
                    clone[index].Parameters[key] = source[index].Parameters[key];
                }
            }

            return clone;
        }

        /// <summary>
        /// Makes a deep copy of the StaticSigningOperation structure
        /// </summary>
        /// <param name="source"></param>
        /// <returns></returns>
        private static StaticSigningOperation[] CloneStaticSigningOperations(StaticSigningOperation[] source)
        {
            var clone = new StaticSigningOperation[source.Length];

            for (var index = 0; index < source.Length; index++)
            {
                clone[index] = new StaticSigningOperation();
                clone[index].KeyCode = source[index].KeyCode;
                clone[index].OperationCode = source[index].OperationCode;
                clone[index].Parameters = new Dictionary<string, string>();
                foreach (var key in source[index].Parameters.Keys)
                {
                    clone[index].Parameters[key] = source[index].Parameters[key];
                }
            }

            return clone;
        }

        /// <summary>
        /// Creates the StaticSigningData object
        /// </summary>
        /// <param name="policyText">JSON operation data</param>
        /// <param name="enableBinaryId">Enables passing BinaryId for this operation</param>
        /// <param name="signInfos">Set of files to create the StaticSigningData object for</param>
        /// <returns></returns>
        public static StaticSigningData GenerateStaticSigningData(string policyText, bool enableBinaryId, IEnumerable<SignInfo> signInfos)
        {
            var staticSigningOperations = Newtonsoft.Json.JsonConvert.DeserializeObject<StaticSigningOperation[]>(policyText);
            string detachedExtension = string.Empty;

            string correlationId = EventSourceRootedActivity.GetRelatedActivityId().ToString();
            StaticSigningData staticSignData = new StaticSigningData
            {
                Version = "1.0.0",
                GroupId = correlationId,
                ContextData = GenerateContextData()
            };

            //Determine if we have a p7 signing event in which case we need to set the destination file
            List<StaticSigningOperation> p7Ops = staticSigningOperations
                .Where(x => x.OperationCode.EqualsIgnoreCase("SigntoolPKCS7Sign"))
                .ToList();
            if (p7Ops.Any() && p7Ops.Count != staticSigningOperations.Length)
            {
                throw new NotSupportedException("Can not mix p7 signing and other operations");
            }

            if(p7Ops.Any())
            {
                detachedExtension = "p7";
            }

            //Determine if we have cosesign detached to set the destination extension
            var coseSignDetatched = staticSigningOperations
                .Any(x => x.Parameters.ContainsKey("CoseFlags") && (x.Parameters["CoseFlags"].Contains("detached")));

            if (coseSignDetatched)
            {
                detachedExtension = "cose";
            }

            var signInfoGroups = signInfos.GroupBy(s => new { s.BinaryIdHash, s.CodeAuthorization })
                .Select(y => new
                {
                    y.Key.BinaryIdHash,
                    signInfos = y.ToList()
                }).ToArray();

            staticSignData.SignBatches = new StaticSigningFileBatch[signInfoGroups.Length];

            for (int index = 0; index < signInfoGroups.Length; index++)
            {
                staticSignData.SignBatches[index] = new StaticSigningFileBatch
                {
                    SigningInfo = new StaticSigningInfo
                    {
                        Operations = CloneStaticSigningOperations(staticSigningOperations)
                    },
                    SourceRootDirectory = string.Empty,
                    SourceLocationType = MS.Ess.EsrpClient.Contracts.Common.FileLocationType.Unc,
                    DestinationRootDirectory = string.Empty,
                    DestinationLocationType = MS.Ess.EsrpClient.Contracts.Common.FileLocationType.Unc,
                    SignRequestFiles = signInfoGroups[index].signInfos.Select(x => new FileEntry
                    {
                        // EsrpClient handles long paths internally
                        SourceLocation = LongPath.GetFullPath(x.FileName),
                        CustomerCorrelationId = correlationId,
                        DestinationLocation = !string.IsNullOrEmpty(detachedExtension) ? LongPath.ChangeExtension(x.FileName, detachedExtension) : null,
                    }).ToArray()
                };

                if (string.IsNullOrEmpty(signInfoGroups[index].BinaryIdHash))
                {
                    continue;
                }

                // Now update the Operations block with the per group data
                IEnumerable<StaticSigningOperation> signtoolOps = staticSignData.SignBatches[index].SigningInfo.Operations
                    .Where(x =>
                        x.OperationCode.EqualsIgnoreCase("SigntoolSign") ||
                        x.OperationCode.EqualsIgnoreCase("SigntoolSignNoVerify")
                    );
                foreach (var signtoolOp in signtoolOps)
                {
                    if (enableBinaryId && !string.IsNullOrEmpty(signInfoGroups[index].BinaryIdHash))
                    {
                        var signedAttribute = @"/sa 1.3.6.1.4.1.311.10.3.28 " + signInfoGroups[index].BinaryIdHash;
                        if (signtoolOp.Parameters.Keys.Contains(SignedAttributeName))
                        {
                            signedAttribute = string.Join(" ", new string[] { signtoolOp.Parameters[SignedAttributeName], signedAttribute });
                        }
                        signtoolOp.Parameters[SignedAttributeName] = signedAttribute;
                    }
                }
            }

            return staticSignData;
        }

        private static Dictionary<string, string> GenerateContextData()
        {
            Dictionary<string, string> contextData = new Dictionary<string, string>();

            var wbaBuildGuid = Environment.GetEnvironmentVariable(WbaBuildGuidEnv);
            if (!string.IsNullOrEmpty(wbaBuildGuid))
            {
                contextData.Add(WbaBuildGuidEnv, wbaBuildGuid);
            }
            var wbaBuildPlatformGuid = Environment.GetEnvironmentVariable(WbaBuildPlatformGuidEnv);
            if (!string.IsNullOrEmpty(wbaBuildPlatformGuid))
            {
                contextData.Add(WbaBuildPlatformGuidEnv, wbaBuildPlatformGuid);
            }
            var wbaBuildBranch = Environment.GetEnvironmentVariable(WbaBuildBranchEnv);
            if (!string.IsNullOrEmpty(wbaBuildBranch))
            {
                contextData.Add(WbaBuildBranchEnv, wbaBuildBranch);
            }

            return contextData;
        }

        private static void UnsetURTRun()
        {
            // clear URT Run env vars used to redirect the .net framework location to sandboxed location
            Environment.SetEnvironmentVariable("COMPLUS_VERSION", string.Empty);
            Environment.SetEnvironmentVariable("COMPLUS_INSTALLROOT", string.Empty);
            Environment.SetEnvironmentVariable("COMPLUS_OnlyUseLatestClr", string.Empty);
            Environment.SetEnvironmentVariable("COMPLUS_DefaultVersion", string.Empty);
            Environment.SetEnvironmentVariable("COMPLUS_DbgJitDebugLaunchSetting", string.Empty);
            Environment.SetEnvironmentVariable("COMPLUS_NoGuiFromShim", string.Empty);
        }

        private bool RunEsrpClientScan(string esrpClientArgs)
        {
            var outputLog = EsrpClientTempFile();
            var fullCommand = string.Format(CultureInfo.InvariantCulture, "{0} -o STDOUT -f {1} -l Verbose",
                esrpClientArgs, outputLog);
            var argsSplit = fullCommand.Split(' ');
            var command = argsSplit[0];
            var arguments = string.Join(" ", argsSplit.Skip(1));

            UnsetURTRun();
            var result = ProcessExecutor.Execute(Tracer.TraceInformation, command, arguments);
            if (!result.Succeeded)
            {
                var message = string.Empty;
                if (result.ReturnCode.HasValue)
                {
                    message = string.Format(CultureInfo.InvariantCulture, "EsrpClient returned {0} when processing scan status check", result.ReturnCode.Value);
                }
                else
                {
                    message = string.Format(CultureInfo.InvariantCulture, "EsrpClient failed to start");
                }
                Trace.TraceError(message);
                return false;
            }

            //deserialized stdout as json object
            var resultText = string.Join(" ", result.ProcessOutput.StandardOutput);

            var scanResultByGroup = Newtonsoft.Json.JsonConvert.DeserializeObject<MS.Ess.EsrpClient.Contracts.Scan.V1.ScanResultByGroupIdResponse>(resultText);

            return (!scanResultByGroup.IsMalwareFound.HasValue || !scanResultByGroup.IsMalwareFound.Value);
        }

        private bool RunEsrpClient(string signingDataFile, List<string> fileNames, SigningType signingType, SigningType? policyFileSigningTypeOverride = null)
        {
            bool signSuccessful;
            var attempts = 1;

            var outputLog = EsrpClientTempFile();
            var responseLog = EsrpClientTempFile();

            var clientAuthFile = EsrpClientAuthFile();
            var clientConfigFile = EsrpClientConfigFile();
            var actualSigningType = policyFileSigningTypeOverride ?? signingType;
            var clientPolicyFile = EsrpClientPolicyFile(actualSigningType);

            var esrpClientArgs = string.Format(CultureInfo.InvariantCulture, Environment.ExpandEnvironmentVariables(Settings.Default.EsrpClientFormat),
                SigningToolsPathProvider.EsrpClientPath(),
                clientAuthFile,
                clientConfigFile,
                clientPolicyFile,
                signingDataFile);

            var fullCommand = string.Format(CultureInfo.InvariantCulture, "{0} -o {1} -f {2} -l Verbose",
                esrpClientArgs, responseLog, outputLog);
            var argsSplit = fullCommand.Split(' ');
            var command = argsSplit[0];
            var arguments = string.Join(" ", argsSplit.Skip(1));

            Stopwatch esrpClientStopwatch = Stopwatch.StartNew();

            var clientId = string.Empty;
            using (var waitEvent = new AutoResetEvent(false))
            {
                do
                {
                    Stopwatch watch = Stopwatch.StartNew();

                    UnsetURTRun();
                    var result = ProcessExecutor.Execute(Tracer.TraceInformation, command, arguments);
                    signSuccessful = result.Succeeded;
                    watch.Stop();

                    TimeSpan waitTime = TimeSpan.Zero;
                    if (!signSuccessful)
                    {
                        if (attempts >= EsrpMaxAttempts)
                        {
                            SignerErrors.SGNR0001(result.Command, result.Arguments, attempts);
                            result.ProcessOutput.LogOutput(Tracer.TraceError, Tracer.TraceError);

                            if (!LongDirectory.Exists(EsrpFailedLogPath))
                            {
                                LongDirectory.CreateDirectory(EsrpFailedLogPath);
                            }
                            RecordOutputLog(outputLog);
                            RecordResponseLog(responseLog);

                            string clientAuthJson = LongFile.ReadAllText(clientAuthFile);
                            EsrpClientAuthModel data = RecordCertificateChainFromAuthFile(clientAuthFile, clientAuthJson);
                            clientId = data?.ClientId;
                        }
                        else
                        {
                            waitTime = TimeSpan.FromSeconds(Random.Next(MinRetryWaitSeconds, MaxRetryWaitSeconds + 1));
                            waitEvent.WaitOne(waitTime);
                        }
                    }

                    SigningTelemetry.WriteSigningToolInvocationTelemetry(
                        SigningTool.ESRP,
                        actualSigningType,
                        result.Succeeded,
                        result.ReturnCode,
                        watch.Elapsed,
                        fileNames.Count,
                        attempts,
                        EsrpMaxAttempts,
                        waitTime);

                } while (!signSuccessful && attempts++ < EsrpMaxAttempts);
            }

            esrpClientStopwatch.Stop();
            Trace.TraceInformation("Ending esrpclient signing : {0} milliseconds.\n", esrpClientStopwatch.ElapsedMilliseconds);
            if (signSuccessful)
            {
                var perFilePerformance = TimeSpan.FromMilliseconds(esrpClientStopwatch.Elapsed.TotalMilliseconds / fileNames.Count());
                if (EsrpPerformanceTarget < perFilePerformance)
                {
                    // Record the error logs
                    if (!LongDirectory.Exists(EsrpPerformanceLogPath))
                    {
                        LongDirectory.CreateDirectory(EsrpPerformanceLogPath);
                    }
                    if (LongFile.Exists(outputLog))
                    {
                        var performanceLogDestination = LongPath.Combine(EsrpPerformanceLogPath, LongPath.GetFileName(outputLog));
                        LongFile.Copy(outputLog, performanceLogDestination);
                        Tracer.TraceInformation("Copied log file {0} to {1} as goal is {2} per file but took {3} per file or {4} in total",
                            outputLog, performanceLogDestination, EsrpPerformanceTarget, perFilePerformance, esrpClientStopwatch.Elapsed);
                    }
                }
                else
                {
                    // Check config and decide if we want to save ESRP log on success.
                    string saveEsrpLogConfigValue = BuildConfig.GetConfig(EsrpClientSaveLogConfigKey, string.Empty);
                    if (bool.TryParse(saveEsrpLogConfigValue, out bool saveEsrpLog) && saveEsrpLog)
                    {
                        SaveEsrpClientDataToSuccessLogPath(outputLog, signingDataFile);
                    }
                }
            }
            else
            {
                // Record the error logs
                if (!LongDirectory.Exists(EsrpPerformanceLogPath))
                {
                    LongDirectory.CreateDirectory(EsrpPerformanceLogPath);
                }
                if (LongFile.Exists(outputLog))
                {
                    var performanceLogDestination = LongPath.Combine(EsrpPerformanceLogPath, LongPath.GetFileName(outputLog));
                    
                    // the file should already exists from prior work
                    if (!LongFile.Exists(performanceLogDestination))
                    {
                        LongFile.Copy(outputLog, performanceLogDestination);
                    }

                    Trace.TraceInformation("Esrpclient failed signing using clientID: '{0}', see {1} for more details", 
                        clientId, performanceLogDestination);
                }
            }

            return signSuccessful;
        }

        private static void SaveEsrpClientDataToSuccessLogPath(string outputLog, string signingDataFile)
        {
            string esrpSuccessLogPath = Environment.ExpandEnvironmentVariables(Settings.Default.EsrpSuccessLogPath);
            LongDirectory.CreateDirectory(esrpSuccessLogPath);

            if (LongFile.Exists(outputLog))
            {
                var successLogDestination = LongPath.Combine(esrpSuccessLogPath, LongPath.GetFileName(outputLog));
                LongFile.Copy(outputLog, successLogDestination);
                Tracer.TraceInformation($"Copied success log file {outputLog} to {successLogDestination}");
            }

            if (LongFile.Exists(signingDataFile))
            {
                var inputFileDestination = LongPath.Combine(esrpSuccessLogPath, LongPath.GetFileName(signingDataFile));
                LongFile.Copy(signingDataFile, inputFileDestination);
                Tracer.TraceInformation($"Copied signing data input file {signingDataFile} to {inputFileDestination}");
            }
        }

        private void RecordOutputLog(string outputLog)
        {
            if (LongFile.Exists(outputLog))
            {
                LogErrors(outputLog);

                var failedLogDestination = LongPath.Combine(EsrpFailedLogPath, LongPath.GetFileName(outputLog));
                LongFile.Copy(outputLog, failedLogDestination);
                Tracer.TraceError($"Copied failed log file {outputLog} to {failedLogDestination}");
            }
            else
            {
                Trace.TraceInformation(string.Format(CultureInfo.InvariantCulture, "EsrpClient failed and log file {0} does not exist.", outputLog));
            }
        }

        private static void LogErrors(string outputLog)
        {
            var (errors, extractFailedMessage) = EsrpClientLogsParser.ExtractErrors(outputLog);
            if (!string.IsNullOrEmpty(extractFailedMessage))
            {
                Tracer.TraceWarning(extractFailedMessage);

                // Worst case if the error extraction failed, below processing can be performed atleast.
                var lines = LongFile.ReadAllLines(outputLog);
                ProcessEsrpClientLogs(lines);
            }
            else
            {
                foreach (string error in errors)
                {
                    Tracer.TraceError(error);
                }
                ProcessEsrpClientLogs(errors);
            }
        }

        private void RecordResponseLog(string responseLog)
        {
            if (LongFile.Exists(responseLog))
            {
                if (new LongFileInfo(responseLog).Length == 0)
                {
                    Tracer.TraceInformation($"Response log is empty {responseLog}.");
                    return;
                }

                LogFailedResponses(responseLog);

                var failedResponseLogDestination = LongPath.Combine(EsrpFailedLogPath, LongPath.GetFileName(responseLog));
                LongFile.Copy(responseLog, failedResponseLogDestination);
                Tracer.TraceError($"Copied failed response log file {responseLog} to {failedResponseLogDestination}");
            }
            else
            {
                Trace.TraceInformation(string.Format(CultureInfo.InvariantCulture, "EsrpClient failed and response log file {0} does not exist.", responseLog));
            }
        }

        private static void LogFailedResponses(string responseLog)
        {
            var (errorResponses, extractFailedMessage) = EsrpClientLogsParser.ExtractFailedResponsesFromJson(responseLog);
            if (!string.IsNullOrEmpty(extractFailedMessage))
            {
                Tracer.TraceWarning(extractFailedMessage);
            }
            else
            {
                foreach (string response in errorResponses)
                {
                    Tracer.TraceError(response);
                }
            }
        }

        private EsrpClientAuthModel RecordCertificateChainFromAuthFile(string authFile, string clientAuthJsonString)
        {
            var (authData, failMessage) =
                EsrpClientLogsParser.ExtractDataFromAuthJson(clientAuthJsonString, CertificateFileAndStoreWrapper);

            var contents = new StringBuilder($"Certificates chain info for certs in {authFile}{Environment.NewLine}");
            if (!string.IsNullOrEmpty(failMessage))
            {
                contents.AppendLine($"{failMessage}");
            }
            else
            {
                foreach (KeyValuePair<CertType, IEnumerable<X509Certificate2>> kvp in authData.CertsChain)
                {
                    contents.AppendLine(Invariant($"Certificates chain for {kvp.Key}:"));
                    IEnumerable<X509Certificate2> certs = kvp.Value;
                    if (certs != null)
                    {
                        foreach (X509Certificate2 cert in kvp.Value)
                        {
                            contents.AppendLine(cert.ToString());
                        }
                    }
                    else
                    {
                        contents.Append("\t").AppendLine("No certificates chain found.");
                    }
                }
            }

            var certsLogFile = Invariant($@"{EsrpFailedLogPath}\AuthFileCertsChainLog_{DateTime.Now:yyyyMMddHHmmssfff}");
            LongFile.WriteAllText(certsLogFile, contents.ToString());
            Tracer.TraceError($"Certificates information for client id {authData?.ClientId} from {authFile} written to {certsLogFile}.");

            return authData;
        }

        // Public function to allow unit testing of log processing logic
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA2204", Justification = "Embedded URL address")]
        public static bool ProcessEsrpClientLogs(IEnumerable<string> lines)
        {
            if (lines.Where(t => -1 != t.IndexOf(KeysetDoesNotExist, StringComparison.OrdinalIgnoreCase)).Any())
            {
                Tracer.TraceError("Failure due to missing keyset bug - Troubleshooting Guide at https://osgwiki.com/wiki/EsrpSigning_Error_Troubleshooting");
                return true;
            }

            return false;
        }
    }
}
