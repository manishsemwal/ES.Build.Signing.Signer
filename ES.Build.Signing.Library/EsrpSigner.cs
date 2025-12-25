// <copyright file="EsrpSigner.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

// Ignore Spelling: Authenticode Env Esrp Wba Keyset Signtool Json Req

namespace ES.Build.Signing.Library;

using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Diagnostics.Tracing;
using System.Globalization;
using System.Reflection;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using Azure.Core;
using Azure.Core.Diagnostics;
using Azure.Identity;
using CoseSign1.Extensions;
using ES.Build.Certificates.Configuration;
using ES.Build.Certificates.Configuration.Esrp;
using ES.Build.Signing.Cose;
using ES.Build.Signing.Cose.EsrpGateway;
using ES.Build.Signing.Cose.Interfaces;
using ES.Build.Signing.Data.DataModels;
using ES.Build.Signing.Data.Enums;
using ESRP.Gateway.Client;
using ESRP.Gateway.Client.Abstractions.Interfaces;
using ESRP.Gateway.Client.Abstractions.Model;
using ESRP.Gateway.Client.Azure;
using Microsoft.Extensions.Logging;
using MS.Ess.EsrpClient.Contracts.Common;
using MS.Ess.EsrpClient.Contracts.Scan.V1;
using MS.Ess.EsrpClient.Contracts.Sign.V1;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using static System.Net.Mime.MediaTypeNames;
using JsonSerializer = System.Text.Json.JsonSerializer;
using ScanBatchCompletionResponse = MS.Ess.EsrpClient.Contracts.Scan.V1.ScanBatchCompletionResponse;

