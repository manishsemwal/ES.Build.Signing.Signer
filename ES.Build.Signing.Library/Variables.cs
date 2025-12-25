// <copyright file="Variables.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

// Ignore Spelling: Vsix Urt Eku Esrp Exe Cose Prs Datt BAK NTTREE Razzle SDXROOT Prss Auth Json Workflow Signinfo

namespace ES.Build.Signing.Library;

using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using ES.Build.Signing.Extensions;
using ES.Build.Signing.Utilities;

/// <summary>
/// Class used to store, access and set all variables needed to execute signer scenarios.
/// This class provides single access to common environment variables and variables loaded from vars file so we can easily
/// track what code references are accessing those variables and do quick replaces if needed while sharing common Get and Set code for extending this functionality.
/// Signer uses the vars file for nearly all input so we can snapshot the state and have deterministic behavior between runtime, debugging, and unit testing.
/// </summary>
public static class Variables
{
    /// <summary>
    /// Holds static data of options and their corresponding value.
    /// </summary>
    private static readonly ConcurrentDictionary<string, object?> VariableCollection = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Gets or sets _BuildArch environment variable.
    /// </summary>
#pragma warning disable IDE1006 // Naming Styles

    public static string? _BuildArch
#pragma warning restore IDE1006 // Naming Styles
    {
        get => GetVariable<string>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets _BuildBranch environment variable.
    /// Expected behavior:
    /// On IC machines, this will be set to GitEnlistment
    /// On Official Builds, it will be set to the building branch.
    /// </summary>
#pragma warning disable IDE1006 // Naming Styles

    public static string? _BuildBranch
#pragma warning restore IDE1006 // Naming Styles
    {
        get => GetVariable<string>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets _BuildType environment variable.
    /// </summary>
#pragma warning disable IDE1006 // Naming Styles

    public static string? _BuildType
#pragma warning restore IDE1006 // Naming Styles
    {
        get => GetVariable<string>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets bin directory environment variable.
    /// </summary>
    /// <example>_NTTREE</example>
#pragma warning disable IDE1006 // Naming Styles

    public static string? _NTTREE
#pragma warning restore IDE1006 // Naming Styles
    {
        get => GetVariable<string>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets _NTTREE_BAK environment variable.
    /// </summary>
#pragma warning disable IDE1006 // Naming Styles

    public static string? _NTTREE_BAK
#pragma warning restore IDE1006 // Naming Styles
    {
        get => GetVariable<string>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets the branch name by enumerating various variables until it finds a best match
    /// We have to support build machines and IC machines and this value is important for telemetry.
    /// Remove the prefix official/ and ignore GitEnlistment value
    /// </summary>
    public static string? Branch => new[]
    {
        BuildOfficialBranch,
        _BuildBranch,
        WBABranch,
    }
    .Where(branch => !string.IsNullOrWhiteSpace(branch) && branch != "GitEnlistment")
    .Select(branch => branch!.StartsWith("official/") ? branch["official/".Length..] : branch)
    .FirstOrDefault() ?? LogConstants.Unknown;

    /// <summary>
    /// Gets or sets the property with value of environment variable _BUILDALT.
    /// </summary>
    public static string? BuildAlt
    {
        get => GetVariable<string>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets BUILDINGINDATT environment variable.
    /// </summary>
    public static string? BuildingInDatt
    {
        get => GetVariable<string>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets _BuildOfficialBranch environment variable.
    /// </summary>
    public static string? BuildOfficialBranch
    {
        get => GetVariable<string>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets BUILD_SIGNED_WITH_PRS_FLIGHT_CERT environment variable.
    /// Determines whether the build is configured to perform flight signing.
    /// </summary>
    public static string? BuildSignedWithPrsFlightCert
    {
        get => GetVariable<string>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets path to cache config file.
    /// </summary>
    public static string? CacheConfigPath
    {
        get => GetVariable<string>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets path to cache folder.
    /// </summary>
    public static string? CacheFolderPath
    {
        get => GetVariable<string>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets property corresponding to signing build config "signing.tarvalon.cache.enabled".
    /// Value: "true" or "false"
    /// </summary>
    public static bool CacheEnabled
    {
        get => GetVariable<bool>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets path to sample files folder for cache within the ways vpack.
    /// </summary>
    public static string? CacheSampleFilesPath
    {
        get => GetVariable<string>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets certificate info folder path.
    /// </summary>
    public static string? CertificateInfoFolderPath
    {
        get => GetVariable<string>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets path to cmd.exe
    /// </summary>
    public static string? CmdExePath
    {
        get => GetVariable<string>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets CoseSign exe path.
    /// </summary>
    public static string? CoseSignExePath
    {
        get => GetVariable<string>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets value representing the path where CoseSign files are deployed.
    /// </summary>
    public static string? CoseSignToolDir
    {
        get => GetVariable<string>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets default certificate root.
    /// </summary>
    public static string? DefaultCertificateRoot
    {
        get => GetVariable<string>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Determines whether caching should be disabled/enabled for telemetry operations.
    /// When set to true, delay logging is disabled and all events are sent to telemetry.
    /// When set to false, delay logging is enabled, all events except Summary and Failed are cached and flushed only in case of an error.
    /// Summary and Failed events are always logged.
    /// </summary>
    public static bool DisableApplicationInsightsDelayedLogging
    {
        get => GetVariable<bool>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets config to disable signing scenarios.
    /// </summary>
    public static string[]? DisabledScenarios
    {
        get => GetVariable<string[]>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets EKU Values file path.
    /// </summary>
    public static string? EkuValuesFilePath
    {
        get => GetVariable<string>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets flag to enable catalog file scan.
    /// </summary>
    public static bool EnableCatScan
    {
        get => GetVariable<bool>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets ESRPClient exe path.
    /// </summary>
    public static string? EsrpClientPath
    {
        get => GetVariable<string>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets path to ESRPClient auth certs directory in TheWays package.
    /// </summary>
    public static string? EsrpClientAuthCertsDir
    {
        get => GetVariable<string>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets ESRPClient configuration file path.
    /// </summary>
    public static string? EsrpClientConfigurationFile
    {
        get => GetVariable<string>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets ESRPClient scan configuration file path.
    /// </summary>
    public static string? EsrpClientScanConfigurationFile
    {
        get => GetVariable<string>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets ESRPClient scan policy file path.
    /// </summary>
    public static string? EsrpClientScanPolicyFile
    {
        get => GetVariable<string>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets scanning build config setting
    /// </summary>
    public static string? ScanningEsrpClientAuthJson
    {
        get => GetVariable<string>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets EsrpScanningEnabled flag.
    /// </summary>
    public static bool EsrpScanningEnabled
    {
        get => GetVariable<bool>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets EsrpScanningBlockEnabled flag.
    /// </summary>
    public static bool EsrpScanningBlockEnabled
    {
        get => GetVariable<bool>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets ScanWaitInitialSeconds.
    /// </summary>
    public static int ScanWaitInitialSeconds
    {
        get => GetVariable<int>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets ScanWaitSeconds.
    /// </summary>
    public static int ScanWaitSeconds
    {
        get => GetVariable<int>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets ESRPClient policy file path.
    /// </summary>
    public static string? EsrpClientPolicyFile
    {
        get => GetVariable<string>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets ESRPClient policy file path, overrides TEST only.
    /// </summary>
    public static string? EsrpClientPolicyFileTest
    {
        get => GetVariable<string>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets ESRPClient policy file path, overrides FLIGHT only.
    /// </summary>
    public static string? EsrpClientPolicyFileFlight
    {
        get => GetVariable<string>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets ESRPClient policy file path, overrides PRODUCTION only.
    /// </summary>
    public static string? EsrpClientPolicyFileProduction
    {
        get => GetVariable<string>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets ESRPClient default config folder path.
    /// </summary>
    public static string? EsrpDefaultConfig
    {
        get => GetVariable<string>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets directory path to capture ESRPClient failures.
    /// </summary>
    public static string? EsrpFailedLogPath
    {
        get => GetVariable<string>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets directory path to capture ESRPClient performance logs.
    /// </summary>
    public static string? EsrpPerformanceLogPath
    {
        get => GetVariable<string>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets path to expiration date folder.
    /// </summary>
    public static string? ExpirationDateFolderPath
    {
        get => GetVariable<string>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets the feature flags
    /// </summary>
    public static FeatureFlag? FeatureFlag
    {
        get => GetVariable<FeatureFlag>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets the file allow list paths
    /// These xml files will contain FileAllowList elements used for signing filtering
    /// </summary>
    public static string[]? FileAllowListPaths
    {
        get => GetVariable<string[]>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets path to handle.exe
    /// </summary>
    public static string? HandleExePath
    {
        get => GetVariable<string>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets switch to enable indirect cose signing.
    /// </summary>
    public static bool IndirectCoseSigning
    {
        get => GetVariable<bool>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets switch to enable indirect cose signing to use the new CoseHashEnvelope format.
    /// </summary>
    public static bool IndirectCoseSigningHashEnvelopeFormat
    {
        get => GetVariable<bool>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets collection of instrumentation prefixes.
    /// </summary>
    public static string[]? InstrumentationPrefixes
    {
        get => GetVariable<string[]>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets path to invalidate cache file.
    /// </summary>
    public static string? InvalidateCacheFilePath
    {
        get => GetVariable<string>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets flag to determine if we are running in an unit-test environment.
    /// </summary>
    public static bool IsTest { get; set; }

    /// <summary>
    /// Gets or sets collection of paths for searching key file.
    /// </summary>
    public static string[]? KeyFileSearchPaths
    {
        get => GetVariable<string[]>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets the last update token directory
    /// </summary>
    public static string? LastUpdateTokenDirectory
    {
        get => GetVariable<string>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets whether to log verbose info to STDOUT.
    /// </summary>
    public static bool LogVerboseInfoToStdOut
    {
        get => GetVariable<bool>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets path to machine specific signing tool data.
    /// <example>d:\os\tools\.machinedata\amd64fre\signing</example>
    /// </summary>
    public static string? MachineDataSigning
    {
        get => GetVariable<string>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets MAKEDIR variable.
    /// </summary>
    public static string? MakeDir
    {
        get => GetVariable<string>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets MAKEDIR_RELATIVE_TO_BASEDIR variable.
    /// </summary>
    public static string? MakeDirRelativeToBaseDir
    {
        get => GetVariable<string>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets _MS_ENGSYS_ACTIVITY_ID environment variable.
    /// </summary>
    public static string? MSEngSysActivityId
    {
        get => GetVariable<string>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets Nuget exe path.
    /// </summary>
    public static string? NuGetExePath
    {
        get => GetVariable<string>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets obj root path.
    /// </summary>
    /// <example>d:\os\obj\x86fre</example>
    public static string? OBJECT_ROOT
    {
        get => GetVariable<string>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets OFFICIAL_BUILD_MACHINE environment variable.
    /// </summary>
    public static string? OfficialBuildMachine
    {
        get => GetVariable<string>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets variable representing OSBuildBranchConfig environment variable.
    /// </summary>
    public static string? OSBuildBranchConfig
    {
        get => GetVariable<string>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets OSBUILDTOOLSROOT environment variable.
    /// Represents path tools installed in OS repo.
    /// <example>d:\os\tools</example>
    /// </summary>
    public static string? OSBuildToolsRoot
    {
        get => GetVariable<string>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets the output directory variable.
    /// <example>d:\os\obj\x86fre\mergedcomponents\signingtest\objfre\i386</example>
    /// </summary>
    public static string? OutputDirectory
    {
        get => GetVariable<string>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets the build id representing prime build.
    /// </summary>
    public static string? PrimeBuildId
    {
        get => GetVariable<string>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets _PRS_SIGN environment variable.
    /// </summary>
    public static string? PRSSign
    {
        get => GetVariable<string>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets variable representing Public_Root environment variable.
    /// </summary>
    public static string? PublicRoot
    {
        get => GetVariable<string>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets variable representing RazzleDataPath environment variable.
    /// </summary>
    public static string? RazzleDataPath
    {
        get => GetVariable<string>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets RazzleToolPath environment variable.
    /// Represents path to src tools in OS repo.
    /// </summary>
    public static string? RazzleToolPath
    {
        get => GetVariable<string>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets a comma separated list of file extensions to redirect to ESRP test operations.
    /// </summary>
    /// <example>.dll,.exe</example>
    public static string? RedirectExtensionsToEsrpTestOperations
    {
        get => GetVariable<string>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets the number of retries
    /// for the RetryFileHelper methods
    /// </summary>
    public static int RetryCount
    {
        get => GetVariable<int>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets Retry Delay In Secs
    /// for RetryFileHelper methods
    /// </summary>
    public static int RetryDelayInSecs
    {
        get => GetVariable<int>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets collection of root prefixes.
    /// </summary>
    public static string[]? RootPrefixes
    {
        get => GetVariable<string[]>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets path to file containing scenarios.
    /// </summary>
    public static string? ScenariosFilePath
    {
        get => GetVariable<string>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets collection of cert ids which do not support binary id.
    /// </summary>
    public static string[]? ScenariosNotSupportingBinaryId
    {
        get => GetVariable<string[]>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets SDXROOT environment variable.
    /// <example>d:\os\src</example>
    /// </summary>
    public static string? SDXROOT
    {
        get => GetVariable<string>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets the session Guid used for logging and telemetry.
    /// </summary>
    public static Guid SessionGuid { get; set; } = Guid.NewGuid();

    /// <summary>
    /// Gets or sets path to signed sample files folder.
    /// </summary>
    public static string? SignedSampleFilesPath
    {
        get => GetVariable<string>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets whether to enable adding the file hash to SignInfo log files
    /// </summary>
    public static bool SignInfoHashEnabled
    {
        get => GetVariable<bool>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets collection of SignInfo publish root paths.
    /// </summary>
    public static string[]? SignInfoPublishRoots
    {
        get => GetVariable<string[]>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets path to signinfo folder.
    /// </summary>
    public static string? SignInfoRelativePublishPath
    {
        get => GetVariable<string>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets the name of the client config (from BuildSvc)
    /// </summary>
    public static string? SigningConfigClientName
    {
        get => GetVariable<string>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets property corresponding to signing build config "signing.tarvalon.esrpclient.testsign.enabled".
    /// Value: "true" or "false"
    /// This option determines if ESRP test signing is enabled.
    /// </summary>
    public static bool SigningEsrpClientTestSignEnabled
    {
        get => GetVariable<bool>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets path to ESRP config dir in OS repo.
    /// </summary>
    public static string? SigningEsrpConfigDir
    {
        get => GetVariable<string>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets an array of ESRP COPS files to be read from OS repo instead of from Data library and are maintained in the OS repo.
    /// Ex: 755021502.json, 855021502.json - both are related to DRTM scenario.
    /// </summary>
    public static string[]? SigningEsrpCopsOverrideFiles
    {
        get => GetVariable<string[]>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets the path to a .lst file containing ESRP COPS filenames to be read from OS repo.
    /// </summary>
    public static string? SigningEsrpCopsOverrideListFilePath
    {
        get => GetVariable<string>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets path to directory containing certificate xml files in OS repo.
    /// </summary>
    public static string? SigningFileAllowListDir
    {
        get => GetVariable<string>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets path to SigningFilterOptions file.
    /// </summary>
    public static string? SigningFilterOptionsFilePath
    {
        get => GetVariable<string>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets signing build config setting "signing.policy.file" as an option.
    /// </summary>
    public static string? SigningPolicyFile
    {
        get => GetVariable<string>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets signing build config setting "signing.policy.filtersigning" as an option.
    /// </summary>
    public static string? SigningPolicyFilterSigning
    {
        get => GetVariable<string>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets signing build config setting "signing.policy.name" as an option.
    /// </summary>
    public static string? SigningPolicyName
    {
        get => GetVariable<string>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets signing build config setting "signing.policy.scenariofilter" as an option.
    /// </summary>
    public static string? SigningPolicyScenarioFilter
    {
        get => GetVariable<string>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets signing build config setting "signing.prss.esrpclientauthjson" as an option.
    /// </summary>
    public static string? SigningPrssEsrpClientAuthJson
    {
        get => GetVariable<string>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets signing build config setting "signing.prss.esrpclientauthjson.test" as an option.
    /// </summary>
    public static string? SigningPrssEsrpClientAuthJsonTest
    {
        get => GetVariable<string>();
        set => SetVariable(value);
    }
    /// <summary>
    /// Gets or sets signing build config setting "signing.prss.esrpclientauthjson.flight" as an option.
    /// </summary>
    public static string? SigningPrssEsrpClientAuthJsonFlight
    {
        get => GetVariable<string>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets signing build config setting "signing.prss.esrpclientauthjson.production" as an option.
    /// </summary>
    public static string? SigningPrssEsrpClientAuthJsonProduction
    {
        get => GetVariable<string>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets signing build config setting "signing.prss.esrpclientflightloadpercentage" as an option.
    /// </summary>
    public static int SigningPrssEsrpClientFlightLoadPercentage
    {
        get => GetVariable<int>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets signing build config setting "signing.prss.esrpclientflightsigntimeout" as an option.
    /// Represents the timeout (in seconds) for flight signing when per-level timeouts are enabled.
    /// </summary>
    public static int? SigningPrssEsrpClientFlightSignTimeout
    {
        get => GetVariable<int?>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets signing build config setting "signing.prss.esrpclientloadpercentage" as an option.
    /// </summary>
    public static int SigningPrssEsrpClientLoadPercentage
    {
        get => GetVariable<int>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets signing build config setting "signing.prss.esrpclientmaxattempts" as an option.
    /// </summary>
    public static int SigningPrssEsrpClientMaxAttempts
    {
        get => GetVariable<int>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets signing build config setting "signing.prss.esrpclientperformancetarget" as an option.
    /// </summary>
    public static string? SigningPrssEsrpClientPerformanceTarget
    {
        get => GetVariable<string>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets signing build config setting "signing.prss.esrpclientproductionsigntimeout" as an option.
    /// Represents the timeout (in seconds) for production signing when per-level timeouts are enabled.
    /// </summary>
    public static int? SigningPrssEsrpClientProductionSignTimeout
    {
        get => GetVariable<int?>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets signing build config setting "signing.prss.esrpclienttestsigntimeout" as an option.
    /// Represents the timeout (in seconds) for test signing when per-level timeouts are enabled.
    /// </summary>
    public static int? SigningPrssEsrpClientTestSignTimeout
    {
        get => GetVariable<int?>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets signing build config setting "signing.prss.esrpclientusetimeouts" as an option.
    /// When true, per-level ESRP client timeouts are used instead of the session timeout value.
    /// </summary>
    public static bool SigningPrssEsrpClientUseTimeouts
    {
        get => GetVariable<bool>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets signing build config setting "signing.prss.lazyscan" as an option.
    /// </summary>
    public static string? SigningPrssLazyScan
    {
        get => GetVariable<string>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets signing build config setting "signing.prss.maxretrywaitseconds" as an option.
    /// </summary>
    public static int SigningPrssMaxRetryWaitSeconds
    {
        get => GetVariable<int>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets signing build config setting "signing.prss.minretrywaitseconds" as an option.
    /// </summary>
    public static int SigningPrssMinRetryWaitSeconds
    {
        get => GetVariable<int>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets signing build config setting "signing.smartsign.enabled" as an option.
    /// </summary>
    public static string? SigningSmartSignEnabled
    {
        get => GetVariable<string>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets path to SignTool exe.
    /// </summary>
    public static string? SignToolPath
    {
        get => GetVariable<string>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets path to 32bit sn.exe
    /// </summary>
    public static string? SnToolPath
    {
        get => GetVariable<string>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets path to 64bit sn.exe
    /// </summary>
    public static string? Sn64ToolPath
    {
        get => GetVariable<string>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets whether this instance is for a synthetic source like a test process
    /// </summary>
    public static string? SyntheticSource
    {
        get => GetVariable<string>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets TEMP environment variable.
    /// Path to Temp directory. Constantly changing temporary file area during TimeBuild.
    /// </summary>
    public static string? Temp
    {
        get => GetVariable<string>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets TestCertificates store location.
    /// </summary>
    public static string? TestCertificatesStoreLocation
    {
        get => GetVariable<string>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets TestCertificates store name.
    /// </summary>
    public static string? TestCertificatesStoreName
    {
        get => GetVariable<string>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets value representing the path where TheWays vpack is deployed.
    /// </summary>
    public static string? TheWaysDir
    {
        get => GetVariable<string>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets path to thumbprints folder.
    /// </summary>
    public static string? ThumbprintsFolderPath
    {
        get => GetVariable<string>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets StrongNameCopsId.
    /// </summary>
    public static string? StrongNameCopsId
    {
        get => GetVariable<string>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets path to 32bit urtrun command.
    /// </summary>
    public static string? UrtRunPath
    {
        get => GetVariable<string>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets path to 64bit urtrun command.
    /// </summary>
    public static string? UrtRunPath64
    {
        get => GetVariable<string>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets USERDOMAIN environment variable.
    /// </summary>
    public static string? UserDomain
    {
        get => GetVariable<string>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets USERNAME environment variable.
    /// </summary>
    public static string? UserName
    {
        get => GetVariable<string>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets path to version.xml file.
    /// </summary>
    public static string? VersionsFilePath
    {
        get => GetVariable<string>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets path to vsix sign tool exe.
    /// </summary>
    public static string? VsixSignToolPath
    {
        get => GetVariable<string>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets WBA_BRANCH environment variable.
    /// </summary>
    public static string? WBABranch
    {
        get => GetVariable<string>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets WBA_BUILDBRANCH environment variable.
    /// </summary>
    public static string? WBABuildBranch
    {
        get => GetVariable<string>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets WBA_BUILDGUID environment variable.
    /// </summary>
    public static string? WBABuildGuid
    {
        get => GetVariable<string>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets WBA_BUILDPLATFORMGUID environment variable.
    /// </summary>
    public static string? WBABuildPlatformGuid
    {
        get => GetVariable<string>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets the windows alternate key.
    /// </summary>
    public static string? WindowsAlternateKey
    {
        get => GetVariable<string>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets the Telemetry WorkflowId.
    /// This ID is used to identify all log events during a session in telemetry
    /// </summary>
    public static string? WorkflowId
    {
        get => GetVariable<string>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets WSD_DELAYSIGN environment variable.
    /// Determines if deferred signing is enabled.
    /// </summary>
    public static string? WSDDelaySign
    {
        get => GetVariable<string>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets SigninginfoFileFormat.
    /// Determines the file format of signinfo.
    /// </summary>
    public static string? SigninfoFileFormat
    {
        get => GetVariable<string>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets switch to enable using sign policies defined in the scenario file.
    /// </summary>
    public static bool UseScenarioFileSignPolicies
    {
        get => GetVariable<bool>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Gets or sets the NT_TARGET_VERSION environment variable.
    /// </summary>
    public static string? NtTargetVersion
    {
        get => GetVariable<string>();
        set => SetVariable(value);
    }

    /// <summary>
    /// Clear the option value dictionary.
    /// </summary>
    public static void Clear()
    {
        VariableCollection.Clear();
    }

    /// <summary>
    /// Get environment variable value.
    /// </summary>
    /// <param name="name">Name of the environment variable.</param>
    /// <returns>Value of the environment variable.</returns>
    private static T? GetVariable<T>([CallerMemberName] string name = "")
    {
        return string.IsNullOrWhiteSpace(name)
            ? default
            : VariableCollection.TryGetValue(name, out object? optionValue) ? (T?)optionValue : default;
    }

    /// <summary>
    /// Sets the environment variable value.
    /// </summary>
    /// <param name="value">New value to be set.</param>
    /// <param name="name">Name of the environment variable to be set.</param>
    private static void SetVariable<T>(T? value, [CallerMemberName] string name = "")
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return;
        }

        if (VariableCollection.TryAdd(name, value) is false)
        {
            VariableCollection[name] = value;
        }
    }

    /// <summary>
    /// Expands all string variables in [VariableCollection] with environment variables bracketed by %...% or $(...)
    /// Assigns values from variables in this file and finally performs <see cref="Environment.ExpandEnvironmentVariables(string)"/>
    /// </summary>
    public static void ExpandAllStringVariables()
    {
        if (VariableCollection is null)
        {
            return;
        }

        HashSet<string> expandedVariablesKeyCache = new(StringComparer.OrdinalIgnoreCase);
        foreach (KeyValuePair<string, object?> v in VariableCollection)
        {
            if (expandedVariablesKeyCache.Add(v.Key))
            {
                if (v.Value is string sv)
                {
                    VariableCollection[v.Key] = ExpandVariablesCore(sv, expandedVariablesKeyCache);
                }
                else if (v.Value is string[] sa)
                {
                    for (int i = 0; i < sa.Length; i++)
                    {
                        sa[i] = ExpandVariablesCore(sa[i], expandedVariablesKeyCache);
                    }
                    VariableCollection[v.Key] = sa;
                }
            }
        }
    }

    /// <summary>
    /// Expands a string with environment variables bracketed by %...% or $(...)
    /// Assigns values from variables in this file and finally performs <see cref="Environment.ExpandEnvironmentVariables(string)"/>
    /// </summary>
    /// <param name="variable">The variable to expand</param>
    /// <returns>The resolved path</returns>
    public static string ExpandVariables(string variable)
    {
        return ExpandVariablesCore(variable, []);
    }

    /// <summary>
    /// Recursively expands a string with environment variables bracketed by %...% or $(...)
    /// </summary>
    /// <param name="variable">The variable to expand</param>
    /// <param name="expandedVariablesKeyCache">Optional set containing already expanded variables</param>
    /// <returns>The resolved path</returns>
    private static string ExpandVariablesCore(string variable, HashSet<string> expandedVariablesKeyCache)
    {
        ArgumentNullException.ThrowIfNull(variable);

        // skip empty string
        if (variable.Length == 0)
        {
            return variable;
        }

        // find all %env%, $(var) and replace from internal list
        MatchCollection matches = RegexGenerators.PathEnvMatcher().Matches(variable);
        foreach (Match match in matches)
        {
            string matchStr = match.Groups[0].Value;
            string key =
                matchStr[0] == '%' ? matchStr.Trim('%')
                : matchStr[0] == '$' ? matchStr.Substring(2, matchStr.Length - 3)
                : matchStr;

            if (VariableCollection.TryGetValue(key, out object? replaceObject) && replaceObject is not null)
            {
                if (expandedVariablesKeyCache.Add(key) is false)
                {
                    variable = variable.ReplaceIgnoreCase(matchStr, replaceObject.ToString()!);
                }
                else
                {
                    string expandedIntermediateVariable = ExpandVariablesCore(replaceObject.ToString()!, expandedVariablesKeyCache);
                    VariableCollection[key] = expandedIntermediateVariable;
                    variable = variable.ReplaceIgnoreCase(matchStr, expandedIntermediateVariable);
                }
            }
        }

        return Environment.ExpandEnvironmentVariables(variable);
    }
}