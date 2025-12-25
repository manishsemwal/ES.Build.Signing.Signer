// <copyright file="WriteExpirationDateCommand.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Library.Commands;

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Security.Cryptography.Pkcs;
using System.Security.Cryptography.X509Certificates;

/// <summary>
/// Command line option to write expiration date for all scenario certificates to %OSBuildToolsRoot%\.machinedata\expirationdate.
/// </summary>
[Description("Writes expiration date for all scenario certificates per build signing level")]
[VerbName("writeexpirationdate")]
[SupportSpaceAsOptionValueSeparator]
public sealed class WriteExpirationDateCommand : TelemetryOptionsBase
{
    // Scenarios missing prs id and is skipped for all signing types
    // Drtm is a special case and the cert metadata is not carried with the signed artifact. We will invalidate cache.
    internal static readonly HashSet<string> SkippedScenarios = ["Drtm", "UapFirstPartyPPL", "UapSecondPartyPPL", "UapThirdPartyPPL"];

    // Scenarios unsupported for flight
    private readonly HashSet<string> FlightSkippedScenarios = [
        "AppStoreSkypeSha2",
        "CSWP2FileHash",
        "ProtectedProcessLightWPFileHash",
        "TCBProtectedProcessCsWP",
        "TCBProtectedProcessLightWPFileHash",
        "WindowsLicenses",
        "WindowsLicensesPKeyConfig",
        "WindowsSystemComponentAppStore",
        "WindowsUpdateBox",
        "WpOem",
        "WpOemPageHash"
        ];

    // Format when writing expiration date
    private const string DateFormat = "yyyy-MM-dd";
    private const string ExpiresPrefix = "Expires:";
    private const string NotAfterPrefix = "Not After:";
    private const string ValidFromPrefix = "Valid from:";
    private const string To = "to";


    /// <summary>
    /// This is the method that gets called once arguments are fully parsed.
    /// </summary>
    /// <returns>The exit code for the command - zero is success.</returns>
    protected override int Run()
    {
        LogVerboseInfoToStdOut = false;

        Initialize(nameof(WriteExpirationDateCommand));

        // FileAllowListPaths is set during response file generation and points to files in OS src.
        // Clear FileAllowListPaths for this command as we don't want to include the sample files in FileAllowList
        // and continue to sign for files with scenarios like IUMTCBProtectedProcess.
        // Clearing this will skip merging cert info files for FileAllowList and hence skip AllowList verification.
        FileAllowListPaths = null;

        using ITelemetryWatcher w = WatchRun();

        ArgumentNullException.ThrowIfNull(ExpirationDateFolderPath);

        int returnCode = default;
        try
        {
            CompositionRoot compositionRoot = new();
            compositionRoot.Initialize();

            SigningType signingType = compositionRoot.PrsIdProvider.GetSigningTypeByPolicy();

            // Remove signing type check for ReleaseSignAlways when it is enabled and validated in BuildXL
            if (signingType is SigningType.NoSigning || signingType is SigningType.ReleaseSignAlways)
            {
                Log.Info("Skipping WriteExpirationDate due to signing type",
                [
                    new KVP("Signing Type", signingType.ToString()),
                ]);
                return LogTelemetrySummary(nameof(WriteExpirationDateCommand), exitCode: returnCode);
            }

            AuthenticodeSigner authenticodeSigner = new(compositionRoot.AllowListVerifier, compositionRoot.SignInfoFactory, compositionRoot.AuthenReleaseSign, compositionRoot.AuthenTestSign, compositionRoot.AuthenFlightSign, compositionRoot.ScenarioFilterProvider, compositionRoot.DeferredSign);

            while (signingType != SigningType.NoSigning)
            {
                Sign(signingType, authenticodeSigner, compositionRoot.ScenarioProvider);
                WriteExpirationDate(signingType);

                signingType = signingType switch
                {
                    SigningType.ReleaseSignAlways => SigningType.FlightSignAlways,
                    SigningType.FlightSignAlways => SigningType.TestSignOnly,
                    SigningType.TestSignOnly => SigningType.NoSigning,
                    _ => throw new ArgumentOutOfRangeException(nameof(signingType), signingType, null),
                };
            }

            // writing a random guid to invalidate cache for buildxl when needed
            RetryFileHelper.WriteAllText(InvalidateCacheFilePath, Guid.NewGuid().ToString());

            // writing config file with the feature flag for enabling cache
            // we will check to invalidate cache during authenticode sign when signing.tarvalon.cache.enabled=true
            RetryFileHelper.WriteAllText(CacheConfigPath, $"{OptionsConstants.CacheEnabled}=true");

            if (returnCode is not ExitCode_Success)
            {
                Log.Error(ErrorCodes.WriteExpirationDateCommandError, "Signer.exe failed to write expiration date.");
            }
        }
        catch (Exception e)
        {
            Log.Error(ErrorCodes.UnhandledException, $"Unhandled exception when running command {nameof(WriteExpirationDateCommand)}");
            Log.Exception(ErrorCodes.UnhandledException, e);
        }

        return LogTelemetrySummary(nameof(WriteExpirationDateCommand), exitCode: returnCode);
    }