/// <summary>
/// The PRS signing release signer.
/// </summary>
public sealed class EsrpSigner(
    IProcessHelper processHelper,
    ISigningTelemetry signingTelemetry,
    ICertificateFileAndStoreWrapper certificateFileAndStoreWrapper,
    string esrpFailedLogPath,
    string esrpPerformanceLogPath,
    string esrpConfigPath) : IAuthenticodeEsrpSign
{
    public const string WbaBuildGuidEnv = "WBA_BUILDGUID";
    public const string WbaBuildBranchEnv = "WBA_BUILDBRANCH";
    public const string KeysetDoesNotExist = "System.Security.Cryptography.CryptographicException: Keyset does not exist";
    public const string ArgumentNotValidException = "MS.Ess.EsrpClient.Common.ExceptionClasses.ArgumentNotValidException";
    public const string ReqSigningCertCheckFailedErrorMessage = "Request signing certificate check failed, Unable to sign data using a signing certificate with thumbprint";

    private const string DetachedCoseExtension = "cose";
    private const string DetachedP7Extension = "p7";

    private const string SignedAttributesJoin = " /sa ";
    private const string RemoveMarkerCheckValue = "/rmc";
    private const string SignedAttributeName = "SIGNEDATTRIBUTE";
    private const string DefaultTenant = "72f988bf-86f1-41af-91ab-2d7cd011db47";

    private const string DefaultScanAuthCerts = "ESRPConfig.authcerts.windows_production_scan.list";

    // Messages containing the operation ID are logged at the Information level and are prefixed by the following string:
    private const string GatewayOperationIdEventString = "[ESRP-Gateway-Client] Created request:";

    private IProcessHelper ProcessHelper { get; } = processHelper;
    private ISigningTelemetry SigningTelemetry { get; } = signingTelemetry;
    private ICertificateFileAndStoreWrapper CertificateFileAndStoreWrapper { get; } = certificateFileAndStoreWrapper;
    private readonly string[] ScenariosNotSupportingBinaryId = Variables.ScenariosNotSupportingBinaryId ?? [];
    private JsonSerializerOptions JsonOptions = new()
    {
        ReadCommentHandling = JsonCommentHandling.Skip,
        Converters = { new BoolConverter() }
    };

    private TimeSpan EsrpGatewayNetworkTimeout = TimeSpan.FromMinutes(3);
    private TimeSpan EsrpGatewayRetryDelay = TimeSpan.FromSeconds(5);
    private int EsrpGatewayMinAttempts = 3;

    /// <summary>
    /// Get the path for where output files for failed signing operations go
    /// </summary>
    public string EsrpFailedLogPath { get; } = esrpFailedLogPath;

    /// <summary>
    /// Get the path for where output files for signing operations that missed performance target go
    /// </summary>
    public string EsrpPerformanceLogPath { get; } = esrpPerformanceLogPath;

    /// <summary>
    /// Gets or sets the path to the policy fragments
    /// </summary>
    public string EsrpConfigPath { get; } = esrpConfigPath;

    /// <summary>
    /// Gets or sets the performance target for ESRP signing.  Operations that run longer will have
    /// their output files saved but not marked as failure
    /// </summary>
    public TimeSpan EsrpPerformanceTarget =>
        Variables.SigningPrssEsrpClientPerformanceTarget is not null ? TimeSpan.Parse(Variables.SigningPrssEsrpClientPerformanceTarget)
        : throw new SignerException($"Cannot get {nameof(EsrpPerformanceTarget)}, required input missing: {nameof(Variables.SigningPrssEsrpClientPerformanceTarget)}");

    /// <summary>
    /// Updates the supplied DynamicSigningData object.
    /// </summary>
    /// <param name="dynamicSigningData">The DynamicSigningData to update</param>
    /// <param name="certificateInfo">The certificate information</param>
    /// <param name="scenarioHandle">The scenario handle</param>
    public static void UpdateDynamicSigntoolParameters(DynamicSigningData dynamicSigningData, CertificateInfo certificateInfo, ScenarioHandle scenarioHandle)
    {
        ArgumentNullException.ThrowIfNull(certificateInfo);
        ArgumentNullException.ThrowIfNull(scenarioHandle);

        if (certificateInfo.ReleaseCertificateDetails is null)
        {
            throw new SignerException($"Cannot {nameof(UpdateDynamicSigntoolParameters)}, Required input missing: {nameof(certificateInfo.ReleaseCertificateDetails)}");
        }

        foreach (DynamicSigningFileBatch batch in dynamicSigningData.SignBatches)
        {
            IEnumerable<DynamicSigningOperation> signtoolOps = batch.SigningInfo.Operations
                .Where(x =>
                    x.OperationCode.EqualsIgnoreCase(GenericConstants.SigntoolSignOperationCode) ||
                    x.OperationCode.EqualsIgnoreCase(GenericConstants.AuthenticodeSignToolOperationCode) ||
                    x.OperationCode.EqualsIgnoreCase(GenericConstants.SigntoolSignNoVerifyOperationCode));

            // Check if the sample file is an appx file and get the hash algorithm
            string appxAlgorithmOverride = string.Empty;
            string sampleFilePath = batch.SignRequestFiles.FirstOrDefault().SourceLocation;
            if (Utilities.HasIxPackageExtension(sampleFilePath) &&
                Utilities.TryGetIxPackageHash(sampleFilePath, out HashAlgorithmName? appxHashName))
            {
                appxHashName ??= HashAlgorithmName.SHA256;
                appxAlgorithmOverride = appxHashName.ToString();
            }

            foreach (DynamicSigningOperation signtoolOp in signtoolOps)
            {
                signtoolOp.Parameters["OpusName"] = certificateInfo.ReleaseCertificateDetails.DisplayName;
                signtoolOp.Parameters["OpusInfo"] = certificateInfo.ReleaseCertificateDetails.Url.ToString();

                // Only override file digest if it is present and appxAlgorithmOverride is not empty
                if (signtoolOp.Parameters.TryGetValue("FileDigest", out _) &&
                    !appxAlgorithmOverride.IsNullOrEmpty())
                {
                    signtoolOp.Parameters["FileDigest"] = $"/fd \"{appxAlgorithmOverride}\"";
                }

                if (scenarioHandle.SkipMarkerChecks)
                {
                    signtoolOp.Parameters["RELAXEDMARKERCHECK"] = RemoveMarkerCheckValue;
                }

                List<string>? scenarioSignedAttributes = scenarioHandle.Scenario?.SignedAttributes;

                // TODO: Why do we set this here if we are already setting this in the generate operation method?
                if (scenarioSignedAttributes is not null && !scenarioSignedAttributes.IsNullOrEmpty())
                {
                    signtoolOp.Parameters[SignedAttributeName] = ConstructSignedAttributes(scenarioSignedAttributes, signtoolOp.Parameters);
                }
            }
        }
    }

    /// <summary>
    /// Updates the supplied StaticSigningData object.
    /// </summary>
    /// <param name="staticSignData">The StaticSigningData to update</param>
    /// <param name="certificateInfo">The certificate information</param>
    /// <param name="scenarioHandle">The scenario handle</param>
    public static void UpdateStaticSigntoolParameters(StaticSigningData staticSignData, CertificateInfo certificateInfo, ScenarioHandle scenarioHandle)
    {
        ArgumentNullException.ThrowIfNull(certificateInfo);
        ArgumentNullException.ThrowIfNull(scenarioHandle);

        if (certificateInfo.ReleaseCertificateDetails is null)
        {
            throw new SignerException($"Cannot {nameof(UpdateStaticSigntoolParameters)}, Required input missing: {nameof(certificateInfo.ReleaseCertificateDetails)}");
        }
        if (scenarioHandle.Scenario is null)
        {
            throw new SignerException($"Cannot {nameof(UpdateStaticSigntoolParameters)}, Required input missing: {nameof(scenarioHandle.Scenario)}");
        }

        foreach (StaticSigningFileBatch batch in staticSignData.SignBatches)
        {
            IEnumerable<StaticSigningOperation> signtoolOps = batch.SigningInfo.Operations
                .Where(x =>
                    x.OperationCode.EqualsIgnoreCase(GenericConstants.SigntoolSignOperationCode) ||
                    x.OperationCode.EqualsIgnoreCase(GenericConstants.SigntoolSignNoVerifyOperationCode)
                );

            // Check if the sample file is an appx file and get the hash algorithm
            string appxAlgorithmOverride = string.Empty;
            string sampleFilePath = batch.SignRequestFiles.FirstOrDefault().SourceLocation;
            if (Utilities.HasIxPackageExtension(sampleFilePath) &&
                Utilities.TryGetIxPackageHash(sampleFilePath, out HashAlgorithmName? appxHashName))
            {
                appxHashName ??= HashAlgorithmName.SHA256;
                appxAlgorithmOverride = appxHashName.ToString();
            }

            foreach (StaticSigningOperation signtoolOp in signtoolOps)
            {
                signtoolOp.Parameters["OpusName"] = certificateInfo.ReleaseCertificateDetails.DisplayName;
                signtoolOp.Parameters["OpusInfo"] = certificateInfo.ReleaseCertificateDetails.Url.ToString();

                // Only override file digest if it is present and appxAlgorithmOverride is not empty
                if (signtoolOp.Parameters.TryGetValue("FileDigest", out _) &&
                    !appxAlgorithmOverride.IsNullOrEmpty())
                {
                    signtoolOp.Parameters["FileDigest"] = $"/fd \"{appxAlgorithmOverride}\"";
                }

                if (scenarioHandle.SkipMarkerChecks)
                {
                    signtoolOp.Parameters["RELAXEDMARKERCHECK"] = RemoveMarkerCheckValue;
                }

                List<string> scenarioSignedAttributes = scenarioHandle.Scenario.SignedAttributes;
                if (!scenarioSignedAttributes.IsNullOrEmpty())
                {
                    signtoolOp.Parameters[SignedAttributeName] = ConstructSignedAttributes(scenarioSignedAttributes, signtoolOp.Parameters);
                }
            }
        }
    }

    /// <summary>
    /// Generates an ESRP (Enterprise Signing and Release Platform) data file based on the provided signing information
    /// and scenario handle.
    /// </summary>
    /// <remarks>This method supports both legacy and modern ESRP data file generation processes. The choice
    /// of process is determined by the <paramref name="useLegacy"/> parameter. If the legacy process is used, the
    /// method delegates to <c>GenerateEsrpDataFileLegacy</c>. For the modern process, the method dynamically determines
    /// the operation type and generates the appropriate signing data file.</remarks>
    /// <param name="scenarioHandle">The handle representing the signing scenario, including configuration and context information.</param>
    /// <param name="signInfos">A list of signing information objects that define the files and metadata to be signed.</param>
    /// <param name="data">When the method returns, contains the data structure representing the ESRP submission, or <see langword="null"/>
    /// if no operations are generated.</param>
    /// <param name="scenariosNotSupportingBinaryId">An array of scenarios that do not support binary ID signing. This influences whether binary ID signing is enabled.</param>
    /// <param name="useLegacy">A bool indicating whether to use the legacy ESRP data file generation process to use the legacy process; otherwise, false.</param>
    /// <returns>A string representing the path of the generated ESRP data file.</returns>
    /// <exception cref="SignerException">Thrown if required input is missing, such as the certificate subject, or if the operation type is unsupported.</exception>
    public static string GenerateEsrpDataFile(
        ScenarioHandle scenarioHandle,
        List<SignInfo> signInfos,
        out SubmissionRequest data,
        string[]? scenariosNotSupportingBinaryId,
        bool useLegacy = true)
    {
        if (scenarioHandle is null)
        {
            throw new SignerException($"Cannot {nameof(AuthenticodeSign)}, Required input missing: {nameof(scenarioHandle)}");
        }

        if (signInfos.IsNullOrEmpty())
        {
            throw new SignerException($"Cannot {nameof(AuthenticodeSign)}, Required input missing: {nameof(signInfos)}");
        }

        CertificateInfo certificateInfo = GetCertificateInfoFromScenarioHandle(scenarioHandle);

        if (certificateInfo.Subject is null)
        {
            throw new SignerException($"Cannot {nameof(AuthenticodeSign)}, Required input missing: {nameof(certificateInfo.Subject)}");
        }

        // If we have an explicit COPS override, always use legacy functionality to create request
        // TODO: We should merge the override logic into the modern configuration builder as we move away from the legacy scenarios.
        string copsFilePath = Path.Combine(Variables.SigningEsrpConfigDir ?? string.Empty, $"{scenarioHandle.PrsOperationData?.COPS}.json");
        if (useLegacy || (Variables.SigningEsrpCopsOverrideFiles?.Contains(copsFilePath, StringComparer.OrdinalIgnoreCase) ?? false))
        {
            return GenerateEsrpDataFileLegacy(
                scenarioHandle,
                certificateInfo,
                signInfos,
                scenariosNotSupportingBinaryId,
                out data);
        }

        bool enableBinaryId = !(scenariosNotSupportingBinaryId?.Contains(scenarioHandle.Scenario.Name, StringComparer.OrdinalIgnoreCase)) ?? true;

        Operation[] ops = EsrpOperationFactory.CreateOperations(scenarioHandle, certificateInfo);
        Operation? op = ops.FirstOrDefault();
        if (op is null)
        {
            Log.Info($"Unable to create operation from Scenario, falling back to COPS file", new[]
            {
                new KVP("ScenarioName", scenarioHandle.Scenario.Name),
            });

            return GenerateEsrpDataFileLegacy(
                scenarioHandle,
                certificateInfo,
                signInfos,
                scenariosNotSupportingBinaryId,
                out data);
        }

        switch (op)
        {
            case DynamicSigningOperation:
                DynamicSigningData dynamicData = GenerateDynamicSigningData([.. ops.Select(o => (DynamicSigningOperation)o)], certificateInfo.Subject.ToString(), enableBinaryId, signInfos);
                UpdateDynamicSigntoolParameters(dynamicData, certificateInfo, scenarioHandle);
                data = dynamicData;
                return EsrpClientDynamicSignDataFile(dynamicData);
            case StaticSigningOperation:
                StaticSigningData staticData = GenerateStaticSigningData([.. ops.Select(o => (StaticSigningOperation)o)], enableBinaryId, signInfos);
                UpdateStaticSigntoolParameters(staticData, certificateInfo, scenarioHandle);
                data = staticData;
                return EsrpClientStaticSignDataFile(staticData);
            default:
                throw new SignerException($"Operation type '{op.GetType()}' is not supported.");
        }

    }

    /// <summary>
    /// Generates an ESRP data file for signing operations using either dynamic or static signing data.
    /// </summary>
    /// <remarks>This method determines whether to use dynamic or static signing data based on the provided
    /// inputs and generates the corresponding ESRP data file. It also updates signing tool parameters and outputs the
    /// associated operations for the signing batches.</remarks>
    /// <param name="scenarioHandle">The handle representing the signing scenario, including the PRS ID required for policy resolution.</param>
    /// <param name="certificateInfo">Information about the certificate used for signing, including its subject.</param>
    /// <param name="signInfos">A list of signing information objects that define the files and metadata to be signed.</param>
    /// <param name="scenariosNotSupportingBinaryId">An array of scenarios that do not support binary ID signing. If the PRS ID matches one of these IDs,
    /// binary ID signing will be disabled.</param>
    /// <param name="data">When the method returns, contains the data structure representing the ESRP submission, or <see langword="null"/>
    /// <returns>The path to the generated ESRP data file.</returns>
    /// <exception cref="SignerException">Thrown if the PRS ID in <paramref name="scenarioHandle"/> is <see langword="null"/> or if the policy data cannot
    /// be loaded for the specified PRS ID.</exception>
    public static string GenerateEsrpDataFileLegacy(
        ScenarioHandle scenarioHandle,
        CertificateInfo certificateInfo,
        List<SignInfo> signInfos,
        string[]? scenariosNotSupportingBinaryId,
        out SubmissionRequest data)
    {
        if (scenarioHandle.PrsId?.Id is null)
        {
            throw new SignerException($"Cannot {nameof(AuthenticodeSign)}, Required input missing: {nameof(scenarioHandle.PrsId.Id)}");
        }

        // check if we need to use test op codes
        bool useTestOpCodes = ShouldUseEsrpTestOpCodes(signInfos);

        string? policyData = LoadPolicyFragment(scenarioHandle.PrsId.Id, useTestOpCodes);
        if (policyData is null)
        {
            throw new SignerException($"Cannot {nameof(AuthenticodeSign)}, Required input missing: {nameof(policyData)}");
        }

        if (certificateInfo.Subject is null)
        {
            throw new SignerException($"Cannot {nameof(AuthenticodeSign)}, Required input missing: {nameof(certificateInfo.Subject)}");
        }

        bool enableBinaryId = !(scenariosNotSupportingBinaryId?.Contains(scenarioHandle.Scenario.Name, StringComparer.OrdinalIgnoreCase)) ?? true;

        DynamicSigningData? dynamicSigningData = GenerateDynamicSigningData(policyData, certificateInfo.Subject.ToString(), enableBinaryId, signInfos);
        if (dynamicSigningData is not null)
        {
            UpdateDynamicSigntoolParameters(dynamicSigningData, certificateInfo, scenarioHandle);
            data = dynamicSigningData;
            return EsrpClientDynamicSignDataFile(dynamicSigningData);
        }
        else
        {
            StaticSigningData staticSignData = GenerateStaticSigningData(policyData, enableBinaryId, signInfos);
            UpdateStaticSigntoolParameters(staticSignData, certificateInfo, scenarioHandle);
            data = staticSignData;
            return EsrpClientStaticSignDataFile(staticSignData);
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
    public bool AuthenticodeSign(ScenarioHandle scenarioHandle, List<SignInfo> signInfos)
    {
        string signingDataFile = GenerateEsrpDataFile(
            scenarioHandle,
            signInfos,
            out SubmissionRequest data,
            ScenariosNotSupportingBinaryId,
            useLegacy: !Variables.UseScenarioFileSignPolicies);

        List<string> filesToSign = signInfos.Select(x => x.FileName).ToList();

        string[] esrpAuthFiles = EsrpClientAuthFiles(scenarioHandle.SigningType);
        string outputLog = EsrpClientTempFile();

        return scenarioHandle.Scenario?.Name?.Equals("sbom", StringComparison.OrdinalIgnoreCase) is true
            ? EsrpCoseSign(
                // TODO: This is not the cleanest, should fix
                ((StaticSigningData)data).SignBatches.FirstOrDefault().SigningInfo.Operations.FirstOrDefault() ?? throw new ArgumentException("KeyCode not found."),
                esrpAuthFiles,
                filesToSign,
                signInfos[0].SigningType,
                outputLog,
                policyFileSigningTypeOverride: scenarioHandle.SigningType)
            : RunEsrpClient(
                signingDataFile,
                esrpAuthFiles,
                filesToSign,
                signInfos[0].SigningType,
                outputLog,
                policyFileSigningTypeOverride: scenarioHandle.SigningType);

    }

    /// <summary>
    /// Strong name sign a set of file with EsrpClient
    /// </summary>
    /// <param name="key">CopsId used to sign with.</param>
    /// <param name="signInfos">The sign info files that contain information about each file.</param>
    /// <param name="signingType">The signing level to sign at.</param>
    /// True if the files were successfully signed, false otherwise.
    public bool StrongNameSign(string? key, List<SignInfo> signInfos, SigningType signingType)
    {
        string? policyData = LoadPolicyFragment(key);
        if (policyData is null)
        {
            throw new SignerException($"Cannot {nameof(StrongNameSign)}, Required input missing: {nameof(policyData)}");
        }
        if (signInfos.IsNullOrEmpty())
        {
            throw new SignerException($"Cannot {nameof(StrongNameSign)}, Required input missing: {nameof(signInfos)}");
        }

        StaticSigningData staticSignData = GenerateStaticSigningData(policyData, false, signInfos);
        string signingDataFile = EsrpClientStaticSignDataFile(staticSignData);
        List<string> fileList = signInfos.Select(x => x.FileName).ToList();
        string[] esrpAuthFiles = EsrpClientAuthFiles(signingType);
        string outputLog = EsrpClientTempFile();
        return RunEsrpClient(signingDataFile, esrpAuthFiles, fileList, signingType, outputLog, policyFileSigningTypeOverride: SigningType.ReleaseSignAlways);
    }

    /// <summary>
    /// Gets esrp scan results for a list of input files.
    /// </summary>
    /// <param name="inputFiles">list of input files to scan.</param>
    /// <returns>True if scan is complete, otherwise false</returns>
    public bool EsrpScan(List<string> inputFiles)
    {
        ArgumentNullException.ThrowIfNull(inputFiles);

        return RunEsrpClientScan(inputFiles);
    }

    /// <summary>
    /// Gets the certificate info associated with a scenario handle.
    /// </summary>
    /// <param name="scenarioHandle">The scenario handle.</param>
    /// <returns>The certificate info</returns>
    public static CertificateInfo GetCertificateInfoFromScenarioHandle(ScenarioHandle? scenarioHandle)
    {
        // Use the first cert for PRS signing if there are multiple.
        CertificateInfo? certificateInfo = null;
        if (scenarioHandle is not null)
        {
            certificateInfo = scenarioHandle.CertificateInfos.OrderBy(certificate => certificate.HashAlgorithm).FirstOrDefault();
        }

        return certificateInfo?.ReleaseCertificateDetails is null
            ? throw new InvalidOperationException("Unable to perform PRS signing without valid release certificate details.")
            : certificateInfo;
    }

    /// <summary>
    /// Specifies whether ESRP signing is enabled for the current signing type
    /// </summary>
    /// <param name="signingType">The signing type</param>
    /// <returns>True if enabled; false otherwise</returns>
    public bool EsrpEnabled(SigningType signingType)
    {
        return signingType switch
        {
            SigningType.FlightSignAlways => Variables.SigningPrssEsrpClientFlightLoadPercentage > 0,
            SigningType.ReleaseSignAlways => true,
            _ => false,
        };
    }

    /// <summary>
    /// Returns the build configuration value for authentication json file or the default
    /// path if build configuration is not set. If the file is a .list file, it will instead
    /// load all files but in a random order, so using first, will distribute over the available clients
    /// </summary>
    /// <param name="signingType">The signing type</param>
    /// <returns>An array of json file names</returns>
    public string[] EsrpClientAuthenticationJsonFileNames(SigningType signingType)
    {
        string authFilePath =
            signingType == SigningType.TestSignOnly && !string.IsNullOrEmpty(Variables.SigningPrssEsrpClientAuthJsonTest)
                ? Variables.SigningPrssEsrpClientAuthJsonTest :
            signingType == SigningType.FlightSignAlways && !string.IsNullOrEmpty(Variables.SigningPrssEsrpClientAuthJsonFlight)
                ? Variables.SigningPrssEsrpClientAuthJsonFlight :
            signingType == SigningType.ReleaseSignAlways && !string.IsNullOrEmpty(Variables.SigningPrssEsrpClientAuthJsonProduction)
                ? Variables.SigningPrssEsrpClientAuthJsonProduction :
            !string.IsNullOrEmpty(Variables.SigningPrssEsrpClientAuthJson)
                ? Variables.SigningPrssEsrpClientAuthJson :
                GetSigningListBySigningLevel(signingType);

        // check if it is a list file, if so, instead read the list files
        if (Path.GetExtension(authFilePath) == ".list")
        {
            string listContent = ResourceHelper.ReadAllTextFromResourceOrFile(authFilePath)
                 ?? throw new FileNotFoundException($"No resource or file found at path '{authFilePath}'.", authFilePath);

            string[] listOptions = listContent.Split(Environment.NewLine.ToCharArray(), StringSplitOptions.RemoveEmptyEntries);

            return listOptions
                // randomly order
                .OrderBy(authFile => Random.Shared.Next())
                // swap the existing list file with the auth file
                .Select(authFile => Path.Combine(Variables.EsrpClientAuthCertsDir, authFile))
                .ToArray();
        }

        return [authFilePath];
    }

    /// <summary>
    /// Gets the hard coded list files based on the signing level. This only works for windows.
    /// </summary>
    /// <param name="signingType">The signing type</param>
    /// <returns>The list file for windows signing</returns>
    /// <exception cref="InvalidOperationException">If the signing type is not specified.</exception>
    private string GetSigningListBySigningLevel(SigningType signingType)
    {
        return signingType switch
        {
            SigningType.TestSignOnly => "ESRPConfig.authcerts.windows_test.list",
            SigningType.FlightSignAlways => "ESRPConfig.authcerts.windows_flight.list",
            SigningType.ReleaseSignAlways => "ESRPConfig.authcerts.windows_production.list",
            _ => throw new InvalidOperationException($"Invalid signing type: {signingType}"),
        };
    }

    /// <summary>
    /// Returns the build configuration value for authentication json file or the default
    /// path if build configuration is not set. If the file is a .list file, it will instead
    /// load all files but in a random order, so using first, will distribute over the available clients
    /// </summary>
    /// <returns>An array of json file names</returns>
    public string[] EsrpClientAuthenticationScanJsonFileNames()
    {
        string authFilePath =
        !string.IsNullOrEmpty(Variables.ScanningEsrpClientAuthJson)
            ? Variables.ScanningEsrpClientAuthJson :
            DefaultScanAuthCerts;

        // check if it is a list file, if so, instead read the list files
        if (Path.GetExtension(authFilePath) == ".list")
        {
            string listContent = ResourceHelper.ReadAllTextFromResourceOrFile(authFilePath)
                 ?? throw new FileNotFoundException($"No resource or file found at path '{authFilePath}'.", authFilePath);

            string[] listOptions = listContent.Split(Environment.NewLine.ToCharArray(), StringSplitOptions.RemoveEmptyEntries);

            return listOptions
                // randomly order
                .OrderBy(authFile => Random.Shared.Next())
                // swap the existing list file with the auth file
                .Select(authFile => Path.Combine(Variables.EsrpClientAuthCertsDir, authFile))
                .ToArray();
        }

        return [authFilePath];
    }

    /// <summary>
    /// Returns if the test op codes should be used for the given set of sign infos.
    /// </summary>
    /// <param name="signInfos">The list of sign infos to check.</param>
    /// <returns>True if test op codes should be used, false otherwise.</returns>
    public static bool ShouldUseEsrpTestOpCodes(List<SignInfo> signInfos)
    {
        if (signInfos is null || signInfos.Count == 0)
        {
            return false;
        }

        string[] testToolingExtensions = Variables.RedirectExtensionsToEsrpTestOperations?.Split(',') ?? [];
        bool useTestOpCodes = signInfos
            .Any(si => testToolingExtensions.ContainsIgnoreCase(Path.GetExtension(si.FileName)));

        return useTestOpCodes;
    }

    /// <summary>
    /// Load content of ESRP COPS file.
    /// </summary>
    /// <param name="copsId">Identifier used to load signing operations</param>
    /// <param name="useTestOpCode">If true, use the test Op codes to Esrp <c>SigntoolvNextSign</c> and <c>SigntoolvNextVerify</c></param>
    /// <returns>The text of the policy file</returns>
    /// <exception cref="ArgumentException">Thrown when invalid copsId is passed to the method.</exception>
    /// <exception cref="FileNotFoundException">Thrown when cops file is not found.</exception>
    public static string? LoadPolicyFragment(string? copsId, bool useTestOpCode = false)
    {
        if (string.IsNullOrWhiteSpace(copsId))
        {
            throw new ArgumentException($"Invalid {nameof(copsId)}, unable to retrieve ESRP COPS file.");
        }

        // Read ESRP COPS file from override files first.
        // This is the list of ESRP COPS files maintained in the OS repo.
        // Ex: 755021502.json, 855021502.json - both are related to DRTM scenario.
        string copsFile = Path.Combine(Variables.SigningEsrpConfigDir ?? string.Empty, $"{copsId}.json");
        string? copsFileContent = null;
        if (Variables.SigningEsrpCopsOverrideFiles is not null &&
            Variables.SigningEsrpCopsOverrideFiles.Contains(copsFile, StringComparer.OrdinalIgnoreCase))
        {
            if (RetryFileHelper.FileExists(copsFile))
            {
                Log.Info($"Loaded EsrpClient COPS fragment file from file '{copsFile}'");
                copsFileContent = RetryFileHelper.ReadAllText(copsFile, Log.InfoTelemetry);
            }
            else
            {
                // Throw exception if the ESRP COPS file listed in the override files doesn't exist.
                // Don't fail-over to the data library resource as it might not have the expected keycode,
                // which can lead to using older keycode and break DRTM scenarios.
                throw new FileNotFoundException($"Unable to locate esrp cops file listed in parameter {nameof(Variables.SigningEsrpCopsOverrideFiles)}.", copsFile);
            }
        }

        // load from resource if not found in override files
        if (copsFileContent is null)
        {
            string resourceCopsFile = $"ESRPConfig.cops.{copsId}.json";
            if (ResourceHelper.Exists(resourceCopsFile))
            {
                Log.Info($"Loaded EsrpClient COPS fragment file from resource '{resourceCopsFile}'");
                copsFileContent = ResourceHelper.ReadAllText(resourceCopsFile);
            }
        }

        if (copsFileContent is not null)
        {
            // If we are asked to use the test Op codes
            // we want to replace specific op codes with the test versions
            if (useTestOpCode)
            {
                Log.Info("Overriding ESRP COPS file to use test Op codes");

                try
                {
                    JArray copsJson = JArray.Parse(copsFileContent);
                    foreach (JObject operation in copsJson.OfType<JObject>())
                    {
                        string? currentOpCode = operation["OperationCode"]?.ToString();
                        string newOpCode = currentOpCode switch
                        {
                            "SigntoolSign" => "SigntoolvNextSign",
                            "SigntoolVerify" => "SigntoolvNextVerify",
                            // There isn't an override for flight.
                            // We have to do this by replacing the binaries in the signtool directory instead
                            // When doing that we don't have a flag to enable it anymore, it is in an always on state
                            // Take caution when rolling binary changes
                            //"SigntoolSignNoVerify" => "SigntoolvNextSign",
                            _ => currentOpCode
                        };
                        operation["OperationCode"] = newOpCode;
                    }

                    // replace content with updated Op codes
                    copsFileContent = copsJson.ToString(Formatting.Indented);
                }
                catch (Exception e)
                {
                    Log.Error(ErrorCodes.DeserializeError, $"Parsing COPs file failed during ESRP test environment override: {e.Message}");
                    throw;
                }
            }

            return copsFileContent;
        }

        throw new FileNotFoundException($"Unable to locate ESRP COPS file", $"{copsId}.json");
    }

    /// <summary>
    /// Creates the DynamicSigningData object
    /// </summary>
    /// <param name="policyText">The JSON operation data</param>
    /// <param name="subjectName">The subject name to use for dynamic operations</param>
    /// <param name="enableBinaryId">Enables passing BinaryId for this operation</param>
    /// <param name="signInfos">The Set of files to create the DynamicSigningData object for</param>
    /// <returns></returns>
    public static DynamicSigningData? GenerateDynamicSigningData(string policyText, string subjectName, bool enableBinaryId, List<SignInfo> signInfos)
        => GenerateDynamicSigningData(JsonConvert.DeserializeObject<DynamicSigningOperation[]>(policyText), subjectName, enableBinaryId, signInfos);

    /// <summary>
    /// Creates the DynamicSigningData object
    /// </summary>
    /// <param name="dynamicSigningOperations">The operation data</param>
    /// <param name="subjectName">The subject name to use for dynamic operations</param>
    /// <param name="enableBinaryId">Enables passing BinaryId for this operation</param>
    /// <param name="signInfos">The Set of files to create the DynamicSigningData object for</param>
    /// <returns></returns>
    public static DynamicSigningData? GenerateDynamicSigningData(DynamicSigningOperation[]? dynamicSigningOperations, string subjectName, bool enableBinaryId, List<SignInfo> signInfos)
    {
        if (dynamicSigningOperations is null)
        {
            return null;
        }

        if (!dynamicSigningOperations.Any(t => !string.IsNullOrWhiteSpace(t.CertTemplateName)))
        {
            return null;
        }

        // TODO - remove the Authenticode_SignTool_FDSHA256 support once ESRP gets SigntoolSign fixed to support dynamic signing properly ; Work Item: 40102093
        foreach (DynamicSigningOperation operations in dynamicSigningOperations
            .Where(x =>
                x.OperationCode.EqualsIgnoreCase(GenericConstants.SigntoolSignOperationCode) ||
                x.OperationCode.EqualsIgnoreCase(GenericConstants.AuthenticodeSignToolOperationCode)))
        {
            if (!string.IsNullOrWhiteSpace(operations.CertSubjectName))
            {
                operations.CertSubjectName = subjectName;
            }
        }

        string groupId = !string.IsNullOrWhiteSpace(Variables.WBABuildGuid) ?
            Variables.WBABuildGuid : EventSourceRootedActivity.GetRelatedActivityId().ToString();

        DynamicSigningData dynamicSignData = new()
        {
            Version = "1.0.0",
            GroupId = groupId,
            ContextData = GenerateContextData()
        };

        var signInfoGroups = signInfos.GroupBy(s => new { s.BinaryHash, s.CodeAuthorization })
            .Select(y => new
            {
                y.Key.BinaryHash,
                signInfos = y.ToList()
            }).ToArray();

        dynamicSignData.SignBatches = new DynamicSigningFileBatch[signInfoGroups.Length];

        for (int index = 0; index < signInfoGroups.Length; index++)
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
                    SourceLocation = Path.GetFullPath(x.FileName),
                    CustomerCorrelationId = groupId,
                }).ToArray(),
            };

            if (enableBinaryId && !string.IsNullOrWhiteSpace(signInfoGroups[index].BinaryHash))
            {
                // Now update the Operations block with the per group data
                IEnumerable<DynamicSigningOperation> signtoolOps = dynamicSignData.SignBatches[index].SigningInfo.Operations
                .Where(x =>
                    x.OperationCode.EqualsIgnoreCase(GenericConstants.SigntoolSignOperationCode) ||
                    x.OperationCode.EqualsIgnoreCase(GenericConstants.AuthenticodeSignToolOperationCode) ||
                    x.OperationCode.EqualsIgnoreCase(GenericConstants.SigntoolSignNoVerifyOperationCode)
                );

                foreach (DynamicSigningOperation signtoolOp in signtoolOps)
                {
                    string signedAttributeValue = $"1.3.6.1.4.1.311.10.3.28 {signInfoGroups[index].BinaryHash}";
                    signtoolOp.Parameters[SignedAttributeName] =
                        ConstructSignedAttributes([signedAttributeValue], signtoolOp.Parameters);
                }
            }
        }

        return dynamicSignData;
    }

    /// <summary>
    /// Gets the ESRP config file
    /// </summary>
    /// <returns>The config file if found</returns>
    /// <exception cref="FileNotFoundException">Log file is not found</exception>
    internal string GetEsrpClientConfigFile()
    {
        string configFile = string.IsNullOrWhiteSpace(Variables.EsrpClientConfigurationFile) is false
            ? Variables.EsrpClientConfigurationFile
            : Path.Combine(EsrpConfigPath, GenericConstants.ConfigJson);

        return !RetryFileHelper.FileExists(configFile)
            ? throw new FileNotFoundException($"Unable to find config policy file {configFile}", configFile)
            : configFile;
    }

    /// <summary>
    /// Gets the ESRP scan config file
    /// </summary>
    /// <returns>The scan config file if found</returns>
    /// <exception cref="FileNotFoundException">Log file is not found</exception>
    internal string GetEsrpClientScanConfigFile()
    {
        string configScanFile = string.IsNullOrWhiteSpace(Variables.EsrpClientScanConfigurationFile) is false
            ? Variables.EsrpClientScanConfigurationFile
            : Path.Combine(EsrpConfigPath, GenericConstants.ConfigScanJson);

        return !RetryFileHelper.FileExists(configScanFile)
            ? throw new FileNotFoundException($"Unable to find scan config policy file {configScanFile}", configScanFile)
            : configScanFile;
    }

    /// <summary>
    /// Gets the policy file
    /// </summary>
    /// <param name="signingType">The signing type</param>
    /// <returns></returns>
    /// <exception cref="FileNotFoundException">The policy file is not found</exception>
    internal string GetEsrpClientPolicyFile(SigningType signingType)
    {
        string policyFile;

        if (string.IsNullOrWhiteSpace(Variables.EsrpClientPolicyFile) is false)
        {
            // set the policy file based on the global override
            policyFile = Variables.EsrpClientPolicyFile;
        }
        else
        {
            // get the default policy file name based on the signing type
            string defaultPolicyFileName = signingType switch
            {
                SigningType.NoSigning =>
                    throw new ArgumentException("Signing type NoSigning is not supported for Esrp Signing", nameof(signingType)),
                SigningType.TestSignOnly =>
                    GenericConstants.PolicyDigestSignJson,
                SigningType.FlightSignAlways =>
                    !string.IsNullOrEmpty(Variables.SigningPrssLazyScan)
                    ? GenericConstants.PolicyDigestLazyScanJson
                    : GenericConstants.PolicyDigestOnlyJson,
                SigningType.ReleaseSignAlways =>
                    GenericConstants.PolicyJson,
                _ =>
                    throw new ArgumentException($"Unknown signing type: {signingType}", nameof(signingType))
            };

            // get the default policy full file path
            policyFile = Path.Combine(EsrpConfigPath, defaultPolicyFileName);
        }

        // get the override policy full file path if any
        string overridePolicyFile = signingType switch
        {
            SigningType.TestSignOnly => Variables.EsrpClientPolicyFileTest,
            SigningType.FlightSignAlways => Variables.EsrpClientPolicyFileFlight,
            SigningType.ReleaseSignAlways => Variables.EsrpClientPolicyFileProduction,
            _ => null
        };

        // if the override policy file name is empty, set it to null so we can cascade below
        if (string.IsNullOrWhiteSpace(overridePolicyFile))
        {
            overridePolicyFile = null;
        }

        // prefer the specific override policy file if it exists, otherwise use the previously determined policy file
        policyFile = overridePolicyFile ?? policyFile;

        // ensure the file exists
        return !RetryFileHelper.FileExists(policyFile)
            ? throw new FileNotFoundException($"Unable to find policy file {policyFile}", policyFile)
            : policyFile;
    }

    internal string GetEsrpClientScanPolicyFile()
    {
        string policyFile;

        if (!string.IsNullOrWhiteSpace(Variables.EsrpClientScanPolicyFile))
        {
            // set the policy file based on the global override
            policyFile = Variables.EsrpClientScanPolicyFile;
        }
        else
        {
            // get the default policy full file path
            policyFile = Path.Combine(EsrpConfigPath, GenericConstants.PolicyScanJson);
        }

        // ensure the file exists
        return !RetryFileHelper.FileExists(policyFile)
            ? throw new FileNotFoundException($"Unable to find policy file {policyFile}", policyFile)
            : policyFile;
    }

    /// <summary>
    /// Gets the set of auth file in a random order
    /// </summary>
    /// <returns>The auth files in random order</returns>
    /// <param name="signingType">The signing type</param>
    /// <exception cref="FileNotFoundException">The auth file is not found</exception>
    private string[] EsrpClientAuthFiles(SigningType signingType)
    {
        string[] authFiles = EsrpClientAuthenticationJsonFileNames(signingType);

        foreach (string authFile in authFiles)
        {
            if (RetryFileHelper.FileExists(authFile) is false)
            {
                throw new FileNotFoundException($"Unable to find authentication policy file {authFile}", authFile);
            }
        }

        return authFiles;
    }

    /// <summary>
    /// Gets the set of scan auth file in a random order
    /// </summary>
    /// <returns>The auth files in random order</returns>
    /// <exception cref="FileNotFoundException">The auth file is not found</exception>
    private string[] EsrpClientScanAuthFiles()
    {
        string[] authFiles = EsrpClientAuthenticationScanJsonFileNames();

        foreach (string authFile in authFiles)
        {
            if (RetryFileHelper.FileExists(authFile) is false)
            {
                throw new FileNotFoundException($"Unable to find authentication scan policy file {authFile}", authFile);
            }
        }

        return authFiles;
    }

    private static string EsrpClientDynamicSignDataFile(DynamicSigningData dynamicSignData)
    {
        string dstaticSignDataFile = Utilities.GenerateUniqueTempFilePath();
        string jsonMessage = JsonConvert.SerializeObject(dynamicSignData, Formatting.Indented);
        RetryFileHelper.WriteAllText(dstaticSignDataFile, jsonMessage, Log.InfoTelemetry);
        return dstaticSignDataFile;
    }

    private static string EsrpClientStaticSignDataFile(StaticSigningData staticSignData)
    {
        string staticSignDataFile = Utilities.GenerateUniqueTempFilePath();
        string jsonMessage = JsonConvert.SerializeObject(staticSignData, Formatting.Indented);
        RetryFileHelper.WriteAllText(staticSignDataFile, jsonMessage, Log.InfoTelemetry);
        return staticSignDataFile;
    }

    private static string EsrpClientScanFile(ScanRequest scanRequestData)
    {
        string scanRequestFile = Utilities.GenerateUniqueTempFilePath();
        string jsonMessage = JsonConvert.SerializeObject(scanRequestData, Formatting.Indented);
        RetryFileHelper.WriteAllText(scanRequestFile, jsonMessage, Log.InfoTelemetry);
        return scanRequestFile;
    }

    private static string EsrpClientScanStatusRequestFile(ScanStatusRequest scanStatusRequestData)
    {
        string scanStatusRequestFile = Utilities.GenerateUniqueTempFilePath();
        string jsonMessage = JsonConvert.SerializeObject(scanStatusRequestData, Formatting.Indented);
        Log.Info($"scanStatusRequest Json:{jsonMessage}");
        RetryFileHelper.WriteAllText(scanStatusRequestFile, jsonMessage, Log.InfoTelemetry);
        return scanStatusRequestFile;
    }

    /// <summary>
    /// Used to convert json enum strings to their respective int values.
    /// When deserializing <see cref="MS.Ess.EsrpClient.Contracts.Common.HashType"/> and <see cref="StatusCode"/> the
    /// strings are not automatically converted to the correct int enum value, this replaces the strings with the correct int value.
    /// </summary>
    /// <param name="json"></param>
    /// <returns></returns>
    private static string CleanJsonEnums(string json)
    {
        // Map for fileHashType
        Dictionary<string, string> fileHashTypeMap = Enum.GetValues(typeof(MS.Ess.EsrpClient.Contracts.Common.HashType))
            .Cast<MS.Ess.EsrpClient.Contracts.Common.HashType>()
            .ToDictionary(
                e =>
                {
                    MemberInfo member = typeof(MS.Ess.EsrpClient.Contracts.Common.HashType).GetMember(e.ToString()).First();
                    EnumMemberAttribute attribute = member.GetCustomAttribute<EnumMemberAttribute>();
                    string value = attribute?.Value ?? e.ToString();
                    return $@"""fileHashType"":\s*""{value}""";
                },
                e => $@"""fileHashType"":{(int)e}");

        // Map for hashType
        Dictionary<string, string> hashTypeMap = Enum.GetValues(typeof(MS.Ess.EsrpClient.Contracts.Common.HashType))
            .Cast<MS.Ess.EsrpClient.Contracts.Common.HashType>()
            .ToDictionary(
                e =>
                {
                    MemberInfo member = typeof(MS.Ess.EsrpClient.Contracts.Common.HashType).GetMember(e.ToString()).First();
                    EnumMemberAttribute attribute = member.GetCustomAttribute<EnumMemberAttribute>();
                    string value = attribute?.Value ?? e.ToString();
                    return $@"""hashType"":\s*""{value}""";
                },
                e => $@"""hashType"":{(int)e}");

        // Map for statusCode
        Dictionary<string, string> statusCodeMap = Enum.GetValues<StatusCode>()
            .Cast<StatusCode>()
            .ToDictionary(
                e =>
                {
                    MemberInfo member = typeof(StatusCode).GetMember(e.ToString()).First();
                    EnumMemberAttribute attribute = member.GetCustomAttribute<EnumMemberAttribute>();
                    string value = attribute?.Value ?? e.ToString();
                    return $@"""statusCode"":\s*""{value}""";
                },
                e => $@"""statusCode"":{(int)e}");

        // Map for status
        Dictionary<string, string> statusMap = Enum.GetValues<StatusCode>()
            .Cast<StatusCode>()
            .ToDictionary(
                e =>
                {
                    MemberInfo member = typeof(StatusCode).GetMember(e.ToString()).First();
                    EnumMemberAttribute attribute = member.GetCustomAttribute<EnumMemberAttribute>();
                    string value = attribute?.Value ?? e.ToString();
                    return $@"""status"":\s*""{value}""";
                },
                e => $@"""status"":{(int)e}");

        foreach (var kvp in fileHashTypeMap)
        {
            json = Regex.Replace(json, kvp.Key, kvp.Value);
        }

        foreach (var kvp in statusCodeMap)
        {
            json = Regex.Replace(json, kvp.Key, kvp.Value);
        }

        foreach (var kvp in hashTypeMap)
        {
            json = Regex.Replace(json, kvp.Key, kvp.Value);
        }

        foreach (var kvp in statusMap)
        {
            json = Regex.Replace(json, kvp.Key, kvp.Value);
        }

        return json;
    }

    private static string EsrpClientTempFile()
    {
        return Utilities.GenerateUniqueTempFilePath();
    }

    /// <summary>
    /// Makes a deep copy of the DynamicSigningOperation structure
    /// </summary>
    /// <param name="source"></param>
    /// <returns></returns>
    private static DynamicSigningOperation[] CloneDynamicSigningOperations(DynamicSigningOperation[] source)
    {
        DynamicSigningOperation[] clone = new DynamicSigningOperation[source.Length];

        for (int index = 0; index < source.Length; index++)
        {
            clone[index] = new DynamicSigningOperation
            {
                KeyCode = source[index].KeyCode,
                OperationCode = source[index].OperationCode,
                Parameters = [],
                CertSubjectName = source[index].CertSubjectName,
                CertTemplateName = source[index].CertTemplateName
            };

            foreach (string? key in source[index].Parameters.Keys)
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
        StaticSigningOperation[] clone = new StaticSigningOperation[source.Length];

        for (int index = 0; index < source.Length; index++)
        {
            clone[index] = new StaticSigningOperation
            {
                KeyCode = source[index].KeyCode,
                OperationCode = source[index].OperationCode,
                Parameters = []
            };
            foreach (string? key in source[index].Parameters.Keys)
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
        StaticSigningOperation[]? staticSigningOperations = JsonConvert.DeserializeObject<StaticSigningOperation[]>(policyText)
            ?? throw new SignerException($"Unable to deserialize policy text: {policyText}");

        return GenerateStaticSigningData(staticSigningOperations, enableBinaryId, signInfos);
    }

    /// <summary>
    /// Creates the StaticSigningData object
    /// </summary>
    /// <param name="staticSigningOperations">operation data</param>
    /// <param name="enableBinaryId">Enables passing BinaryId for this operation</param>
    /// <param name="signInfos">Set of files to create the StaticSigningData object for</param>
    /// <returns></returns>
    public static StaticSigningData GenerateStaticSigningData(StaticSigningOperation[] staticSigningOperations, bool enableBinaryId, IEnumerable<SignInfo> signInfos)
    {
        string detachedExtension = string.Empty;

        string correlationId = !string.IsNullOrWhiteSpace(Variables.WBABuildGuid) ?
            Variables.WBABuildGuid : EventSourceRootedActivity.GetRelatedActivityId().ToString();

        StaticSigningData staticSignData = new()
        {
            Version = "1.0.0",
            GroupId = correlationId,
            ContextData = GenerateContextData()
        };

        //Determine if we have a p7 signing event in which case we need to set the destination file
        List<StaticSigningOperation>? p7Ops = staticSigningOperations
            .Where(x => x.OperationCode.EqualsIgnoreCase("SigntoolPKCS7Sign"))
            .ToList();
        if (p7Ops?.Count != 0 && p7Ops?.Count != staticSigningOperations.Length)
        {
            throw new NotSupportedException("Can not mix p7 signing and other operations");
        }

        if (p7Ops?.Count != 0)
        {
            detachedExtension = DetachedP7Extension;
        }

        //Determine if we have cose sign detached to set the destination extension
        bool coseSignDetatched = staticSigningOperations
            .Any(x => x.Parameters.ContainsKey("CoseFlags") && (x.Parameters["CoseFlags"].Contains("detached")));

        if (coseSignDetatched)
        {
            detachedExtension = DetachedCoseExtension;
        }

        var signInfoGroups = signInfos.GroupBy(s => new { s.BinaryHash, s.CodeAuthorization })
            .Select(y => new
            {
                y.Key.BinaryHash,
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
                SignRequestFiles = [.. signInfoGroups[index].signInfos.Select(x => new FileEntry
                {
                    // EsrpClient handles long paths internally
                    SourceLocation = Path.GetFullPath(x.FileName),
                    CustomerCorrelationId = correlationId,

                    // This is needed if the output is a detached signature file (p7)
                    DestinationLocation = string.IsNullOrEmpty(detachedExtension) // Check for detached scenario
                        ? null // Base Case: Not a detached signing scenario, so leaving as null
                        : Path.ChangeExtension( // A detached extension was found, so need to build additional output path
                            x.FileName, // The original name of the file to be signed
                            detachedExtension.EqualsIgnoreCase(DetachedCoseExtension)
                                ? detachedExtension // If COSE, replace the extension
                                : $"{Path.GetExtension(x.FileName)}.{detachedExtension}") // If not COSE (i.e. p7) append it
                })]
            };

            if (enableBinaryId && !string.IsNullOrWhiteSpace(signInfoGroups[index].BinaryHash))
            {
                // Now update the Operations block with the per group data
                IEnumerable<StaticSigningOperation> signtoolOps = staticSignData.SignBatches[index].SigningInfo.Operations
                    .Where(x =>
                        x.OperationCode.EqualsIgnoreCase(GenericConstants.SigntoolSignOperationCode) ||
                        x.OperationCode.EqualsIgnoreCase(GenericConstants.SigntoolSignNoVerifyOperationCode)
                    );

                foreach (StaticSigningOperation signtoolOp in signtoolOps)
                {
                    string signedAttributeValue = $"1.3.6.1.4.1.311.10.3.28 {signInfoGroups[index].BinaryHash}";
                    signtoolOp.Parameters[SignedAttributeName] =
                        ConstructSignedAttributes([signedAttributeValue], signtoolOp.Parameters);
                }
            }
        }

        return staticSignData;
    }

    private static Dictionary<string, string> GenerateContextData()
    {
        Dictionary<string, string> contextData = [];

        string? wbaBuildGuid = Variables.WBABuildGuid;
        if (!string.IsNullOrEmpty(wbaBuildGuid))
        {
            contextData.Add(WbaBuildGuidEnv, wbaBuildGuid);
        }
        string? wbaBuildPlatformGuid = Variables.WBABuildPlatformGuid;
        if (!string.IsNullOrEmpty(wbaBuildPlatformGuid))
        {
            contextData.Add("WBA_BUILDPLATFORMGUID", wbaBuildPlatformGuid);
        }
        string? wbaBuildBranch = Variables.WBABuildBranch;
        if (!string.IsNullOrEmpty(wbaBuildBranch))
        {
            contextData.Add(WbaBuildBranchEnv, wbaBuildBranch);
        }

        return contextData;
    }

    /// <summary>
    /// Run EsrpClient scan command
    /// </summary>
    /// <param name="inputFiles">Path to list of files to be scanned</param>
    /// <returns>true if command is successful and malware is NOT found; false otherwise.</returns>
    private bool RunEsrpClientScan(List<string> inputFiles)
    {
        if (!Variables.EsrpScanningEnabled)
        {
            Log.Info("ESRP Scanning flag is set to false");
            return false;
        }

        UnsetURTRun();

        string[] esrpScanAuthFiles = EsrpClientScanAuthFiles();
        string esrpScanAuthFile = esrpScanAuthFiles[0];
        string outputLog = EsrpClientTempFile();
        string scanPolicyFile = GetEsrpClientScanPolicyFile();
        string scanConfigFile = GetEsrpClientScanConfigFile();

        Config scanConfig = new();
        string scanConfigText = RetryFileHelper.ReadAllText(scanConfigFile);
        scanConfig = JsonConvert.DeserializeObject<Config>(scanConfigText);
        TimeSpan esrpTimeout = GetEsrpTimeout(scanConfigFile);

        ScanRequest scanRequest = GenerateScanRequest(inputFiles);
        string scanRequestFile = EsrpClientScanFile(scanRequest);

        // setting timeout time before starting any scanning
        DateTime endTime = DateTime.Now.AddSeconds(esrpTimeout.TotalSeconds);

        //Usage: EsrpClient.exe
        //    EsrpClient.exe ScanSubmit
        // -a < Authentication details json, It can be a Path to the json file or json string or the json file path should be set in the environment variable >
        // -p < Policy details json, It can be a Path to the json file or json string or the json file path should be set in the environment variable >
        // -c < Config details json, It can be a Path to the json file or json string or the json file path should be set in the environment variable >
        // -i < jobFile which contains details about the files to be scanned >
        // -o < stdout / outfile path for response json>
        // -l < logging level(Error, Warning, Progress, Information, Verbose)
        // - f < stdout / file path for logging >>
        string args = $"SubmitScan -a \"{esrpScanAuthFile}\" -c \"{scanConfigFile}\" -p \"{scanPolicyFile}\" -i \"{scanRequestFile}\" -o STDOUT -f \"{outputLog}\" -l Verbose";
        Log.UpsertToSummary(new KVP("EsrpScanAuthFile", esrpScanAuthFile));

        ProcessHelperResult result = ProcessHelper.Execute(esrpTimeout, Variables.EsrpClientPath!, args);

        string? allConsoleOutputLines = string.Join(Environment.NewLine, result.AllStandardOutputLines);
        if (!result.Succeeded)
        {
            if (result.AllStandardOutputLines.Count != 0)
            {
                Log.Error(ErrorCodes.ESRPSubmitScanningError, $"{nameof(RunEsrpClientScan)} console output:{Environment.NewLine}{allConsoleOutputLines}");
            }

            Log.Error(ErrorCodes.ESRPSubmitScanningError, $"EsrpClient returned {result.ReturnCode} when running SubmitScan.");
            return false;
        }

        // ScanSubmissionResponse scanSubmissionResponse;
        ScanBatchSubmissionResponse scanSubmissionResponseBatch;
        try
        {
            // just need the JSON part of the allConsoleOutputLines, the first line could be something else
            // this might be overkill but just want to be safe that we can successfully just deserialize the correct JSON
            Log.Info($"SubmitScan returned the following: {Environment.NewLine}{allConsoleOutputLines}");
            int startIndex = allConsoleOutputLines.IndexOf('{');
            int endIndex = allConsoleOutputLines.LastIndexOf('}');

            if (startIndex != -1 && endIndex != -1 && endIndex > startIndex)
            {
                string jsonPart = allConsoleOutputLines.Substring(startIndex, endIndex - startIndex + 1);
                string correctJson = CleanJsonEnums(jsonPart);
                DataContractJsonSerializer serializer = new(typeof(ScanBatchSubmissionResponse));
                using (MemoryStream ms = new(Encoding.UTF8.GetBytes(correctJson)))
                {
                    scanSubmissionResponseBatch = (ScanBatchSubmissionResponse)serializer.ReadObject(ms);
                }

                Log.Info($"SubmitScan JSON response: {correctJson}");
            }
            else
            {
                Log.Error(ErrorCodes.ESRPSubmitScanningError, "Could not find a valid JSON block in the output.");
                throw new ScanningException("Failed to process scan results. Could not find a valid JSON block in the output.");
            }
        }
        catch (Exception ex)
        {
            Log.Error(ErrorCodes.ESRPSubmitScanningError, $"RunEsrpClientScan failed: {ex.Message}");
            throw new ScanningException($"Failed to process scan results. Threw {ex.GetType().Name}.", ex);
        }

        if (scanSubmissionResponseBatch == null)
        {
            throw new ScanningException("Failed to process scan results. Serializer returned null.");
        }

        try
        {
            foreach (ScanSubmissionResponse scanSubmissionResponse in scanSubmissionResponseBatch.SubmissionResponses)
            {
                if (scanSubmissionResponse.StatusCode == StatusCode.Inprogress && scanSubmissionResponse.ErrorInfo == null)
                {
                    Log.Info($"SubmitScan still in progress, response status code: {scanSubmissionResponse.StatusCode}");
                }
                else if (scanSubmissionResponse.StatusCode == StatusCode.FailCanRetry)
                {
                    Log.Error(ErrorCodes.ESRPScanFailedCanRetry, $"SubmitScan returned with a {scanSubmissionResponse.StatusCode}, retry of scan can be attempted");
                    throw new ScanningException($"Failed to run EsrpClient scan command output, please retry the scan.", ErrorCodes.ESRPScanFailedCanRetry);
                }
                else if (scanSubmissionResponse.StatusCode == StatusCode.Pass)
                {
                    Log.Info($"SubmitScan returned with a {scanSubmissionResponse.StatusCode}, can now check for status");
                }
                // Status is either PendingAnalysis which can take 72 hours to resolve or FailDoNotRetry which does not indicate a success.
                // return false for either of those status options.
                else if (scanSubmissionResponse.ErrorInfo != null && scanSubmissionResponse.StatusCode == StatusCode.FailDoNotRetry)
                {
                    Log.Error(ErrorCodes.ESRPScanFailedDoNotRetry, $"SubmitScan returned with a {scanSubmissionResponse.StatusCode}, results inconclusive, error code shown: {scanSubmissionResponse.ErrorInfo}");
                    throw new ScanningException($"Failed to run EsrpClient SubmitScan, please retry the scan, error code:{scanSubmissionResponse.ErrorInfo}", ErrorCodes.ESRPScanFailedDoNotRetry);
                }
                else if (scanSubmissionResponse.ErrorInfo != null && scanSubmissionResponse.StatusCode == StatusCode.PendingAnalysis)
                {
                    Log.Error(ErrorCodes.ESRPScanPendingResults, $"SubmitScan returned with a {scanSubmissionResponse.StatusCode}, results inconclusive, error shown: {scanSubmissionResponse.ErrorInfo}");
                    throw new ScanningException($"Failed to run EsrpClient SubmitScan, status code:{scanSubmissionResponse.StatusCode}", ErrorCodes.ESRPScanPendingResults);
                }
                else if (scanSubmissionResponse.StatusCode == StatusCode.PendingAnalysis)
                {
                    Log.Error(ErrorCodes.ESRPScanPendingResults, $"SubmitScan returned with a {scanSubmissionResponse.StatusCode}, results inconclusive");
                    throw new ScanningException($"Failed to run EsrpClient SubmitScan", ErrorCodes.ESRPScanPendingResults);
                }
                else
                {
                    Log.Error(ErrorCodes.ESRPScanFailedDoNotRetry, $"SubmitScan returned with a {scanSubmissionResponse.StatusCode}, results inconclusive");
                    throw new ScanningException($"Failed to run EsrpClient SubmitScan, please retry the scan", ErrorCodes.ESRPScanFailedDoNotRetry);
                }

                if (Variables.EsrpScanningBlockEnabled)
                {
                    bool firstCall = true;

                    ScanStatusResponse scanStatusResponse = new()
                    {
                        StatusCode = StatusCode.Inprogress,
                    };

                    ScanStatusRequest scanStatusRequest = new()
                    {
                        OperationIds = new List<Guid>() { scanSubmissionResponse.OperationId }
                    };

                    string scanStatusRequestFile = EsrpClientScanStatusRequestFile(scanStatusRequest);
                    Log.Info($"SubmitScan still in progress, will now attempt to check ScanStatus for {scanStatusRequest.OperationIds.First()} with correlationId: {scanSubmissionResponse.CustomerCorrelationId}");

                    while (scanStatusResponse.StatusCode == StatusCode.Inprogress && DateTime.Now < endTime)
                    {
                        // wait 6 seconds on the first call
                        if (firstCall)
                        {
                            Log.Info($"First call to ScanStatus, waiting {Variables.ScanWaitInitialSeconds} seconds");
                            Thread.Sleep(TimeSpan.FromSeconds(Variables.ScanWaitInitialSeconds));
                            firstCall = false;
                        }
                        else
                        {
                            // wait 30 seconds here every call after
                            Log.Info($"Calling ScanStatus, waiting {Variables.ScanWaitSeconds} seconds");
                            Thread.Sleep(TimeSpan.FromSeconds(Variables.ScanWaitSeconds));
                        }

                        string statusArgs = $"ScanStatus -a \"{esrpScanAuthFile}\" -i \"{scanStatusRequestFile}\" -o STDOUT -f \"{outputLog}\" -l Verbose";

                        ProcessHelperResult statusResult = ProcessHelper.Execute(esrpTimeout, Variables.EsrpClientPath!, statusArgs);
                        allConsoleOutputLines = string.Join(Environment.NewLine, statusResult.AllStandardOutputLines);
                        if (!statusResult.Succeeded)
                        {
                            if (statusResult.AllStandardOutputLines.Count != 0)
                            {
                                Log.Error(ErrorCodes.ESRPScanningStatusError, $"{nameof(RunEsrpClientScan)} console output:{Environment.NewLine}{allConsoleOutputLines}");
                            }

                            Log.Error(ErrorCodes.ESRPScanningStatusError, $"EsrpClient returned {statusResult.ReturnCode} when running ScanStatus.");

                            if (firstCall)
                            {
                                // something is causing scanStatus call to fail if it's the first fall.
                                // otherwise the result might be a failDoNotRetry for the file in which case we want to try
                                // parsing the result and returning the correct error code.
                                throw new ScanningException("Failed to run EsrpClient ScanStatus command.", ErrorCodes.ESRPScanningStatusError);
                            }
                        }

                        Log.Info($"scanStatus returned the following: {allConsoleOutputLines}");
                        // just need the JSON part of the allConsoleOutputLines, the first line could be something else
                        // this might be overkill but just want to be safe that we can successfully just deserialize the correct JSON
                        try
                        {
                            int startIndex = allConsoleOutputLines.IndexOf('{');
                            int endIndex = allConsoleOutputLines.LastIndexOf('}');
                            ScanBatchCompletionResponse scanStatusBatchResponse;
                            if (startIndex != -1 && endIndex != -1 && endIndex > startIndex)
                            {
                                string jsonPart = allConsoleOutputLines.Substring(startIndex, endIndex - startIndex + 1);
                                string correctJson = CleanJsonEnums(jsonPart);
                                DataContractJsonSerializer serializer = new(typeof(ScanBatchCompletionResponse));
                                using (MemoryStream ms = new(Encoding.UTF8.GetBytes(correctJson)))
                                {
                                    scanStatusBatchResponse = (ScanBatchCompletionResponse)serializer.ReadObject(ms);
                                }
                                scanStatusResponse = scanStatusBatchResponse.SubmissionResponses.First();
                                Log.Info($"Scan status response:{correctJson}");
                            }
                            else
                            {
                                Log.Error(ErrorCodes.ESRPScanningStatusError, "Could not find a valid JSON block in the output.");
                                throw new ScanningException("Failed to process scan results.");
                            }
                        }
                        catch (Exception ex)
                        {
                            Log.Error(ErrorCodes.ESRPScanningStatusError, $"RunEsrpClientScan failed: {ex.Message}");
                            throw new ScanningException("Failed to process scan results.", ex);
                        }

                        Log.Info($"scanStatusResponse returned with {scanStatusResponse.StatusCode}");
                    }

                    if (scanStatusResponse.StatusCode == StatusCode.FailCanRetry)
                    {
                        Log.Error(ErrorCodes.ESRPScanFailedCanRetry, $"ScanStatus returned with a {scanStatusResponse.StatusCode}, retry of scan can be attempted");
                        if (scanStatusResponse.ErrorInfo != null)
                        {
                            throw new ScanningException($"Failed to run EsrpClient ScanStatus, please retry the scan, error info:{scanStatusResponse.ErrorInfo}", ErrorCodes.ESRPScanFailedCanRetry);
                        }
                        else
                        {
                            throw new ScanningException($"Failed to run EsrpClient ScanStatus, status code:{scanStatusResponse.StatusCode}", ErrorCodes.ESRPScanFailedCanRetry);
                        }
                    }
                    else if (scanStatusResponse.StatusCode == StatusCode.Inprogress)
                    {
                        Log.Info($"Scan did not complete before {endTime} for {scanStatusResponse.OperationId}. Ending scanning due to timeout.");
                        throw new ScanningException($"Scan did not complete before {endTime} for {scanStatusResponse.OperationId}. Ending scanning due to timeout.", ErrorCodes.ESRPScanTimeoutError);
                    }
                    else if (scanStatusResponse.StatusCode == StatusCode.Pass)
                    {
                        Log.Info($"ScanStatus returned with a {scanStatusResponse.StatusCode}, no malware found");
                        return true;
                    }
                    else if (scanStatusResponse.StatusCode == StatusCode.FailDoNotRetry)
                    {
                        if (scanStatusResponse.ErrorInfo != null)
                        {
                            Log.Error(ErrorCodes.ESRPScanFailedDoNotRetry, $"ScanStatus returned with a {scanStatusResponse.StatusCode}, potential malware found, error code shown: {scanStatusResponse.ErrorInfo}");
                            throw new ScanningException($"EsrpClient ScanStatus returned with a {scanStatusResponse.StatusCode}, potential malware found, error code:{scanStatusResponse.ErrorInfo}", ErrorCodes.ESRPScanFailedDoNotRetry);
                        }
                        else
                        {
                            Log.Error(ErrorCodes.ESRPScanFailedDoNotRetry, $"ScanStatus returned with a {scanStatusResponse.StatusCode}, potential malware found");
                            throw new ScanningException($"EsrpClient ScanStatus returned with a {scanStatusResponse.StatusCode}, potential malware found", ErrorCodes.ESRPScanFailedDoNotRetry);
                        }
                    }
                    else
                    {
                        // PendingAnalysis StatusCode which means results are inconclusive and can take up to 72 hours to return.
                        if (scanStatusResponse.ErrorInfo != null)
                        {
                            Log.Error(ErrorCodes.ESRPScanPendingResults, $"ScanStatus returned with a {scanStatusResponse.StatusCode}, results inconclusive, error code shown: {scanStatusResponse.ErrorInfo}");
                            throw new ScanningException($"Failed to run EsrpClient ScanStatus, please retry the scan, error code:{scanStatusResponse.ErrorInfo}", ErrorCodes.ESRPScanPendingResults);
                        }
                        else
                        {
                            Log.Error(ErrorCodes.ESRPScanPendingResults, $"ScanStatus returned with a {scanStatusResponse.StatusCode}, results inconclusive");
                            throw new ScanningException($"Failed to run EsrpClient ScanStatus, status code:{scanStatusResponse.StatusCode}", ErrorCodes.ESRPScanPendingResults);
                        }
                    }
                }
                else
                {
                    Log.Info($"EsrpScanningBlockEnabled set to {Variables.EsrpScanningBlockEnabled}, will not wait for results, scan is still in progress.");
                    return true;
                }
            }
        }
        catch (ScanningException ex)
        {
            Log.Error(ex.ErrorCodes, $"RunEsrpClientScan failed: {ex.Message}");
            throw;
        }
        catch (Exception ex)
        {
            Log.Error(ErrorCodes.ESRPScanningStatusError, $"RunEsrpClientScan failed: {ex.Message}");
            throw new ScanningException("Failed to process scan results.", ex);
        }

        return false;
    }

    /// <summary>
    /// Creates properly formatted ScanRequest for SubmitScan EsrpClient
    /// </summary>
    /// <param name="inputFiles">List of input file paths to be scanned.</param>
    /// <returns><see cref="ScanRequest"/></returns>
    private ScanRequest GenerateScanRequest(List<string> inputFiles)
    {
        string correlationId = !string.IsNullOrWhiteSpace(Variables.WBABuildGuid) ?
            Variables.WBABuildGuid : EventSourceRootedActivity.GetRelatedActivityId().ToString();

        List<FileInfo> files = inputFiles.Select(file =>
        {
            if (!RetryFileHelper.FileExists(file))
            {
                Log.Error(ErrorCodes.FileNotFound, $"Unable to find scan input file: '{file}'");
                throw new FileNotFoundException($"Unable to find scan input file: '{file}'", file);
            }

            byte[] fileContents = RetryFileHelper.ReadAllBytes(file);
            return new FileInfo
            {
                SourceLocation = file,
                CustomerCorrelationId = correlationId,
                SourceHash = Convert.ToBase64String(SHA256.HashData(fileContents)),
                SizeInBytes = fileContents.Length
            };
        }).ToList();

        ScanBatchInfo scanBatch = new()
        {
            SourceLocationType = FileLocationType.Unc,
            ScanRequestFiles = files
        };

        return new ScanRequest
        {
            ScanBatches = new List<ScanBatchInfo> { scanBatch },
            ContextData = GenerateContextData(),
            GroupId = correlationId
        };
    }

    /// <summary>
    /// Gets the ESRP timeout value from the client config file.
    /// </summary>
    /// <param name="clientConfigFile">The path to the ESRP client config file.</param>
    /// <returns>The timeout in the config file, or max value if not set</returns>
    private TimeSpan GetEsrpTimeout(string clientConfigFile)
    {
        JObject clientConfig = JObject.Parse(RetryFileHelper.ReadAllText(clientConfigFile));
        int esrpSessionTimeoutInSec = clientConfig["EsrpSessionTimeoutInSec"]?.ToObject<int>() ?? -1;
        TimeSpan esrpTimeout = TimeSpan.MaxValue;
        if (esrpSessionTimeoutInSec != -1)
        {
            esrpTimeout = TimeSpan.FromSeconds(esrpSessionTimeoutInSec)
                        + TimeSpan.FromMinutes(1.5); // add some time to let it close down naturally
        }
        return esrpTimeout;
    }

    /// <summary>
    /// Run EsrpClient
    /// </summary>
    /// <param name="signingDataFile">The signing data file</param>
    /// <param name="esrpAuthFiles">Set of ESRP auth json files that can be used</param>
    /// <param name="fileNames">The file names</param>
    /// <param name="signingType">The signing type</param>
    /// <param name="outputLog">Path to file where ESRP logs are written</param>
    /// <param name="policyFileSigningTypeOverride">The optional policy file override</param>
    /// <returns>True if successful; otherwise false</returns>
    private bool RunEsrpClient(
        string signingDataFile,
        string[] esrpAuthFiles,
        List<string> fileNames,
        SigningType signingType,
        string outputLog,
        SigningType? policyFileSigningTypeOverride = null)
    {
        ArgumentNullException.ThrowIfNull(signingDataFile);
        ArgumentNullException.ThrowIfNull(fileNames);

        UnsetURTRun();

        bool signSuccessful;
        int attempts = 1;

        string responseLog = EsrpClientTempFile();

        string clientConfigFile = GetEsrpClientConfigFile();
        SigningType actualSigningType = policyFileSigningTypeOverride ?? signingType;
        string clientPolicyFile = GetEsrpClientPolicyFile(actualSigningType);
        Stopwatch esrpClientStopwatch = Stopwatch.StartNew();

        //Usage: EsrpClient.exe
        //    EsrpClient.exe Sign
        // -a < Authentication details json, It can be a Path to the json file or json string or the json file path should be set in the environment variable >
        // -p < Policy details json, It can be a Path to the json file or json string or the json file path should be set in the environment variable >
        // -c < Config details json, It can be a Path to the json file or json string or the json file path should be set in the environment variable >
        // -i < jobFile which contains details about the files to be signed >
        // -o < stdout / outfile path for response json>
        // -l < logging level(Error, Warning, Progress, Information, Verbose)
        // - f < stdout / file path for logging >>

        TimeSpan maxEsrpTimeout = GetEsrpTimeout(clientConfigFile);
        DateTimeOffset maxTime = DateTimeOffset.Now.Add(maxEsrpTimeout);
        const int MaxAttemptsForReqSigningCertCheckFailedError = 5;
        int maxRetryAttempts = Variables.SigningPrssEsrpClientMaxAttempts;

        TimeSpan esrpTimeout = maxEsrpTimeout;
        if (Variables.SigningPrssEsrpClientUseTimeouts)
        {
            int? timeoutSec = actualSigningType switch
            {
                SigningType.TestSignOnly => Variables.SigningPrssEsrpClientTestSignTimeout,
                SigningType.FlightSignAlways => Variables.SigningPrssEsrpClientFlightSignTimeout,
                SigningType.ReleaseSignAlways => Variables.SigningPrssEsrpClientProductionSignTimeout,
                _ => null
            };

            if (timeoutSec is not null and > 0)
            {
                esrpTimeout = TimeSpan.FromSeconds(timeoutSec.Value);
            }
        }

        do
        {
            string esrpAuthFile = esrpAuthFiles[attempts % esrpAuthFiles.Length];
            string args = $"Sign -a \"{esrpAuthFile}\" -c \"{clientConfigFile}\" -p \"{clientPolicyFile}\" -i \"{signingDataFile}\" -o \"{responseLog}\" -f \"{outputLog}\" -l Verbose";
            Log.UpsertToSummary(new KVP("EsrpAuthFile", esrpAuthFile));
            Log.UpsertToSummary(new KVP("EsrpPolicyFile", clientPolicyFile));

            Stopwatch watch = Stopwatch.StartNew();
            ProcessHelperResult result = ProcessHelper.Execute(esrpTimeout, Variables.EsrpClientPath!, args);
            signSuccessful = result.Succeeded;
            watch.Stop();

            Log.InfoTelemetry($"ESRPClient attempt resulted in exit code {result.ReturnCode} in {watch.ElapsedMilliseconds}ms");

            TimeSpan waitTime = TimeSpan.Zero;
            if (!signSuccessful)
            {
                Log.Info($"{nameof(signSuccessful)} was not successful...", kvp: [new KVP(nameof(attempts), attempts.ToString())]);

                // Get all the raw data we can into telemetry to help debug failures without having to go to the build logs
                if (result.AllStandardOutputLines.Count != 0)
                {
                    string? allConsoleOutputContent = string.Join(Environment.NewLine, result.AllStandardOutputLines);
                    Log.InfoTelemetry($"{nameof(RunEsrpClient)} (attempt {attempts}) console output:{Environment.NewLine}{string.Join("", allConsoleOutputContent.TakeLast(LogConstants.MaxTelemetryMessageLength))}");
                }

                // TODO: Move all these files to blob storage instead and just list a link to the file paths in the telemetry log
                if (RetryFileHelper.FileExists(signingDataFile))
                {
                    string content = RetryFileHelper.ReadAllText(signingDataFile, Log.InfoTelemetry);
                    if (!string.IsNullOrWhiteSpace(content))
                    {
                        KVP[] kvp =
                        [
                            new KVP("FilePath", signingDataFile),
                                new KVP("Contents", string.Join("", content.TakeLast(LogConstants.MaxTelemetryMessageLength))),
                            ];

                        Log.Info($"ESRPClientLog.JobFile", kvp);
                    }
                }

                if (RetryFileHelper.FileExists(responseLog))
                {
                    string content = RetryFileHelper.ReadAllText(responseLog, Log.InfoTelemetry);
                    if (!string.IsNullOrWhiteSpace(content))
                    {
                        KVP[] kvp =
                        [
                            new KVP("FilePath", responseLog),
                                new KVP("Contents", string.Join("", content.TakeLast(LogConstants.MaxTelemetryMessageLength))),
                            ];

                        Log.Info($"ESRPClientLog.ResponseLog", kvp);
                    }
                }

                if (RetryFileHelper.FileExists(outputLog))
                {
                    string content = RetryFileHelper.ReadAllText(outputLog, Log.InfoTelemetry);
                    if (!string.IsNullOrWhiteSpace(content))
                    {
                        KVP[] kvp =
                        [
                            new KVP("FilePath", outputLog),
                                new KVP("Contents", string.Join("", content.TakeLast(LogConstants.MaxTelemetryMessageLength))),
                        ];

                        Log.Info($"ESRPClientLog.OutputLog", kvp);

                        // Update max attempts if request signing cert check failed error is detected.
                        if (maxRetryAttempts != MaxAttemptsForReqSigningCertCheckFailedError &&
                            content.Contains(ArgumentNotValidException, StringComparison.OrdinalIgnoreCase) &&
                            content.Contains(ReqSigningCertCheckFailedErrorMessage, StringComparison.OrdinalIgnoreCase))
                        {
                            maxRetryAttempts = MaxAttemptsForReqSigningCertCheckFailedError;
                        }
                    }
                }

                if ((!Variables.SigningPrssEsrpClientUseTimeouts && attempts >= maxRetryAttempts) ||
                    (Variables.SigningPrssEsrpClientUseTimeouts && DateTimeOffset.Now >= maxTime))
                {
                    // Parse and log ESRP error response
                    LogESRPResponse(responseLog);
                    Log.Error(ErrorCodes.ESRPSigningError, $"ESRPClient signing failed for '{result.ExecutablePath} {result.Arguments}'. Maximum amount of attempts ({attempts}) reached.  TSG at https://osgwiki.com/wiki/EsrpSigning_Error_Troubleshooting");

                    // Log more data about the response
                    ProcessEsrpLogs(outputLog, [.. result.AllStandardOutputLines], esrpAuthFile);
                }
                else
                {
                    waitTime = TimeSpan.FromSeconds(Random.Shared.Next(Variables.SigningPrssMinRetryWaitSeconds, Variables.SigningPrssMaxRetryWaitSeconds + 1));
                    Thread.Sleep(waitTime);
                }
            }

            SigningTelemetry.WriteSigningToolInvocationTelemetry(
                SigningTool.EsrpClient,
                actualSigningType,
                result.Succeeded,
                result.ReturnCode,
                watch.Elapsed,
                fileNames.Count,
                attempts,
                maxRetryAttempts,
                waitTime);
        } while (
            !signSuccessful &&
            ((!Variables.SigningPrssEsrpClientUseTimeouts && attempts++ < maxRetryAttempts) || // If not using timeouts, use the max attempts
            (Variables.SigningPrssEsrpClientUseTimeouts && DateTimeOffset.Now < maxTime)) // If using timeouts, use the max time
        );

        return signSuccessful;
    }

    /// <summary>
    /// Use EsrpGateway to COSE sign
    /// </summary>
    /// <param name="coseOperation">Operation representing the COSE sign submission</param>
    /// <param name="esrpAuthFiles">Set of ESRP auth json files that can be used</param>
    /// <param name="fileNames">The file names</param>
    /// <param name="signingType">The signing type</param>
    /// <param name="outputLog">Path to file where ESRP logs are written</param>
    /// <param name="policyFileSigningTypeOverride">The optional policy file override</param>
    /// <returns>True if successful; otherwise false</returns>
    private bool EsrpCoseSign(
        Operation coseOperation,
        string[] esrpAuthFiles,
        List<string> fileNames,
        SigningType signingType,
        string outputLog,
        SigningType? policyFileSigningTypeOverride = null)
    {
        ArgumentNullException.ThrowIfNull(fileNames);
        ArgumentNullException.ThrowIfNull(esrpAuthFiles);

        SigningType actualSigningType = policyFileSigningTypeOverride ?? signingType;
        bool signSuccessful;
        int attempts = 1;
        string clientId = string.Empty;
        int maxAttempts = Math.Max(Variables.SigningPrssEsrpClientMaxAttempts, EsrpGatewayMinAttempts);

        using (AutoResetEvent waitEvent = new(false))
        {
            do
            {
                string esrpAuthFile = esrpAuthFiles[attempts % esrpAuthFiles.Length];
                Log.UpsertToSummary(new KVP("EsrpAuthFile", esrpAuthFile));

                Stopwatch watch = Stopwatch.StartNew();

                ConcurrentQueue<string>? logQueue = null;
                AzureEventSourceListener? listener = null;

                try
                {
                    RetryFileHelper.WriteAllText(outputLog, $"Initializing {nameof(EsrpGatewayClient)}...");

                    // Setup listeners to capture logs from the ESRP Gateway and other Azure clients
                    logQueue = new ConcurrentQueue<string>();
                    listener = new AzureEventSourceListener((eventData, text) =>
                    {
                        string logText = $"[{eventData?.EventSource?.Name}] {text}";
                        logQueue.Enqueue(logText);

                        // Record the operation id immediately
                        if (logText.StartsWith(GatewayOperationIdEventString))
                        {
                            Log.InfoTelemetry(logText);
                        }
                    }, EventLevel.Verbose); // We want informational logs to be captured so we can get the ESRP operation id.

                    // Get the keycode from the operation data.
                    string keyCodeString = coseOperation.KeyCode;
                    ArgumentException.ThrowIfNullOrWhiteSpace(keyCodeString, "KeyCode");
                    KeyCode keyCode = KeyCode.FromString(keyCodeString);

                    EsrpGatewayClient client = BuildEsrpGatewayClient(esrpAuthFile);
                    ICoseSigner coseSigner = new EsrpGatewayCoseSigner(client, keyCode);

                    foreach (string file in fileNames)
                    {
                        // If indirect signing enabled, sign the file indirectly. Otherwise, sign the file detached.
                        bool indirectEnabled = Variables.IndirectCoseSigning;
                        bool useCoseHashEnvelopeFormat = Variables.IndirectCoseSigningHashEnvelopeFormat;

                        SignResult signResult = indirectEnabled
                            ? coseSigner.CoseSignIndirect(file, useCoseHashEnvelopeFormat: useCoseHashEnvelopeFormat)
                            : coseSigner.CoseSignDetached(file);

                        if (signResult == null ||
                            signResult.IsSuccess == false ||
                            signResult.SignedData.HasValue == false ||
                            signResult.SignedData.Value.IsEmpty == true)
                        {
                            string exMsg = $"Failed to COSE sign {file}";
                            throw signResult?.Exception is null
                                ? new SignerException(exMsg)
                                : new SignerException(exMsg, signResult.Exception);
                        }

                        ReadOnlyMemory<byte> signedBytes = signResult.SignedData.Value;
                        LongFileInfo coseFile = new(Path.ChangeExtension(file, DetachedCoseExtension));
                        RetryFileHelper.WriteAllBytes(coseFile.FullName, signedBytes.ToArray());

                        if (!coseFile.Exists || coseFile.Length <= 0)
                        {
                            throw new SignerException($"Failed to sign or write cose file for {file}");
                        }
                    }

                    signSuccessful = true;
                    watch.Stop();
                }
                catch (Exception e)
                {
                    signSuccessful = false;
                    watch.Stop();

                    KVP[] kvp =
                    [
                        new KVP("Exception", string.Join("", e.ToString().TakeLast(LogConstants.MaxTelemetryMessageLength))),
                        new KVP(nameof(attempts), attempts.ToString())
                    ];

                    Log.Info($"COSE sign attempt was not successful...", kvp);

                    if (attempts >= maxAttempts)
                    {
                        string msg = $"EsrpGateway signing failed. Maximum amount of attempts ({attempts}) reached.  TSG at https://osgwiki.com/wiki/EsrpSigning_Error_Troubleshooting";
                        Log.Error(ErrorCodes.ESRPSigningError, msg);

                        // Append verbose failure events to the output log
                        List<string> logLines = new([e.ToString()]);
                        logLines.AddRange(logQueue?.AsEnumerable().ToArray() ?? []);
                        RetryFileHelper.WriteAllLines(outputLog, logLines);

                        clientId = ProcessEsrpLogs(
                            outputLog,
                            [.. logLines],
                            esrpAuthFile).ClientId;
                    }
                    else
                    {
                        waitEvent.WaitOne(EsrpGatewayRetryDelay);
                    }
                }
                finally
                {
                    listener?.Dispose();
                }

                Log.InfoTelemetry($"ESRPGateway signing attempt resulted in {(signSuccessful ? "success" : "failure")} in {watch.ElapsedMilliseconds}ms");
                SigningTelemetry.WriteSigningToolInvocationTelemetry(
                    SigningTool.EsrpGateway,
                    actualSigningType,
                    signSuccessful,
                    signSuccessful ? 0 : (int)ErrorCodes.ESRPSigningError,
                    watch.Elapsed,
                    fileNames.Count,
                    attempts,
                    maxAttempts,
                    EsrpGatewayRetryDelay);
            } while (!signSuccessful && attempts++ < maxAttempts);
        }

        return signSuccessful;
    }

    private EsrpGatewayClient BuildEsrpGatewayClient(string esrpAuthFile, string id = "", ILogger? logger = null)
    {
        // Deserialize ESRP auth json file
        string authFileText = RetryFileHelper.ReadAllText(esrpAuthFile);
        EsrpGatewayAuthInfo? authConfig = JsonSerializer.Deserialize<EsrpGatewayAuthInfo>(authFileText, JsonOptions);
        ArgumentNullException.ThrowIfNull(authConfig);

        Log.InfoTelemetry($"ESRP Auth configuration: {authConfig}");

        // Get certificate providers for ESRP certs
        CertificateConfigHandler? certConfigHandler = new();
        IClientCertificateProvider authCertProvider = certConfigHandler.GetCertificateProvider(authConfig.AuthCert, logger: logger);
        IClientCertificateProvider reqCertProvider = certConfigHandler.GetCertificateProvider(authConfig.RequestSigningCert, logger: logger);

        // Generate SN+Issuer credential from the auth cert
        ClientCertificateCredentialOptions clientCertificateOptions = new()
        {
            // this sets SendX5c to true for using subject name/issuer auth for the ClientCertificateCredential.
            SendCertificateChain = true,
        };

        // Get tenant information. Some versions use TenantId, others use AadTenant.
        string tenant = string.IsNullOrWhiteSpace(authConfig.TenantId)
            ? string.IsNullOrWhiteSpace(authConfig.AadTenant)
                ? DefaultTenant // use default tenant if none provided (ESRPClient behaves this way too)
                : EsrpGatewayClientOptions.SupportedAadTenants[authConfig.AadTenant.ToUpper()]
            : authConfig.TenantId;

        // Create the ESRP credential
        TokenCredential esrpCred = new ClientCertificateProviderCertificateCredential(
            tenant,
            authConfig.ClientId,
            authCertProvider,
            clientCertificateOptions);

        // Determine the ESRP registration ID to use. If an explicit one is not provided, use the client ID.
        // (old behavior before ESRP supported auth identities with client IDs != ESRP client IDs).
        string esrpRegistrationId = string.IsNullOrWhiteSpace(authConfig.EsrpClientId)
            ? authConfig.ClientId
            : authConfig.EsrpClientId;

        // Create the ESRP gateway client
        EsrpGatewayClientOptions options = new(esrpRegistrationId, reqCertProvider)
        {
            Diagnostics =
            {
                ApplicationId = id,
                IsLoggingContentEnabled = false,
                IsDistributedTracingEnabled = true,
            },
            Retry =
            {
                Mode = RetryMode.Exponential,
                NetworkTimeout = EsrpGatewayNetworkTimeout
            }
        };

        return new EsrpGatewayClient(esrpCred, options);
    }

    /// <summary>
    /// Copies logs from ESRP console output and log file and saves them to a file under EsrpFailedLogPath
    /// </summary>
    /// <param name="outputLog">Path to a file containing the logs from ESRP</param>
    /// <param name="logLines">Array of strings representing ESRP logs</param>
    /// <param name="esrpAuthFile">The ESRP auth file to read the client ID from</param>
    /// <returns>EsrpClientAuthModel representing the auth json used to authenticate and make requests to ESRP</returns>
    /// <exception cref="SignerException">Exception thrown when the application is not able to read the ESRP client ID from esrpAuthFile</exception>
    private EsrpClientAuthModel ProcessEsrpLogs(string outputLog, string[] logLines, string esrpAuthFile)
    {
        if (logLines.Length != 0)
        {
            string? allOutputContent = string.Join(Environment.NewLine, logLines);
            Log.Error(ErrorCodes.ESRPSigningError, $"ESRP console output:{Environment.NewLine}{string.Join("", allOutputContent.TakeLast(LogConstants.MaxTelemetryMessageLength))}");
        }

        // save output to error log
        Directory.CreateDirectory(EsrpFailedLogPath);
        RecordOutputLog(outputLog);

        if (!RetryFileHelper.FileExists(esrpAuthFile))
        {
            throw new SignerException($"Cannot successfully call ESRP, unable to locate ESRP Auth file: {esrpAuthFile}.");
        }

        string clientAuthJson = RetryFileHelper.ReadAllText(esrpAuthFile, Log.InfoTelemetry);
        EsrpClientAuthModel? data = RecordCertificateChainFromAuthFile(esrpAuthFile, clientAuthJson);
        return data?.ClientId is not null
            ? data
            : throw new SignerException($"Cannot successfully call ESRP, unable to parse ClientId from {esrpAuthFile}.");
    }

    /// <summary>
    /// Logs the EsrpClient response and copies the log to output
    /// </summary>
    /// <param name="responseLogPath">The response log path</param>
    public void LogESRPResponse(string responseLogPath)
    {
        if (!string.IsNullOrWhiteSpace(responseLogPath) && RetryFileHelper.FileExists(responseLogPath))
        {
            string jsonResponse = RetryFileHelper.ReadAllText(responseLogPath, Log.InfoTelemetry);
            if (!string.IsNullOrWhiteSpace(jsonResponse))
            {
                string failedResponseLogDestination = Path.Combine(EsrpFailedLogPath, Path.GetFileName(responseLogPath));
                Directory.CreateDirectory(EsrpFailedLogPath);
                RetryFileHelper.CopyFile(responseLogPath, failedResponseLogDestination, false, Log.InfoTelemetry);

                List<ESRPResponse> responseCollection = EsrpClientLogsParser.GetResponses(jsonResponse);
                if (!responseCollection.IsNullOrEmpty())
                {
                    foreach (ESRPResponse response in responseCollection)
                    {
                        Log.Error(ErrorCodes.ESRPSigningError, nameof(ESRPResponse), response.ToKVP());
                    }
                }
                else
                {
                    Log.Error(ErrorCodes.ESRPSigningError, $"{nameof(ESRPResponse)} cannot be parsed because the json cannot be parsed {responseLogPath}");
                }
            }
            else
            {
                Log.Error(ErrorCodes.ESRPSigningError, $"{nameof(ESRPResponse)} cannot be parsed because the log is null or empty {responseLogPath}");
            }
        }
        else
        {
            Log.Error(ErrorCodes.ESRPSigningError, $"{nameof(ESRPResponse)} cannot be read because the response log does not exist!");
        }
    }

    private void RecordOutputLog(string outputLog)
    {
        if (RetryFileHelper.FileExists(outputLog))
        {
            LogErrors(outputLog);

            string failedLogDestination = Path.Combine(EsrpFailedLogPath, Path.GetFileName(outputLog));
            RetryFileHelper.CopyFile(outputLog, failedLogDestination, false, Log.InfoTelemetry);
            Log.Error(ErrorCodes.ESRPSigningError, $"Copied failed log file {outputLog} to {failedLogDestination}");
        }
        else
        {
            Log.Info($"EsrpClient failed and log file {outputLog} does not exist.");
        }
    }

    private static void LogErrors(string outputLog)
    {
        (List<string> errors, string extractFailedMessage) = EsrpClientLogsParser.ExtractErrors(outputLog);
        if (!string.IsNullOrEmpty(extractFailedMessage))
        {
            Log.Error(ErrorCodes.ESRPSigningError, extractFailedMessage);

            // Worst case if the error extraction failed, below processing can be performed at least.
            string[] lines = RetryFileHelper.ReadAllLines(outputLog, Log.InfoTelemetry);
            ProcessEsrpClientLogs(lines);
        }
        else
        {
            foreach (string error in errors)
            {
                Log.Error(ErrorCodes.ESRPSigningError, error);
            }
            ProcessEsrpClientLogs(errors);
        }
    }

    private EsrpClientAuthModel? RecordCertificateChainFromAuthFile(string authFile, string clientAuthJsonString)
    {
        (EsrpClientAuthModel? authData, string failMessage) =
            EsrpClientLogsParser.ExtractDataFromAuthJson(clientAuthJsonString, CertificateFileAndStoreWrapper);

        if (authData is null)
        {
            throw new SignerException($"Cannot {nameof(RecordCertificateChainFromAuthFile)}, unable to parse {authFile} to extract certificate chain information. {failMessage}");
        }

        StringBuilder contents = new($"Certificates chain info for certs in {authFile}{Environment.NewLine}");
        if (!string.IsNullOrEmpty(failMessage))
        {
            contents.AppendLine($"{failMessage}");
        }
        else
        {
            foreach (KeyValuePair<CertType, IEnumerable<X509Certificate2>> kvp in authData.CertsChain)
            {
                contents.AppendLine($"Certificates chain for {kvp.Key}:");
                IEnumerable<X509Certificate2> certs = kvp.Value;
                if (certs is not null)
                {
                    foreach (X509Certificate2 cert in kvp.Value)
                    {
                        contents.AppendLine(cert.ToString());
                    }
                }
                else
                {
                    contents.Append('\t').AppendLine("No certificates chain found.");
                }
            }
        }

        string certsLogFile = $@"{EsrpFailedLogPath}\AuthFileCertsChainLog_{DateTime.Now:yyyyMMddHHmmssfff}";
        RetryFileHelper.WriteAllText(certsLogFile, contents.ToString(), Log.InfoTelemetry);
        Log.Error(ErrorCodes.ESRPSigningError, $"Certificates information for client id {authData.ClientId} from {authFile} written to {certsLogFile}.");

        return authData;
    }

    // Public function to allow unit testing of log processing logic
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA2204", Justification = "Embedded URL address")]
    public static bool ProcessEsrpClientLogs(IEnumerable<string> lines)
    {
        if (lines.Any(t => t.Contains(KeysetDoesNotExist, StringComparison.OrdinalIgnoreCase)))
        {
            Log.Error(ErrorCodes.ESRPSigningError, "Failure due to missing keyset bug - Troubleshooting Guide at https://osgwiki.com/wiki/EsrpSigning_Error_Troubleshooting");
            return true;
        }

        return false;
    }

    private static string ConstructSignedAttributes(
        List<string> scenarioSignedAttributes, Dictionary<string, string> signToolOpParameters)
    {
        string signedAttributes = $"/sa {string.Join(SignedAttributesJoin, scenarioSignedAttributes)}";
        if (signToolOpParameters.TryGetValue(SignedAttributeName, out string? signedAttributeValueInOperation))
        {
            signedAttributes = $"{signedAttributeValueInOperation} {signedAttributes}";
        }

        return signedAttributes;
    }

    private static void UnsetURTRun()
    {
        // clear URT Run env vars used to redirect the .net framework location to sandboxed location
        Environment.SetEnvironmentVariable("COMPLUS_VERSION", null);
        Environment.SetEnvironmentVariable("COMPLUS_INSTALLROOT", null);
        Environment.SetEnvironmentVariable("COMPLUS_OnlyUseLatestClr", null);
        Environment.SetEnvironmentVariable("COMPLUS_DefaultVersion", null);
        Environment.SetEnvironmentVariable("COMPLUS_DbgJitDebugLaunchSetting", null);
        Environment.SetEnvironmentVariable("COMPLUS_NoGuiFromShim", null);
    }
}