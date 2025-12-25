// <copyright file="AuthenticodeSigner.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

// Ignore Spelling: Authenticode authen scen Metadata

namespace ES.Build.Signing.Library;

using System;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;
using ES.Build.Signing.CatalogHelper;
using ES.Build.Signing.CatalogHelper.DataModels;
using ES.Build.Signing.Data;
using ES.Build.Signing.Data.DataModels;
using ES.Build.Signing.Library.Commands;

/// <summary>
/// The class responsible for performing the authenticode signing operations.
/// </summary>
public sealed class AuthenticodeSigner(
    IAllowListVerifier allowList,
    ISignInfoFactory infoFactory,
    IAuthenticodeReleaseSign authenRelease,
    IAuthenticodeTestSign authenTest,
    IAuthenticodeFlightSign authenFlight,
    IScenarioFilterProvider scenFilter,
    IDeferredSign deferred)
{
    private IAllowListVerifier AllowListVerifier { get; } = allowList;
    private ISignInfoFactory SignInfoFactory { get; } = infoFactory;
    private IAuthenticodeReleaseSign AuthenticodeReleaseSign { get; } = authenRelease;
    private IAuthenticodeTestSign AuthenticodeTestSign { get; } = authenTest;
    private IAuthenticodeFlightSign AuthenticodeFlightSign { get; } = authenFlight;
    private IScenarioFilterProvider ScenarioFilterProvider { get; } = scenFilter;
    private IDeferredSign DeferredSign { get; } = deferred;

    /// <summary>
    /// Signs the specified files with the details in the scenario.
    /// </summary>
    /// <param name="signingType">The type of signing to perform.</param>
    /// <param name="scenarioHandle">The scenario handle.</param>
    /// <param name="files">The files to sign.</param>
    /// <returns>True if the files were successfully signed, false otherwise.</returns>
    public bool Sign(SigningType signingType, ScenarioHandle scenarioHandle, List<FileMetadata> files)
    {
        ArgumentNullException.ThrowIfNull(scenarioHandle);

        return scenarioHandle.SigningType != signingType
            ? throw new ArgumentException("signingType and scenarioHandle.SigningType must match")
            : Sign(scenarioHandle, files);
    }

    /// <summary>
    /// Signs the specified files with the details in the scenario.
    /// </summary>
    /// <param name="scenarioHandle">The scenario handle.</param>
    /// <param name="fileMetadataList">The files to sign.</param>
    /// <returns>True if the files were successfully signed, false otherwise.</returns>
    public bool Sign([NotNull] ScenarioHandle scenarioHandle, List<FileMetadata> fileMetadataList)
    {
        ArgumentNullException.ThrowIfNull(scenarioHandle);
        ArgumentNullException.ThrowIfNull(scenarioHandle.Scenario);
        ArgumentNullException.ThrowIfNull(scenarioHandle.Scenario.Name);
        ArgumentNullException.ThrowIfNull(fileMetadataList);

        List<string> files = fileMetadataList.Select(file => file.FileName).ToList();

        if (files.Count == 0)
        {
            Log.Error(ErrorCodes.AuthenticodeSignError, "No files to sign.");
            return false;
        }

        SigningResult signSuccessful = SigningResult.Unknown;
        List<SignInfo> signInfos = [];

        try
        {
            // To ensure EO conformance, we should not allow sbom to be a disabled scenario.
            var scenarioName = scenarioHandle.Scenario?.Name?.ToLower();
            if (scenarioName != "sbom" &&
               Variables.DisabledScenarios is not null &&
               Variables.DisabledScenarios.Contains(scenarioName, 
               StringComparer.OrdinalIgnoreCase))
            {
                scenarioHandle.SigningType = SigningType.NoSigning;
            }

            if (Variables.SigningPolicyFilterSigning!.EqualsIgnoreCase("all") && FilterSigning(scenarioHandle))
            {
                signSuccessful = SigningResult.Success;
                return true;
            }

            List<string> nonExistantFiles = files.Where(file => !RetryFileHelper.FileExists(file)).ToList();
            if (nonExistantFiles.Count != 0)
            {
                Log.Error(ErrorCodes.FileAccessError, $"Unable to find or access the following files: {Environment.NewLine + string.Join(Environment.NewLine, nonExistantFiles)}");
                return false;
            }

            // Signing gets file lists with duplicate entries. Duplicate entries would cause
            // file in use exceptions in parallel operations. Remove the duplicates and log
            // the existence of the duplicates to allow later cleanup of the producers.
            List<string> distinctFiles = files.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            if (distinctFiles.Count != files.Count)
            {
                Log.Info("AuthenticodeSigner::Sign files list contains duplicates");
                List<string> orderedFiles = [.. files.OrderBy(file => file)];

                for (int index = 0; index < orderedFiles.Count - 1; index++)
                {
                    if (string.Equals(
                            orderedFiles[index],
                            orderedFiles[index + 1],
                            StringComparison.OrdinalIgnoreCase))
                    {
                        // Use TraceInfomation as TraceWarning would be a build break.
                        Log.Info($"File '{orderedFiles[index]}' and '{orderedFiles[index + 1]}' seen as duplicates");
                    }
                }

                files = distinctFiles;
                fileMetadataList = fileMetadataList.GroupBy(x => x.FileName, StringComparer.OrdinalIgnoreCase).Select(g => g.First()).ToList();
            }

            Log.Info($"Beginning authenticode signing process for {scenarioHandle.SigningType}");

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
            foreach (FileMetadata fileMetadata in fileMetadataList)
            {
                signInfos.Add(
                    SignInfoFactory.CreateSignInfo(
                        fileMetadata,
                        scenarioHandle.BinaryId,
                        null,
                        scenarioHandle.Scenario?.Name ?? string.Empty,
                        scenarioHandle.SigningType
                        ));
            }

            // Second do test signing if applicable and Skip test signing if we were specifically asked to

            //flag to check if test signing is called via signtool, if so esrp test signing logic should not be called
            bool isTestSigntoolCalled = scenarioHandle.SigningType == SigningType.TestSignOnly && scenarioHandle.SkipTest;

            if (signSuccessful != SigningResult.Failure && scenarioHandle.SigningType == SigningType.TestSignOnly &&
                (Variables.SigningEsrpClientTestSignEnabled is false ||
                Random.Shared.Next(100) >= Variables.SigningPrssEsrpClientLoadPercentage) &&
                scenarioHandle.SkipTest == false || AuthenticodeReleaseSign.IsEnvironmentSmartSignConfigured())
            {
                signSuccessful = AuthenticodeTestSign.AuthenticodeSign(
                    scenarioHandle,
                    signInfos)
                    ? SigningResult.Success
                    : SigningResult.Failure;
                isTestSigntoolCalled = true;
            }

            // If deferred signing is enabled, filter the list of binaries based on
            // inclusion/exclusion list and the list of servicing files
            if (signInfos.Count != 0 &&
                signSuccessful != SigningResult.Failure &&
                DeferredSign.IsEnabled() &&
                scenarioHandle.SigningType != SigningType.TestSignOnly)
            {
                signInfos = [.. DeferredSign.FilterSignInfos(signInfos)];

                if (signInfos.Count == 0)
                {
                    Log.Info("Skipping signing as all files met deferred signing filters.");
                }
            }

            // Third do ESRP signing if requested
            if (signInfos.Count != 0 &&
                signSuccessful != SigningResult.Failure &&
                scenarioHandle.SigningType != SigningType.NoSigning && !isTestSigntoolCalled)
            {
                if (string.IsNullOrWhiteSpace(scenarioHandle.PrsId?.Id))
                {
                    signSuccessful = SigningResult.MissingPRSID;
                }
                else if (scenarioHandle.PrsId.Id.EqualsIgnoreCase(GenericConstants.DisabledPrsId)
                    || (long.TryParse(scenarioHandle.PrsId.Id, out long id) && id == 0))
                {
                    // PRS Id is "disabled" or "000". Skip ESRP signing. "signSuccessful" state is not changed as this is not a failure.
                    Log.Info("Skipping ESRP signing per signing policy",
                        [
                            new ("SigningPolicyFile", Variables.SigningPolicyFile),
                            new ("SigningType", scenarioHandle.SigningType.ToString()),
                            new ("Scenario.Name", scenarioHandle.Scenario?.Name),
                            new ("Scenario.EkuType", scenarioHandle.Scenario?.EkuType),
                            new ("Scenario.Algorithm", scenarioHandle.Scenario?.Algorithm?.ToString()),
                            new ("Scenario.Hash", scenarioHandle.Scenario?.Hash?.ToString())
                        ]);
                }
                else
                {
                    switch (scenarioHandle.SigningType)
                    {
                        case SigningType.FlightSignAlways:
                        case SigningType.TestSignOnly:
                            signSuccessful = AuthenticodeFlightSign.AuthenticodeDigestSign(
                                scenarioHandle,
                                signInfos)
                                ? SigningResult.Success
                                : SigningResult.Failure;
                            break;

                        case SigningType.ReleaseSignAlways:
                            signSuccessful = FilterSigning(scenarioHandle)
                                ? SigningResult.Success
                                : AuthenticodeReleaseSign.AuthenticodeSign(scenarioHandle, signInfos)
                                    ? SigningResult.Success
                                    : SigningResult.Failure;
                            break;

                        default:
                            Log.Error(ErrorCodes.AuthenticodeSignError, $"Authenticode signing does not support SigningType '{scenarioHandle.SigningType}'");
                            signSuccessful = SigningResult.Failure;
                            break;
                    }
                }
            }

            // Final status of signing
            if (signSuccessful == SigningResult.Success)
            {
                SignInfoFactory.WriteUniqueSignInfos(signInfos);

                WriteCatalogParseInfo(signInfos);

                // Remove signing type check when it is enabled and validated in BuildXL
                if (scenarioHandle.SigningType is not SigningType.ReleaseSignAlways &&
                    scenarioHandle.SigningType is not SigningType.NoSigning &&
                    Variables.CacheEnabled is true &&
                    scenarioName is not null)
                {
                    CheckExpirationDateAndInvalidateCache(scenarioHandle, fileMetadataList);
                }
            }

            return signSuccessful is not SigningResult.Failure and
                   not SigningResult.MissingPRSID;
        }
        catch (Exception e)
        {
            Log.Exception(ErrorCodes.UnhandledException, e, $"Failing authenticode signing with unhandled exception.");
            signSuccessful = SigningResult.Failure;
            throw;
        }
        finally
        {
            switch (signSuccessful)
            {
                case SigningResult.Success:
                    break;

                case SigningResult.Failure:
                    Log.Error(ErrorCodes.AuthenticodeSignError, "Signing process failed.");
                    break;

                case SigningResult.AllowListOk:
                    Log.Info("Process did not sign based on configuration.");
                    break;

                case SigningResult.MissingPRSID:
                    Log.Error(ErrorCodes.PrsIDError, "Missing PRSID for the given scenario",
                        [
                            new ("SigningPolicyFile", Variables.SigningPolicyFile),
                            new ("SigningType", scenarioHandle.SigningType.ToString()),
                            new ("Scenario.Name", scenarioHandle.Scenario?.Name),
                            new ("Scenario.EkuType", scenarioHandle.Scenario?.EkuType),
                            new ("Scenario.Algorithm", scenarioHandle.Scenario?.Algorithm?.ToString()),
                            new ("Scenario.Hash", scenarioHandle.Scenario?.Hash?.ToString())
                        ]);
                    break;

                default:
                    Log.Error(ErrorCodes.AuthenticodeSignError, "Internal error.");
                    break;
            }
        }
    }

    public bool FilterSigning(ScenarioHandle scenarioHandle)
    {
        // If we are filtering scenarios that is a fast path out
        List<Scenario> filterScenarios = scenarioHandle.Architecture is not null
            ? ScenarioFilterProvider.GetScenarios(scenarioHandle.Architecture)?.ToList() ?? []
            : [];

        if (filterScenarios.Count != 0 && !(scenarioHandle.Scenario is not null && filterScenarios.Contains(scenarioHandle.Scenario)))
        {
            Log.Info($"Skipping signing as scenario {scenarioHandle.Scenario?.Name} did not match the scenario filter.");
            return true;
        }
        if (string.Equals(scenarioHandle.Architecture, "any", StringComparison.OrdinalIgnoreCase) && Variables._BuildArch is not null)
        {
            filterScenarios = ScenarioFilterProvider.GetScenarios(Variables._BuildArch)?.ToList() ?? [];
            if (filterScenarios.Count != 0 && !(scenarioHandle.Scenario is not null && filterScenarios.Contains(scenarioHandle.Scenario)))
            {
                Log.Info($"Skipping signing as scenario {scenarioHandle.Scenario?.Name} did not match the scenario filter.");
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// Check signed file expiration date against cache expiration date and read invalidate cache file
    /// </summary>
    /// <param name="scenarioHandle">Scenario handle.</param>
    /// <param name="fileMetadataList">List of FileMetadata.</param>

    internal void CheckExpirationDateAndInvalidateCache(ScenarioHandle scenarioHandle, IEnumerable<FileMetadata> fileMetadataList)
    {
        if (Variables.ExpirationDateFolderPath is null && RetryFileHelper.DirectoryExists(Variables.ExpirationDateFolderPath) is false)
        {
            return;
        }

        string scenarioName = scenarioHandle.Scenario.Name;
        WriteExpirationDateCommand command = new();

        bool invalidateCache = true;
        foreach (FileMetadata fileMetadata in fileMetadataList)
        {
            string signedFile = fileMetadata.FileName;

            try
            {
                DateTime? signedFileExpirationDate = command.GetExpirationDate(scenarioName, signedFile);
                if (signedFileExpirationDate.HasValue)
                {
                    string cachedFilePath = Path.Combine(Variables.ExpirationDateFolderPath, scenarioHandle.SigningType.ToString(), scenarioName);
                    DateTime cachedExpirationDate = GetCachedExpirationDate(scenarioName, cachedFilePath);

                    if (cachedExpirationDate == DateTime.MinValue)
                    {
                        // If the expiration date is not found in the cache, invalidate cache.
                        Log.Info("Invalidating cache, no cache file",
                        [
                            new KVP(nameof(scenarioName), scenarioName),
                            new KVP(nameof(cachedFilePath), cachedFilePath),
                        ]);
                        break;
                    }
                    else if (cachedExpirationDate > signedFileExpirationDate)
                    {
                        // If the expiration date in the cache is greater than the expiration date of the signed file, invalidate the cache.
                        Log.Info("Invalidating cache, cache expiration date is greater than signed file expiration date",
                        [
                            new KVP(nameof(scenarioName), scenarioName),
                            new KVP(nameof(cachedFilePath), cachedFilePath),
                            new KVP(nameof(signedFile), signedFile),
                            new KVP("Cached Expiration Date", cachedExpirationDate.ToString()),
                            new KVP("Signed File Expiration Date", signedFileExpirationDate.ToString()),
                        ]);
                    }
                    else
                    {
                        invalidateCache = false;
                        break;
                    }
                }
                else
                {
                    Log.Info("Invalidating cache, expiration date not found in the signed file",
                    [
                        new KVP(nameof(scenarioName), scenarioName),
                        new KVP(nameof(signedFile), signedFile),
                    ]);
                }
            }
            catch (Exception ex)
            {
                Log.Warning(ex.Message,
                [
                    new KVP(nameof(scenarioName), scenarioName),
                    new KVP(nameof(signedFile), signedFile),
                    new KVP("Error Code",  ErrorCodes.ReadExpirationDateError.ToString()),
                ]);
            }
            if(invalidateCache)
            {
                ReadInvalidateCache();
            }
        }
    }

    /// <summary>
    /// Parse expiration date from cache path
    /// </summary>
    /// <param name="scenarioName">Scenario name.</param>
    /// <param name="filePath">Path to the file containing expiration date</param>
    /// <returns></returns>
    /// <exception cref="FormatException"></exception>
    private static DateTime GetCachedExpirationDate(string scenarioName, string filePath)
    {
        try
        {
            string cacheContent = RetryFileHelper.ReadAllText(filePath);
            return DateTime.TryParse(cacheContent, out DateTime cachedExpirationDate)
                ? cachedExpirationDate
                : throw new FormatException("Failed to parse cached expiration date.");
        }
        catch (Exception ex)
        {
            Log.Info(ex.Message,
            [
                new KVP(nameof(scenarioName), scenarioName),
                new KVP(nameof(filePath), filePath),
                new KVP("Error Code",  ErrorCodes.ReadExpirationDateError.ToString()),
            ]);
            return DateTime.MinValue;
        }
    }

    /// <summary>
    /// Read invalidate cache file when expiration date in the cache is
    /// greater than the expiration date of the signed file.
    /// </summary>
    private void ReadInvalidateCache()
    {
        try
        {
            if (Variables.InvalidateCacheFilePath is not null && File.Exists(Variables.InvalidateCacheFilePath) is true)
            {
                RetryFileHelper.ReadAllText(Variables.InvalidateCacheFilePath);
                Log.Info("Reading invalidate cache file",
                [
                    new KVP(nameof(Variables.InvalidateCacheFilePath), Variables.InvalidateCacheFilePath),
                ]);
            }
        }
        catch (Exception ex)
        {
            Log.Warning(ex.Message,
            [
                new KVP(nameof(Variables.InvalidateCacheFilePath), Variables.InvalidateCacheFilePath),
                new KVP("Error Code", ErrorCodes.ReadInvalidateCacheError.ToString()),
            ]);
        }
    }

    private static void WriteCatalogParseInfo(List<SignInfo> signInfos)
    {
        if (Variables.EnableCatScan)
        {
            JsonSerializerOptions options = new()
            {
                DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault
            };

            string csiPkgsRoot = Path.Combine(Variables._NTTREE!, "csi", "pkgs");
            string makeDir = Variables.MakeDir ?? string.Empty;
            string parseInfoDir = Path.Combine(Variables._NTTREE!, Variables.SignInfoRelativePublishPath!, "catalogparseinfo");
            Directory.CreateDirectory(parseInfoDir);
            foreach (SignInfo signInfo in signInfos)
            {
                bool isCatalogFile = CatalogParser.IsCatalogFile(signInfo.FileName);
                if (isCatalogFile)
                {
                    ParseInfo parseInfo = CreateCatalogParseInfo(signInfo.FileName, csiPkgsRoot);
                    var jsonObject = new
                    {
                        MakeDir = makeDir,
                        parseInfo
                    };
                    string parsedJsonString = JsonSerializer.Serialize(jsonObject, options);
                    string filePathHash = Utilities.ComputeSha256HashHex(signInfo.FileName).Substring(0, 7);
                    string makeDirPathHash = Utilities.ComputeSha256HashHex(makeDir).Substring(0, 7);
                    string jsonFilename = $"{makeDirPathHash}-{filePathHash}-{Path.GetFileName(signInfo.FileName)}.json".ToLowerInvariant();
                    File.WriteAllText(Path.Combine(parseInfoDir, jsonFilename), parsedJsonString);
                }
            }
        }
    }

    private static ParseInfo CreateCatalogParseInfo(string catalogFilePath, string csiPkgsRoot)
    {
        ParseInfo parseInfo = CatalogParser.Parse(catalogFilePath);
        foreach (CatalogMemberInfo member in parseInfo.CatalogMembers)
        {
            foreach (CatalogAttributeInfo attribute in member.Attributes)
            {
                if (attribute.ReferenceTag.EqualsIgnoreCase("Hint"))
                {
                    string fileRelativePath = attribute.Value;
                    string fullFilePath = Path.Combine(csiPkgsRoot, fileRelativePath);
                    if (File.Exists(fullFilePath))
                    {
                        attribute.AdditionalData["File"] = fullFilePath;
                        (attribute.AdditionalData["RootCertsData"], string? fileCertExtractError) = GetRootCertificatesData(fullFilePath);
                        if (string.IsNullOrWhiteSpace(fileCertExtractError) is false)
                        {
                            attribute.AdditionalData["CertExtractError"] = fileCertExtractError;
                        }
                    }
                    else
                    {
                        attribute.AdditionalData["File"] = $"File not found: {fullFilePath}";
                    }
                }
            }
        }

        (parseInfo.AdditionalData["RootCertsData"], string? catCertExtractError) = GetRootCertificatesData(parseInfo.InputFile);
        if (string.IsNullOrWhiteSpace(catCertExtractError) is false)
        {
            parseInfo.Errors.Add(catCertExtractError);
        }

        return parseInfo;
    }

    private static (List<SignCertInstaller.Library.Types.CertData>, string? certExtractError) GetRootCertificatesData(string file)
    {
        List<SignCertInstaller.Library.Types.CertData> rootCerts = [];
        X509Certificate2? cert;

        try
        {
            // X509CertificateLoader does not support loading cert from signed file https://github.com/dotnet/runtime/discussions/108740
            // Suppress warning until we have a better way to do this.
#pragma warning disable SYSLIB0057
            cert = new(file);
#pragma warning restore SYSLIB0057
        }
        catch (CryptographicException ex)
        {
            return (rootCerts, $"Failed to read certificate: {ex}");
        }

        string? certExtractError = null;
        try
        {
            using X509Chain ch = new();
            ch.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;
            if (ch.Build(cert) && ch.ChainElements.Count > 0)
            {
                X509Certificate2 root = ch.ChainElements[ch.ChainElements.Count - 1].Certificate;
                SignCertInstaller.Library.Types.CertData certData = new()
                {
                    Subject = root.Subject,
                    Issuer = root.Issuer,
                    Thumbprint = root.Thumbprint,
                    SerialNumber = root.SerialNumber
                };

                rootCerts.Add(certData);
            }
            else
            {
                certExtractError = $"Failed to build certificate chain for {cert}.";
            }
        }
        catch (Exception ex)
        {
            certExtractError = $"Failed to build certificate chain for {cert}: {ex}.";
        }

        cert?.Dispose();

        return (rootCerts, certExtractError);
    }
}