    /// <summary>
    /// For the given signing type it signs a sample file per scenario.        
    /// </summary>
    /// <param name="signingType">The signing type.</param>
    /// <param name="authenticodeSigner">Authenticode Signer object.</param>
    /// <param name="scenarioProvider">The scenario provider.</param>
    private void Sign(SigningType signingType, AuthenticodeSigner authenticodeSigner, ScenarioProvider scenarioProvider)
    {
        Scenario[] scenarios = FilterScenarios(scenarioProvider.GetScenarios(), signingType);

        // Create signingtype folder if it does not exist to get signed files per signing type
        string signingTypeSampleFilesPath = Path.Combine(SignedSampleFilesPath, signingType.ToString());

        foreach (Scenario scenario in scenarios)
        {
            string scenarioFilePath = Directory.GetFiles(CacheSampleFilesPath, $"{scenario.Name}.*").FirstOrDefault();

            if (scenarioFilePath is not null)
            {
                // create a scenario handle to invoke authenticodeSigner sign
                IScenarioHandleFactory factory = new ScenarioHandleFactory();
                ScenarioHandle handle = factory.Create(new ScenarioDescription(scenario.Name));
                handle.SigningType = signingType;

                // copy sample file because we need the unsigned file for other signing types
                string destinationPath = Path.Combine(signingTypeSampleFilesPath, Path.GetFileName(scenarioFilePath));
                RetryFileHelper.CopyFile(scenarioFilePath, destinationPath, true, Log.WarningTelemetry);

                List<FileMetadata> fileMetadataList = [new FileMetadata(destinationPath)];

                bool result = authenticodeSigner.Sign(handle, fileMetadataList);

                if (!result)
                {
                    Log.WarningTelemetry("Authenticode signing failed for scenario",
                    [
                        new KVP("Scenario", scenario.Name),
                        new KVP("SampleFilesFolderPath", signingTypeSampleFilesPath),
                        new KVP("SampleFilePath", destinationPath),
                        new KVP("Return Code", ErrorCodes.SigningWriteExpirationDateError.ToString())
                    ]);
                }
            }
            else
            {
                Log.WarningTelemetry("Cannot find sample file for scenario",
                [
                    new KVP("Scenario", scenario.Name),
                    new KVP("SampleFilesFolderPath", signingTypeSampleFilesPath),
                    new KVP("Return Code", ErrorCodes.SigningWriteExpirationDateError.ToString())
                ]);
            }
        }
    }

    /// <summary>
    /// Write expiration date for every signingtype_scenario combination
    /// </summary>
    /// <param name="signingType">The signing type.</param>

    private void WriteExpirationDate(SigningType signingType)
    {
        string type = signingType.ToString();

        // output directory for writing expiration dates
        string signingTypeExpirationDatePath = Path.Combine(ExpirationDateFolderPath, type);

        string signingTypeSampleFilesPath = Path.Combine(SignedSampleFilesPath, type);

        // ignore parsing detached signature files
        foreach (string filePath in Directory.GetFiles(signingTypeSampleFilesPath)
                    .Where(file => !Path.GetExtension(file).EqualsIgnoreCase(".p7") &&
                    !Path.GetExtension(file).EqualsIgnoreCase(".cose")))
        {
            string scenario = Path.GetFileNameWithoutExtension(filePath);
            DateTime? expirationDate = GetExpirationDate(scenario, filePath);

            if (expirationDate.HasValue)
            {
                string formattedDate = expirationDate.Value.ToString(DateFormat);

                RetryFileHelper.WriteAllText(Path.Combine(signingTypeExpirationDatePath, scenario), formattedDate, Log.Info);

                // Handle special case for OpcVsix
                if (scenario.Equals("Nuget", StringComparison.OrdinalIgnoreCase))
                {
                    // Write the VSIX file
                    string vsixFilePath = Path.Combine(signingTypeExpirationDatePath, "OpcVsix");
                    RetryFileHelper.WriteAllText(vsixFilePath, formattedDate, Log.Info);
                }
            }
            else
            {
                LogWarningTelemetry("Failed to write expiration date.", scenario, filePath, ErrorCodes.WriteExpirationDateError);
            }
        }
    }

    /// <summary>
    /// Gets the expiration date given scenario name and file path
    /// </summary>
    /// <param name="scenario">Scenario name.</param>
    /// <param name="filePath">Path to the signed file.</param>
    /// <returns>The expiration date as DateTime?</returns>
    public DateTime? GetExpirationDate(string scenario, string filePath)
    {
        try
        {
            switch (scenario)
            {
                case "Nuget":
                    // Call nuget.exe to verify signature
                    // We are using the same expiration date for opcvsix because vsixsigntool does not support printing certificate chain
                    return GetExpirationDateFromExternalTools(NuGetExePath, $"verify -Signatures \"{filePath}\"");
                case "OpcVsix":
                    // Special handling for VSIX packages
                    // vsixsigntool does not output certificate chain information
                    return null;
                case "SBOM":
                    string coseFilePath = Path.ChangeExtension(filePath, "cose");
                    return GetExpirationDateFromExternalTools(CoseSignExePath, $"validate /SignatureFile \"{coseFilePath}\" /Payload \"{filePath}\" /scd /RevocationMode NoCheck /AllowUntrusted");
                case "WindowsSystemComponentP7":
                case "PlatformManifest":
                    // Use the .p7 instead of the binary to get expiration date
                    try
                    {
                        X509Certificate2Collection certs = LoadPkcs7CollectionFromFile(filePath + ".p7");
                        return certs.FirstOrDefault()?.NotAfter;
                    }
                    catch (CryptographicException)
                    {
                        string updatedFilePath = Path.ChangeExtension(filePath, "p7");
                        X509Certificate2Collection certs = LoadPkcs7CollectionFromFile(updatedFilePath);
                        X509Certificate2? detachedCertificate = certs.FirstOrDefault();
                        if (detachedCertificate is null)
                        {
                            LogWarningTelemetry("Failed to read expiration date.", scenario, filePath, ErrorCodes.ReadExpirationDateError);
                            return null;
                        }
                        return detachedCertificate.NotAfter;
                    }
                default:
                    try
                    {
                        // X509CertificateLoader does not support loading cert from signed file https://github.com/dotnet/runtime/discussions/108740
                        // Suppress warning until we have a better way to do this.
#pragma warning disable SYSLIB0057
                        X509Certificate2 certificate = new(filePath);
#pragma warning restore SYSLIB0057
                        return certificate?.NotAfter;
                    }
                    catch (CryptographicException ex)
                    {
                        if (ex.Message.ContainsIgnoreCase("Cannot find the requested object"))
                        {
                            return GetExpirationDateFromExternalTools(SignToolPath, $"verify /v /all /pa \"{filePath}\"");
                        }
                        else
                        {
                            throw;
                        }
                    }
            }
        }
        catch (Exception ex)
        {
            Log.Warning(ex.Message,
            [
                new KVP("Scenario", scenario),
                new KVP("FilePath", filePath)
            ]);
            return null;
        }
    }

    private static X509Certificate2Collection LoadPkcs7CollectionFromFile(string filePath)
    {
        byte[] data = File.ReadAllBytes(filePath);
        SignedCms signedCms = new();
        signedCms.Decode(data);
        return signedCms.Certificates;
    }

    /// <summary>
    /// Logs warning telemetry message
    /// </summary>
    /// <param name="message">Telemetry message.</param>
    /// <param name="scenario">Scenario name.</param>
    /// <param name="filePath">Path to the signed file being parsed to get expiration date.</param>
    /// <param name="errorCode">Error code.</param>
    private void LogWarningTelemetry(string message, string scenario, string filePath, ErrorCodes errorCode)
    {
        Log.WarningTelemetry(message,
        [
            new KVP(nameof(scenario), scenario),
            new KVP(nameof(filePath), filePath),
            new KVP("Return Code", errorCode.ToString())
        ]);
    }

    /// <summary>
    /// Invokes external tool to extract expiration date
    /// </summary>
    /// <param name="toolPath">External tool path that will be invoked to get certificate expiration date.</param>
    /// <param name="arguments">External tool arguments.</param>
    /// <returns>expiration date or null if it does not exist.</returns>
    private DateTime? GetExpirationDateFromExternalTools(string toolPath, string arguments)
    {
        if (string.IsNullOrWhiteSpace(toolPath))
        { 
            Log.Info("Tool path is null or empty",
            [
                new KVP("ToolPath", toolPath)
            ]);
            return null;
        }

        if (!RetryFileHelper.FileExists(toolPath))
        {
            Log.Info("Tool path does not exist",
            [
                new KVP("ToolPath", toolPath)
            ]);
            return null;
        }

        ProcessHelperResult result = InvokeToolWithRetry(toolPath, arguments);

        if (result.ReturnCode is ExitCode_Success)
        {
            string? expirationDateLine = toolPath.ToLower() switch
            {
                var path when path.Equals(NuGetExePath, StringComparison.OrdinalIgnoreCase) =>
                    result.OutputStandardLines.FirstOrDefault(line => line.ContainsIgnoreCase(ValidFromPrefix) && line.ContainsIgnoreCase(To)),
                var path when path.Equals(CoseSignExePath, StringComparison.OrdinalIgnoreCase) =>
                    result.OutputStandardLines.FirstOrDefault(line => line.ContainsIgnoreCase(NotAfterPrefix)),
                var path when path.Equals(SignToolPath, StringComparison.OrdinalIgnoreCase) =>
                    result.OutputStandardLines.LastOrDefault(line => line.ContainsIgnoreCase(ExpiresPrefix)),
                _ => null
            };

            // If an expiration line is found, extract the date
            DateTime? expirationDate = expirationDateLine is not null
                ? ExtractExpirationDate(expirationDateLine)
                : null;

            if (expirationDate.HasValue)
            {
                return expirationDate;
            }
        }

        Log.Info("Failed to parse expiration date from invoking external tools.",
        [
            new KVP("Console output", string.Join(" ", result.AllStandardOutputLines)),
        new KVP("Return Code", ErrorCodes.ReadExpirationDateError.ToString())
        ]);
        return null;
    }

    /// <summary>
    /// Extracts expiration date from stdout nuget, cosesigntool and signtool
    /// </summary>
    /// <param name="line">Input to be parsed to extract expiration date for nuget, sbom, microsoftcorporation, windowssystemcomponent scenarios.</param>
    /// <returns>expiration date or null if line can't be parsed.</returns>
    internal DateTime? ExtractExpirationDate(string line)
    {
        // Check if the line contains the format "Valid from ... to ..." (NuGet)
        if (line.ContainsIgnoreCase(ValidFromPrefix) && line.ContainsIgnoreCase(To))
        {
            string fromDateSubstring = ExtractDateSubstring(line, ValidFromPrefix, To);
            string toDateSubstring = ExtractDateSubstring(line, To);

            if (DateTime.TryParse(fromDateSubstring, out DateTime fromDate) &&
                DateTime.TryParse(toDateSubstring, out DateTime toDate))
            {
                return toDate;
            }
        }
        // Check if the line contains the format "Not After:" (CoseSign)
        else if (line.ContainsIgnoreCase(NotAfterPrefix))
        {
            string expirationDateString = ExtractDateSubstring(line, NotAfterPrefix);

            if (DateTime.TryParse(expirationDateString, out DateTime expirationDate))
            {
                return expirationDate;
            }
        }
        // For signtool which contains "Expires:"
        else if (line.ContainsIgnoreCase(ExpiresPrefix))
        {
            string expirationDateString = ExtractDateSubstring(line, ExpiresPrefix);

            if (DateTime.TryParseExact(expirationDateString, "ddd MMM dd HH:mm:ss yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime expirationDate))
            {
                return expirationDate;
            }
        }

        Log.InfoTelemetry("Failed to parse expiration date.",
        [
            new KVP("Input", line),
            new KVP("Return Code", ErrorCodes.ReadExpirationDateError.ToString())
        ]);
        return null;
    }

    // Helper method to extract the date substring
    private string ExtractDateSubstring(string line, string startMarker, string endMarker = null)
    {
        int startIndex = line.IndexOf(startMarker) + startMarker.Length;
        int endIndex = endMarker != null ? line.IndexOf(endMarker) : line.Length;
        return line.Substring(startIndex, endIndex - startIndex).Trim();
    }

    /// <summary>
    ///  Filter scenarios on signing type.
    /// </summary>
    /// <param name="scenarios">An array of available scenarios</param>
    /// <param name="signingType">Current signing type</param>
    /// <returns>An array of scenarios</returns>
    internal Scenario[] FilterScenarios(Scenario[] scenarios, SigningType signingType)
    {
        return scenarios
            .Where(s => !DisabledScenarios.ContainsIgnoreCase(s.Name))
            .Where(s => !SkippedScenarios.ContainsIgnoreCase(s.Name))
            .Where(s => signingType is not SigningType.FlightSignAlways || !FlightSkippedScenarios.Contains(s.Name))
            .ToArray();
    }

    private ProcessHelperResult InvokeToolWithRetry(string toolPath, string arguments)
    {
        int attempt = 1;
        const int maxRetryAttempts = 3;
        TimeSpan processTimeout = TimeSpan.FromMinutes(5);
        ProcessHelperResult result;
        ProcessHelper processHelper = new();

        do
        {
            // Retry if the process was killed due to hang or any unknown failure.
            result = processHelper.Execute(processTimeout, toolPath, arguments);
        } while (result.Succeeded is false && result.ReturnCode == ExitCode_UnknownFailure && ++attempt <= maxRetryAttempts);

        return result;
    }
}