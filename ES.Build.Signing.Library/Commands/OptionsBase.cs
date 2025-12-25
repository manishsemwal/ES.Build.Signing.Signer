// <copyright file="OptionsBase.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

// Ignore Spelling: Urt Eku Esrp Exe Cose Bak Razzle Prss Auth Json Datt Vsix Prs Thumbprints Signinfo Fileformat

namespace ES.Build.Signing.Library;

using System.ComponentModel;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;

/// <summary>
/// Base class for commands. Contains common options required for all commands.
/// </summary>
public abstract class OptionsBase : OptionsParser
{
    private List<string>? UnknownArguments;

    // OptionsParser won't set the properties if marked static, hence disabling the warning.
#pragma warning disable CA1822 // Mark members as static

    /// <summary>
    /// Gets or sets the property with value of environment variable _BUILDALT.
    /// </summary>
    [DefaultValue(null)]
    [Aliases($"{OptionsConstants.OptionAliasPrefix}.BuildAlt")]
    public string? BuildAlt
    {
        get => Variables.BuildAlt;
        set => Variables.BuildAlt = value;
    }

    /// <summary>
    /// Gets or sets _BuildArch environment variable.
    /// </summary>
    [DefaultValue("%_BuildArch%")]
    [Aliases($"{OptionsConstants.OptionAliasPrefix}.BuildArch")]
    public string? BuildArch
    {
        get => Variables._BuildArch;
        set => Variables._BuildArch = value;
    }

    /// <summary>
    /// Gets or sets _BuildBranch environment variable.
    /// Expected behavior:
    /// On IC machines, this will be set to GitEnlistment
    /// On Official Builds, it will be set to the building branch.
    /// </summary>
    [DefaultValue(null)]
    [Aliases($"{OptionsConstants.OptionAliasPrefix}.BuildBranch")]
    public string? BuildBranch
    {
        get => Variables._BuildBranch;
        set => Variables._BuildBranch = value;
    }

    /// <summary>
    /// Gets or sets BUILDINGINDATT environment variable.
    /// </summary>
    [DefaultValue(null)]
    [Aliases($"{OptionsConstants.OptionAliasPrefix}.BuildingInDatt")]
    public string? BuildingInDatt
    {
        get => Variables.BuildingInDatt;
        set => Variables.BuildingInDatt = value;
    }

    /// <summary>
    /// Gets or sets _BuildOfficialBranch environment variable.
    /// </summary>
    [DefaultValue(null)]
    [Aliases($"{OptionsConstants.OptionAliasPrefix}.BuildOfficialBranch")]
    public string? BuildOfficialBranch
    {
        get => Variables.BuildOfficialBranch;
        set => Variables.BuildOfficialBranch = value;
    }

    /// <summary>
    /// Gets or sets BUILD_SIGNED_WITH_PRS_FLIGHT_CERT environment variable.
    /// Determines whether the build is configured to perform flight signing.
    /// </summary>
    [DefaultValue(null)]
    [Aliases($"{OptionsConstants.OptionAliasPrefix}.BuildSignedWithPrsFlightCert")]
    public string? BuildSignedWithPrsFlightCert
    {
        get => Variables.BuildSignedWithPrsFlightCert;
        set => Variables.BuildSignedWithPrsFlightCert = value;
    }

    /// <summary>
    /// Gets or sets _BuildType environment variable.
    /// </summary>
    [DefaultValue("%_BuildType%")]
    [Aliases($"{OptionsConstants.OptionAliasPrefix}.BuildType")]
    public string? BuildType
    {
        get => Variables._BuildType;
        set => Variables._BuildType = value;
    }

    /// <summary>
    /// Gets or sets a value for CacheConfig
    /// </summary>
    [DefaultValue($@"$({nameof(Variables.CacheFolderPath)})\cache.config")]
    [Description($"Path to find config file for cache-enabled signing. Defaults to %OSBuildtoolsRoot%\\.machinedata\\%_BuildArch%%_BuildType%\\signing\\cache\\cache.config")]
    [Aliases($"{OptionsConstants.OptionAliasPrefix}.CacheConfigPath")]
    public string? CacheConfigPath
    {
        get => Variables.CacheConfigPath;
        set => Variables.CacheConfigPath = value;
    }

    /// <summary>
    /// Gets or sets signing build config "signing.tarvalon.cache.enabled" as an option.
    /// Value: "true" or "false"
    /// </summary>
    [DefaultValue(false)]
    [Aliases(OptionsConstants.CacheEnabled)]
    [WriteOptionToResponseFile]
    public bool CacheEnabled
    {
        get => Variables.CacheEnabled;
        set => Variables.CacheEnabled = value;
    }

    /// <summary>
    /// Gets or sets a value for CacheFolderPath.
    /// We will be reading the expiration date from the cache folder to validate.
    /// </summary>
    [DefaultValue($@"$({nameof(Variables.MachineDataSigning)})\cache")]
    [Description($"Path to find sample files for cache-enabled signing. Defaults to %OSBuildtoolsRoot%\\.machinedata\\%_BuildArch%%_BuildType%\\signing\\cache")]
    [Aliases($"{OptionsConstants.OptionAliasPrefix}.CacheFolderPath")]
    [ToolPathOption("SIGNING_CACHEDIR")]
    public string? CacheFolderPath
    {
        get => Variables.CacheFolderPath;
        set => Variables.CacheFolderPath = value;
    }

    /// <summary>
    /// Gets or sets a value for CacheSampleFilesPath.
    /// This is the path to find Sample files within the ways vpack.
    /// </summary>
    [DefaultValue($@"$({nameof(Variables.TheWaysDir)})\external\CacheSampleFiles")]
    [Description($"Path to find Sample files for cache-enabled signing. Defaults to %OSBuildtoolsRoot%\\Ringed\\TheWays\\external\\CacheSampleFiles")]
    [Aliases($"{OptionsConstants.OptionAliasPrefix}.CacheSampleFilesPath")]
    public string? CacheSampleFilesPath
    {
        get => Variables.CacheSampleFilesPath;
        set => Variables.CacheSampleFilesPath = value;
    }

    /// <summary>
    /// Gets or sets the path to a CDF file.
    /// </summary>
    [DefaultValue(null)]
    [Aliases("cdf")]
    [Description("Path to the CDF file associated with a CAT.")]
    public string? CdfFilePath { get; set; }

    /// <summary>
    /// Gets or sets certificate info folder path.
    /// </summary>
    [DefaultValue(ResourceConstants.CertificateInfoFolderPath)]
    [Aliases($"{OptionsConstants.OptionAliasPrefix}.CertificateInfoFolderPath")]
    [Description("Optional: Gets the certificate info folder override, defaults to embedded resource folder")]
    public string? CertificateInfoFolderPath
    {
        get => Variables.CertificateInfoFolderPath;
        set => Variables.CertificateInfoFolderPath = value;
    }

    /// <summary>
    /// Gets or sets path to cmd.exe
    /// </summary>
    [DefaultValue(@"%windir%\system32\cmd.exe")]
    [Aliases($"{OptionsConstants.OptionAliasPrefix}.CmdExePath")]
    [ToolPathOption("CMD_EXE")]
    public string? CmdExePath
    {
        get => Variables.CmdExePath;
        set => Variables.CmdExePath = value;
    }

    /// <summary>
    /// Parsed build configuration data.
    /// </summary>
    [NotAnOption]
    protected BuildConfig? ConfigData { get; private set; }

    /// <summary>
    /// Gets or sets CoseSign exe path.
    /// </summary>
    [DefaultValue($@"$({nameof(Variables.CoseSignToolDir)})\CoseSignTool.exe")]
    [Aliases($"{OptionsConstants.OptionAliasPrefix}.CoseSignExePath")]
    [ToolPathOption("COSESIGNTOOL")]
    public string? CoseSignExePath
    {
        get => Variables.CoseSignExePath;
        set => Variables.CoseSignExePath = value;
    }

    /// <summary>
    /// Gets or sets value representing the path where CoseSign files are deployed.
    /// </summary>
    [DefaultValue($@"$({nameof(Variables.TheWaysDir)})\external\CoseSignTool")]
    [Aliases($"{OptionsConstants.OptionAliasPrefix}.CoseSignToolDir")]
    [ToolPathOption("COSESIGNTOOLDIR")]
    public string? CoseSignToolDir
    {
        get => Variables.CoseSignToolDir;
        set => Variables.CoseSignToolDir = value;
    }

    /// <summary>
    /// Gets or sets default certificate root.
    /// </summary>
    [DefaultValue("product")]
    [Aliases($"{OptionsConstants.OptionAliasPrefix}.DefaultCertificateRoot")]
    public string? DefaultCertificateRoot
    {
        get => Variables.DefaultCertificateRoot;
        set => Variables.DefaultCertificateRoot = value;
    }

    /// <summary>
    /// Determines whether caching should be disabled/enabled for telemetry operations.
    /// When set to true, delay logging is disabled and all events are sent to telemetry.
    /// When set to false, delay logging is enabled, all events except Summary and Failed are cached and flushed only in case of an error.
    /// Summary and Failed events are always logged.
    /// </summary>
    [DefaultValue(false)]
    [Aliases($"{OptionsConstants.OptionAliasPrefix}.DisableApplicationInsightsDelayedLogging")]
    [Description("Determines whether caching should be disabled/enabled for telemetry operations.")]
    public bool DisableApplicationInsightsDelayedLogging
    {
        get => Variables.DisableApplicationInsightsDelayedLogging;
        set => Variables.DisableApplicationInsightsDelayedLogging = value;
    }

    /// <summary>
    /// Gets or sets config to disable signing scenarios.
    /// </summary>
    [DefaultValue(null)]
    [Aliases("signing.policy.disabledscenarios")]
    [SplitOn(",")]
    [Category(OptionsConstants.SummaryEvent)]
    public string[]? DisabledScenarios
    {
        get => Variables.DisabledScenarios;
        set => Variables.DisabledScenarios = value;
    }

    /// <summary>
    /// Gets or sets EKU Values file path.
    /// </summary>
    [DefaultValue(ResourceConstants.EkuValuesFilePath)]
    [Aliases($"{OptionsConstants.OptionAliasPrefix}.EkuValuesFilePath")]
    [Description("Optional: File to lookup EKU value data, defaults to embedded resource Scenarios.EkuValues.xml")]
    public string? EkuValuesFilePath
    {
        get => Variables.EkuValuesFilePath;
        set => Variables.EkuValuesFilePath = value;
    }

    /// <summary>
    /// Gets or sets flag to enable catalog file scan.
    /// </summary>
    [DefaultValue(false)]
    [Aliases($"{OptionsConstants.OptionAliasPrefix}.EnableCatScan")]
    public bool EnableCatScan
    {
        get => Variables.EnableCatScan;
        set => Variables.EnableCatScan = value;
    }

    /// <summary>
    /// Gets or sets ESRPClient exe path.
    /// </summary>
    [DefaultValue($@"$({nameof(Variables.TheWaysDir)})\external\microsoft.esrpclient.x86\esrpclient.exe")]
    [Aliases($"{OptionsConstants.OptionAliasPrefix}.EsrpClientPath")]
    [ToolPathOption("ESRPCLIENT")]
    public string? EsrpClientPath
    {
        get => Variables.EsrpClientPath;
        set => Variables.EsrpClientPath = value;
    }

    /// <summary>
    /// Gets or sets path to ESRPClient auth certs directory in TheWays package.
    /// </summary>
    [DefaultValue($@"$({nameof(Variables.EsrpDefaultConfig)})\authcerts")]
    [Aliases($"{OptionsConstants.OptionAliasPrefix}.EsrpClientAuthCertsDir")]
    public string? EsrpClientAuthCertsDir
    {
        get => Variables.EsrpClientAuthCertsDir;
        set => Variables.EsrpClientAuthCertsDir = value;
    }

    /// <summary>
    /// Gets or sets ESRPClient configuration file path.
    /// </summary>
    [DefaultValue(null)]
    [Aliases($"{OptionsConstants.OptionAliasPrefix}.EsrpClientConfigurationFile")]
    public string? EsrpClientConfigurationFile
    {
        get => Variables.EsrpClientConfigurationFile;
        set => Variables.EsrpClientConfigurationFile = value;
    }

    /// <summary>
    /// Gets or sets ESRPClient scan configuration file path.
    /// </summary>
    [DefaultValue(null)]
    [Aliases($"{OptionsConstants.OptionAliasPrefix}.EsrpClientScanConfigurationFile")]
    public string? EsrpClientScanConfigurationFile
    {
        get => Variables.EsrpClientScanConfigurationFile;
        set => Variables.EsrpClientScanConfigurationFile = value;
    }

    /// <summary>
    /// Gets or sets ESRPClient scan auth file path.
    /// </summary>
    [DefaultValue(null)]
    [Aliases($"{OptionsConstants.OptionAliasPrefix}.ScanningEsrpClientAuthJson")]
    public string? ScanningEsrpClientAuthJson
    {
        get => Variables.ScanningEsrpClientAuthJson;
        set => Variables.ScanningEsrpClientAuthJson = value;
    }

    /// <summary>
    /// Flag to turn on scanning.
    /// </summary>
    [DefaultValue(false)]
    [Aliases($"{OptionsConstants.OptionAliasPrefix}.EsrpScanningEnabled")]
    public bool EsrpScanningEnabled
    {
        get => Variables.EsrpScanningEnabled;
        set => Variables.EsrpScanningEnabled = value;
    }

    /// <summary>
    /// Flag to wait on scan results.
    /// </summary>
    [DefaultValue(false)]
    [Aliases($"{OptionsConstants.OptionAliasPrefix}.EsrpScanningBlockEnabled")]
    public bool EsrpScanningBlockEnabled
    {
        get => Variables.EsrpScanningBlockEnabled;
        set => Variables.EsrpScanningBlockEnabled = value;
    }

    /// <summary>
    /// Initial wait time for scan status.
    /// </summary>
    [DefaultValue(GenericConstants.ScanWaitInitialSeconds)]
    [Aliases($"{OptionsConstants.OptionAliasPrefix}.ScanWaitInitialSeconds")]
    public int ScanWaitInitialSeconds
    {
        get => Variables.ScanWaitInitialSeconds;
        set => Variables.ScanWaitInitialSeconds = value;
    }

    /// <summary>
    /// wait time between scan status calls.
    /// </summary>
    [DefaultValue(GenericConstants.ScanWaitSeconds)]
    [Aliases($"{OptionsConstants.OptionAliasPrefix}.ScanWaitSeconds")]
    public int ScanWaitSeconds
    {
        get => Variables.ScanWaitSeconds;
        set => Variables.ScanWaitSeconds = value;
    }

    /// <summary>
    /// Gets or sets ESRPClient policy file path.
    /// </summary>
    [DefaultValue(null)]
    [Aliases($"{OptionsConstants.OptionAliasPrefix}.EsrpClientPolicyFile")]
    public string? EsrpClientPolicyFile
    {
        get => Variables.EsrpClientPolicyFile;
        set => Variables.EsrpClientPolicyFile = value;
    }

    /// <summary>
    /// Gets or sets ESRPClient policy file path, overrides TEST only
    /// </summary>
    [DefaultValue(null)]
    [Aliases($"{OptionsConstants.OptionAliasPrefix}.EsrpClientPolicyFile.Test")]
    public string? EsrpClientPolicyFileTest
    {
        get => Variables.EsrpClientPolicyFileTest;
        set => Variables.EsrpClientPolicyFileTest = value;
    }

    /// <summary>
    /// Gets or sets ESRPClient policy file path, overrides FLIGHT only
    /// </summary>
    [DefaultValue(null)]
    [Aliases($"{OptionsConstants.OptionAliasPrefix}.EsrpClientPolicyFile.Flight")]
    public string? EsrpClientPolicyFileFlight
    {
        get => Variables.EsrpClientPolicyFileFlight;
        set => Variables.EsrpClientPolicyFileFlight = value;
    }

    /// <summary>
    /// Gets or sets ESRPClient policy file path, overrides PRODUCTION only
    /// </summary>
    [DefaultValue(null)]
    [Aliases($"{OptionsConstants.OptionAliasPrefix}.EsrpClientPolicyFile.Production")]
    public string? EsrpClientPolicyFileProduction
    {
        get => Variables.EsrpClientPolicyFileProduction;
        set => Variables.EsrpClientPolicyFileProduction = value;
    }

    /// <summary>
    /// Gets or sets ESRPClient scan policy file path.
    /// </summary>
    [DefaultValue($@"$({nameof(Variables.EsrpDefaultConfig)})\PolicyScanOnly.json")]
    [Aliases($"{OptionsConstants.OptionAliasPrefix}.EsrpClientScanPolicyFile")]
    public string? EsrpClientScanPolicyFile
    {
        get => Variables.EsrpClientScanPolicyFile;
        set => Variables.EsrpClientScanPolicyFile = value;
    }

    /// <summary>
    /// Gets or sets ESRPClient default config folder path.
    /// </summary>
    [DefaultValue($@"$({nameof(Variables.TheWaysDir)})\TarValon\ESRPConfig")]
    [Aliases($"{OptionsConstants.OptionAliasPrefix}.EsrpDefaultConfig")]
    [ToolPathOption("TARVALON_ESRPCONFIGDIR")]
    public string? EsrpDefaultConfig
    {
        get => Variables.EsrpDefaultConfig;
        set => Variables.EsrpDefaultConfig = value;
    }

    /// <summary>
    /// Gets or sets directory path to capture ESRPClient failures.
    /// </summary>
    [DefaultValue($@"$({nameof(Variables.OBJECT_ROOT)})\build_logs\esrpclient_failures")]
    [Aliases($"{OptionsConstants.OptionAliasPrefix}.EsrpFailedLogPath")]
    public string? EsrpFailedLogPath
    {
        get => Variables.EsrpFailedLogPath;
        set => Variables.EsrpFailedLogPath = value;
    }

    /// <summary>
    /// Gets or sets directory path to capture ESRPClient performance logs.
    /// </summary>
    [DefaultValue($@"$({nameof(Variables.OBJECT_ROOT)})\build_logs\esrpclient_performance")]
    [Aliases($"{OptionsConstants.OptionAliasPrefix}.EsrpPerformanceLogPath")]
    public string? EsrpPerformanceLogPath
    {
        get => Variables.EsrpPerformanceLogPath;
        set => Variables.EsrpPerformanceLogPath = value;
    }

    /// <summary>
    /// Gets or sets a value for ExpirationDateFolderPath.
    /// </summary>
    [DefaultValue($@"$({nameof(Variables.CacheFolderPath)})\{GenericConstants.ExpirationDateFolderName}")]
    [Description($"Path to write expiration date into. Defaults to %OSBuildtoolsRoot%\\.machinedata\\%_BuildArch%%_BuildType%\\signing\\cache\\expirationdate")]
    [Aliases($"{OptionsConstants.OptionAliasPrefix}.ExpirationDateFolderPath")]
    public string? ExpirationDateFolderPath
    {
        get => Variables.ExpirationDateFolderPath;
        set => Variables.ExpirationDateFolderPath = value;
    }

    /// <summary>
    /// Gets or sets the file allow list paths
    /// These xml files will contain FileAllowList elements used for signing filtering
    /// </summary>
    [DefaultValue(null)]
    [Aliases($"{OptionsConstants.OptionAliasPrefix}.FileAllowListPaths")]
    [Description("Comma delimited FileAllowList paths to add to the related documents index")]
    [SplitOn(",")]
    [WriteOptionToResponseFile]
    public string[]? FileAllowListPaths
    {
        get => Variables.FileAllowListPaths;
        set => Variables.FileAllowListPaths = value;
    }

    /// <summary>
    /// Gets or sets the handle exe path
    /// </summary>
    [DefaultValue($@"$({nameof(Variables.OSBuildToolsRoot)})\SysInternals\handle.exe")]
    [Aliases($"{OptionsConstants.OptionAliasPrefix}.HandleExePath")]
    [Description("The handle.exe path, defaults to $(OSBuildToolsRoot)\\SysInternals\\handle.exe")]
    [ToolPathOption("HANDLE")]
    public string? HandleExePath
    {
        get => Variables.HandleExePath;
        set => Variables.HandleExePath = value;
    }

    /// <summary>
    /// Gets or sets switch to enable indirect cose signing
    /// </summary>
    [DefaultValue(true)]
    [Aliases($"{OptionsConstants.OptionAliasPrefix}.IndirectCoseSigning")]
    [Description("Whether or not to COSE sign using indirect signatures.")]
    public bool IndirectCoseSigning
    {
        get => Variables.IndirectCoseSigning;
        set => Variables.IndirectCoseSigning = value;
    }

    /// <summary>
    /// Gets or sets switch to enable indirect cose signing HashEnvelope format
    /// </summary>
    [DefaultValue(false)]
    [Aliases($"{OptionsConstants.OptionAliasPrefix}.IndirectCoseSigningHashEnvelope")]
    [Description("Whether or not to COSE sign using indirect signatures in HashEnvelope format.")]
    public bool IndirectCoseSigningHashEnvelopeFormat
    {
        get => Variables.IndirectCoseSigningHashEnvelopeFormat;
        set => Variables.IndirectCoseSigningHashEnvelopeFormat = value;
    }

    /// <summary>
    /// Gets or sets switch to enable using sign policies defined in the scenario file.
    /// </summary>
    [DefaultValue(false)]
    [Aliases($"{OptionsConstants.OptionAliasPrefix}.UseScenarioFileSignPolicies")]
    [Description($"Whether or not to use sign policies defined in the {nameof(Variables.ScenariosFilePath)}")]
    public bool UseScenarioFileSignPolicies
    {
        get => Variables.UseScenarioFileSignPolicies;
        set => Variables.UseScenarioFileSignPolicies = value;
    }

    /// <summary>
    /// Gets or sets the build config files to read the config entries and create options.
    /// </summary>
    [DefaultValue(null)]
    [Aliases("cfg")]
    [SplitOn(",")]
    public string[]? InputBuildConfigs { get; set; }

    /// <summary>
    /// Gets or sets collection of instrumentation prefixes.
    /// </summary>
    [DefaultValue(new string[] { "bbt-instr", "coverage", "nopogo", @"pogo\pgi", @"pgo\pgi" })]
    [Aliases($"{OptionsConstants.OptionAliasPrefix}.InstrumentationPrefixes")]
    [SplitOn(",")]
    public string[]? InstrumentationPrefixes
    {
        get => Variables.InstrumentationPrefixes;
        set => Variables.InstrumentationPrefixes = value;
    }

    /// <summary>
    /// Gets or sets a value for InvalidateCacheFilePath.
    /// </summary>
    [DefaultValue($@"$({nameof(Variables.CacheFolderPath)})\invalidatecache")]
    [Description($"Path to find sample files for cache-enabled signing. Defaults to %OSBuildtoolsRoot%\\.machinedata\\%_BuildArch%%_BuildType%\\signing\\cache\\invalidatecache")]
    [Aliases($"{OptionsConstants.OptionAliasPrefix}.InvalidateCacheFilePath")]
    public string? InvalidateCacheFilePath
    {
        get => Variables.InvalidateCacheFilePath;
        set => Variables.InvalidateCacheFilePath = value;
    }

    /// <summary>
    /// To determine if response file is provided for any command.
    /// Set when executing <see cref="GenerateStaticResponseFileCommand"/>.
    /// </summary>
    [DefaultValue(false)]
    [WriteOptionToResponseFile]
    public bool IsResponseFileProvided { get; set; }

    /// <summary>
    /// Gets or sets collection of paths for searching key file.
    /// </summary>
    [DefaultValue(null)]
    [Aliases($"{OptionsConstants.OptionAliasPrefix}.KeyFileSearchPaths")]
    [SplitOn(",")]
    public string[]? KeyFileSearchPaths
    {
        get => Variables.KeyFileSearchPaths;
        set => Variables.KeyFileSearchPaths = value;
    }

    /// <summary>
    /// Gets or sets the last update token directory made by sign cert installer for storing the thumbprints
    /// </summary>
    [DefaultValue($@"$({nameof(Variables.MachineDataSigning)})\tokens")]
    [Aliases($"{OptionsConstants.OptionAliasPrefix}.LastUpdateTokenDirectory")]
    public string? LastUpdateTokenDirectory
    {
        get => Variables.LastUpdateTokenDirectory;
        set => Variables.LastUpdateTokenDirectory = value;
    }

    /// <summary>
    /// Gets or sets whether to log verbose info to STDOUT.
    /// </summary>
    [DefaultValue(true)]
    [Aliases($"{OptionsConstants.OptionAliasPrefix}.LogVerboseInfoToStdOut")]
    [Description("Allowed to log verbose info to STDOUT")]
    public bool LogVerboseInfoToStdOut
    {
        get => Variables.LogVerboseInfoToStdOut;
        set => Variables.LogVerboseInfoToStdOut = value;
    }

    /// <summary>
    /// Gets or sets path to machine specific signing tool data.
    /// <example>d:\os\tools\.machinedata\amd64fre\signing</example>
    /// </summary>
    [DefaultValue(@$"$({nameof(Variables.OSBuildToolsRoot)})\{GenericConstants.MachineDataFolderName}\$({nameof(Variables._BuildArch)})$({nameof(Variables._BuildType)})\{GenericConstants.Signing}")]
    [Aliases($"{OptionsConstants.OptionAliasPrefix}.MachineDataSigning")]
    [ToolPathOption("MACHINE_DATA_SIGNING")]
    public string? MachineDataSigning
    {
        get => Variables.MachineDataSigning;
        set => Variables.MachineDataSigning = value;
    }

    /// <summary>
    /// Gets or sets MAKEDIR environment variable.
    /// </summary>
    /// <remarks>
    /// THIS IS A CRITICAL SUMMARY EVENT, DO NOT REMOVE CATEGORY
    /// </remarks>
    [DefaultValue(null)]
    [Category(OptionsConstants.SummaryEvent)]
    public string? MakeDir
    {
        get => Variables.MakeDir;
        set => Variables.MakeDir = value;
    }

    /// <summary>
    /// Gets or sets MAKEDIR_RELATIVE_TO_BASEDIR variable.
    /// </summary>
    [DefaultValue(null)]
    [Aliases("MAKEDIR_RELATIVE_TO_BASEDIR")]
    public string? MakeDirRelativeToBaseDir
    {
        get => Variables.MakeDirRelativeToBaseDir;
        set => Variables.MakeDirRelativeToBaseDir = value;
    }

    /// <summary>
    /// Gets or sets _MS_ENGSYS_ACTIVITY_ID environment variable.
    /// </summary>
    [DefaultValue(null)]
    [Aliases($"{OptionsConstants.OptionAliasPrefix}.MSEngSysActivityId")]
    public string? MSEngSysActivityId
    {
        get => Variables.MSEngSysActivityId;
        set => Variables.MSEngSysActivityId = value;
    }

    /// <summary>
    /// Gets or sets bin directory environment variable.
    /// </summary>
    [DefaultValue("%_NTTREE%")]
    [Aliases($"{OptionsConstants.OptionAliasPrefix}.NTTree")]
    public string? NTTree
    {
        get => Variables._NTTREE;
        set => Variables._NTTREE = value;
    }

    /// <summary>
    /// Gets or sets _NTTREE_BAK environment variable.
    /// </summary>
    [DefaultValue(null)]
    [Aliases($"{OptionsConstants.OptionAliasPrefix}.NTTreeBak")]
    public string? NTTreeBak
    {
        get => Variables._NTTREE_BAK;
        set => Variables._NTTREE_BAK = value;
    }

    /// <summary>
    /// Gets or sets nuget exe path.
    /// </summary>
    [DefaultValue($@"$({nameof(Variables.OSBuildToolsRoot)})\NuGet\NuGet.exe")]
    [Aliases($"{OptionsConstants.OptionAliasPrefix}.NuGetExePath")]
    [ToolPathOption("NUGETEXE")]
    public string? NuGetExePath
    {
        get => Variables.NuGetExePath;
        set => Variables.NuGetExePath = value;
    }

    /// <summary>
    /// Gets or sets obj root path in OS repo.
    /// </summary>
    [DefaultValue("%OBJECT_ROOT%")]
    [Aliases($"{OptionsConstants.OptionAliasPrefix}.ObjectRoot")]
    public string? ObjectRoot
    {
        get => Variables.OBJECT_ROOT;
        set => Variables.OBJECT_ROOT = value;
    }

    /// <summary>
    /// Gets or sets OFFICIAL_BUILD_MACHINE environment variable.
    /// </summary>
    [NotAnOption]
    public string? OfficialBuildMachine
    {
        get => Variables.OfficialBuildMachine;
        set => Variables.OfficialBuildMachine = value;
    }

    /// <summary>
    /// Gets or sets variable representing OSBuildBranchConfig environment variable.
    /// </summary>
    [DefaultValue(null)]
    [Aliases($"{OptionsConstants.OptionAliasPrefix}.OSBuildBranchConfig")]
    public string? OSBuildBranchConfig
    {
        get => Variables.OSBuildBranchConfig;
        set => Variables.OSBuildBranchConfig = value;
    }

    /// <summary>
    /// Gets or sets OSBUILDTOOLSROOT environment variable.
    /// Represents path tools installed in OS repo.
    /// </summary>
    [DefaultValue("%OSBUILDTOOLSROOT%")]
    [Aliases($"{OptionsConstants.OptionAliasPrefix}.OSBuildToolsRoot")]
    public string? OSBuildToolsRoot
    {
        get => Variables.OSBuildToolsRoot;
        set => Variables.OSBuildToolsRoot = value;
    }

    /// <summary>
    /// Gets or sets the output directory.
    /// </summary>
    [DefaultValue(null)]
    [Aliases("outdir")]
    public string? OutputDirectory
    {
        get => Variables.OutputDirectory;
        set => Variables.OutputDirectory = value;
    }

    /// <summary>
    /// Gets or sets the build id representing prime build.
    /// </summary>
    [DefaultValue(null)]
    [Aliases($"{OptionsConstants.OptionAliasPrefix}.PrimeBuildId")]
    public string? PrimeBuildId
    {
        get => Variables.PrimeBuildId;
        set => Variables.PrimeBuildId = value;
    }

    /// <summary>
    /// Cache of all the public properties in the current type.
    /// </summary>
    [NotAnOption]
    public PropertyInfo[]? PropertiesCache { get; private set; }

    /// <summary>
    /// Gets or sets _PRS_SIGN environment variable.
    /// </summary>
    [DefaultValue(null)]
    [Aliases($"{OptionsConstants.OptionAliasPrefix}.PRSSign")]
    public string? PRSSign
    {
        get => Variables.PRSSign;
        set => Variables.PRSSign = value;
    }

    /// <summary>
    /// Gets or sets variable representing Public_Root environment variable.
    /// </summary>
    [DefaultValue(null)]
    [Aliases($"{OptionsConstants.OptionAliasPrefix}.PublicRoot")]
    public string? PublicRoot
    {
        get => Variables.PublicRoot;
        set => Variables.PublicRoot = value;
    }

    /// <summary>
    /// Gets or sets variable representing RazzleDataPath environment variable.
    /// </summary>
    [DefaultValue(null)]
    [Aliases($"{OptionsConstants.OptionAliasPrefix}.RazzleDataPath")]
    public string? RazzleDataPath
    {
        get => Variables.RazzleDataPath;
        set => Variables.RazzleDataPath = value;
    }

    /// <summary>
    /// Gets or sets RazzleToolPath environment variable.
    /// Represents path to src tools in OS repo.
    /// </summary>
    [DefaultValue(null)]
    [Aliases($"{OptionsConstants.OptionAliasPrefix}.RazzleToolPath")]
    public string? RazzleToolPath
    {
        get => Variables.RazzleToolPath;
        set => Variables.RazzleToolPath = value;
    }

    /// <summary>
    /// Gets or sets RedirectExtensionsToEsrpTestOperations variable.
    /// This is a comma separated list of file extensions that should be redirected to ESRP test operations.
    /// </summary>
    /// <example>.dll,.exe</example>
    [DefaultValue("")]
    [Aliases($"{OptionsConstants.OptionAliasPrefix}.RedirectExtensionsToEsrpTestOperations")]
    public string? RedirectExtensionsToEsrpTestOperations
    {
        get => Variables.RedirectExtensionsToEsrpTestOperations;
        set => Variables.RedirectExtensionsToEsrpTestOperations = value;
    }

    /// <summary>
    /// Gets or sets RetryCount variable.
    /// Used for RetryFileHelper retry count between retries.
    /// </summary>
    [DefaultValue(2)]
    [Aliases($"{OptionsConstants.OptionAliasPrefix}.RetryCount")]
    [Description("Gets or sets the number of retries for the RetryFileHelper methods")]
    public int RetryCount
    {
        get => Variables.RetryCount;
        set => Variables.RetryCount = value;
    }

    /// <summary>
    /// Gets or sets RetryDelayInSecs variable.
    /// Used for RetryFileHelper delay time between retries.
    /// </summary>
    [DefaultValue(2)]
    [Aliases($"{OptionsConstants.OptionAliasPrefix}.RetryDelayInSecs")]
    [Description("Gets or sets retry delay in seconds for the RetryFileHelper methods")]
    public int RetryDelayInSecs
    {
        get => Variables.RetryDelayInSecs;
        set => Variables.RetryDelayInSecs = value;
    }

    /// <summary>
    /// Gets or sets collection of root prefixes.
    /// </summary>
    [DefaultValue(null)]
    [Aliases($"{OptionsConstants.OptionAliasPrefix}.RootPrefixes")]
    [SplitOn(",")]
    public string[]? RootPrefixes
    {
        get => Variables.RootPrefixes;
        set => Variables.RootPrefixes = value;
    }

    /// <summary>
    /// Gets or sets path to file containing scenarios; defaults to embedded resource Scenarios.xml.
    /// </summary>
    [DefaultValue(ResourceConstants.ScenariosFilePath)]
    [Aliases($"{OptionsConstants.OptionAliasPrefix}.ScenariosFilePath")]
    [Description("Optional: File to lookup scenario data, defaults to embedded resource Scenarios.Scenarios.xml")]
    public string? ScenariosFilePath
    {
        get => Variables.ScenariosFilePath;
        set => Variables.ScenariosFilePath = value;
    }

    /// <summary>
    /// Gets or sets collection of cert ids which do not support binary id.
    /// </summary>
    [DefaultValue(new string[] { "WindowsLicenses", "WindowsLicensesPKeyConfig", "VsixSignTool" })]
    [Aliases($"{OptionsConstants.OptionAliasPrefix}.ScenariosNotSupportingBinaryId")]
    [SplitOn(",")]
    public string[]? ScenariosNotSupportingBinaryId
    {
        get => Variables.ScenariosNotSupportingBinaryId;
        set => Variables.ScenariosNotSupportingBinaryId = value;
    }

    /// <summary>
    /// Gets or sets a value for SignedSampleFilesPath.
    /// We will be signing files at the start of the build to extract expiration date.
    /// </summary>
    [DefaultValue($@"$({nameof(Variables.CacheFolderPath)})\signedsamplefiles")]
    [Description($"Path to find sample files for cache-enabled signing. Defaults to %OSBuildtoolsRoot%\\.machinedata\\%_BuildArch%%_BuildType%\\signing\\cache\\signedSamplefiles")]
    [Aliases($"{OptionsConstants.OptionAliasPrefix}.SignedSampleFilesPath")]
    public string? SignedSampleFilesPath
    {
        get => Variables.SignedSampleFilesPath;
        set => Variables.SignedSampleFilesPath = value;
    }

    /// <summary>
    /// Gets or sets the file format of the sign info to generate.
    /// </summary>
    [DefaultValue("xml")]
    [Aliases($"{OptionsConstants.OptionAliasPrefix}.Signinfo.fileformat")]
    public string? SigninfoFileformat
    {
        get => Variables.SigninfoFileFormat;
        set => Variables.SigninfoFileFormat = value;
    }

    /// <summary>
    /// Gets or sets whether to enable adding the file hash to SignInfo files
    /// </summary>
    [DefaultValue(true)]
    [Aliases($"{OptionsConstants.OptionAliasPrefix}.SignInfoHashEnabled")]
    [Description("Optional: Whether to enable adding the file hash in the SignInfo files which slows down performance, defaults to false")]
    public bool SignInfoHashEnabled
    {
        get => Variables.SignInfoHashEnabled;
        set => Variables.SignInfoHashEnabled = value;
    }

    /// <summary>
    /// Gets or sets collection of SignInfo publish root paths, defaults to _NTTREE_BAK;_NTTREE
    /// </summary>
    [DefaultValue(null)]
    [Aliases($"{OptionsConstants.OptionAliasPrefix}.SignInfoPublishRoots")]
    [SplitOn(",")]
    [Description("Optional: The SignInfo log file publish roots path, defaults to _NTTREE_BAK;_NTTREE")]
    public string[]? SignInfoPublishRoots
    {
        get => Variables.SignInfoPublishRoots;
        set => Variables.SignInfoPublishRoots = value;
    }

    /// <summary>
    /// Gets or sets path to signinfo folder, defaults to evidence\SignInfo
    /// </summary>
    [DefaultValue(null)]
    [Aliases($"{OptionsConstants.OptionAliasPrefix}.SignInfoRelativePublishPath")]
    [Description("Optional: The SignInfo log file publish relative path, defaults to evidence\\SignInfo")]
    public string? SignInfoRelativePublishPath
    {
        get => Variables.SignInfoRelativePublishPath;
        set => Variables.SignInfoRelativePublishPath = value is not null ? value : Path.Combine("evidence", "SignInfo");
    }

    /// <summary>
    /// Gets or sets signing build config setting "signing.config.client.name" as an option.
    /// </summary>
    /// <remarks>
    /// THIS IS A CRITICAL SUMMARY EVENT, DO NOT REMOVE CATEGORY
    /// </remarks>
    [DefaultValue(null)]
    [Aliases("signing.config.client.name")]
    [Category(OptionsConstants.SummaryEvent)]
    public string? SigningConfigClientName
    {
        get => Variables.SigningConfigClientName;
        set => Variables.SigningConfigClientName = value;
    }

    /// <summary>
    /// Gets or sets signing build config "signing.tarvalon.esrpclient.testsign.enabled" as an option.
    /// Value: "true" or "false"
    /// This option determines if ESRP test signing is enabled.
    /// </summary>
    [DefaultValue(false)]
    [Aliases($"{OptionsConstants.OptionAliasPrefix}.esrpclient.testsign.enabled")]
    public bool SigningEsrpClientTestSignEnabled
    {
        get => Variables.SigningEsrpClientTestSignEnabled;
        set => Variables.SigningEsrpClientTestSignEnabled = value;
    }

    /// <summary>
    /// Gets or sets path to ESRP config dir in OS repo.
    /// </summary>
    [DefaultValue($@"$({nameof(Variables.OSBuildBranchConfig)})\{GenericConstants.Signing}\esrp")]
    [Aliases($"{OptionsConstants.OptionAliasPrefix}.SigningEsrpConfigDir")]
    [ToolPathOption("SIGNING_ESRPCONFIGDIR")]
    public string? SigningEsrpConfigDir
    {
        get => Variables.SigningEsrpConfigDir;
        set => Variables.SigningEsrpConfigDir = value;
    }

    /// <summary>
    /// Gets or sets an array of ESRP COPS files to be read from OS repo instead of from Data library and are maintained in the OS repo.
    /// Ex: 755021502.json, 855021502.json - both are related to DRTM scenario.
    /// </summary>
    [DefaultValue(new string[] { $@"$({nameof(Variables.SigningEsrpConfigDir)})\755021502.json", $@"$({nameof(Variables.SigningEsrpConfigDir)})\855021502.json", $@"$({nameof(Variables.SigningEsrpConfigDir)})\955021502.json" })]
    [Aliases($"{OptionsConstants.OptionAliasPrefix}.SigningEsrpCopsOverrideFiles")]
    [SplitOn(",")]
    [WriteOptionToResponseFile]
    public string[]? SigningEsrpCopsOverrideFiles
    {
        get => Variables.SigningEsrpCopsOverrideFiles;
        set => Variables.SigningEsrpCopsOverrideFiles = value;
    }

    /// <summary>
    /// Gets or sets the path to a .lst file containing ESRP COPS filenames to be read from OS repo.
    /// </summary>
    [DefaultValue($@"$({nameof(Variables.SigningEsrpConfigDir)})\{GenericConstants.SignerEsrpCopsFilesOverrideListFileName}")]
    [Aliases($"{OptionsConstants.OptionAliasPrefix}.SigningEsrpCopsOverrideListFilePath")]
    [ToolPathOption("SIGNING_ESRPCOPSOVERRIDELISTFILEPATH")]
    public string? SigningEsrpCopsOverrideListFilePath
    {
        get => Variables.SigningEsrpCopsOverrideListFilePath;
        set => Variables.SigningEsrpCopsOverrideListFilePath = value;
    }

    /// <summary>
    /// Comma separated array specifying signing feature flags
    /// </summary>
    [DefaultValue(null)]
    [Aliases($"{OptionsConstants.OptionAliasPrefix}.SigningFeature")]
    [SplitOn(",")]
    [Description("Comma separated array specifying signing feature flags")]
    public string[]? SigningFeature
    {
        get => Variables.FeatureFlag?.OriginalSigningFeature;
        set => Variables.FeatureFlag = value is not null ? new FeatureFlag(value) : null;
    }

    /// <summary>
    /// Gets or sets path to directory containing certificate xml files in OS repo.
    /// </summary>
    [DefaultValue($@"$({nameof(Variables.SDXROOT)})\tools\builddata\certificates")]
    [Aliases($"{OptionsConstants.OptionAliasPrefix}.SigningFileAllowListDir")]
    [ToolPathOption("SIGNING_FILEALLOWLISTS")]
    public string? SigningFileAllowListDir
    {
        get => Variables.SigningFileAllowListDir;
        set => Variables.SigningFileAllowListDir = value;
    }

    /// <summary>
    /// Gets or sets path to SigningFilterOptions file.
    /// </summary>
    [DefaultValue($@"$({nameof(Variables.RazzleToolPath)})\{GenericConstants.Signing}\delayed\SigningFilterOptions.json")]
    [Aliases($"{OptionsConstants.OptionAliasPrefix}.SigningFilterOptionsFilePath")]
    public string? SigningFilterOptionsFilePath
    {
        get => Variables.SigningFilterOptionsFilePath;
        set => Variables.SigningFilterOptionsFilePath = value;
    }

    /// <summary>
    /// Gets or sets signing build config setting "signing.policy.file" as an option.
    /// </summary>
    [DefaultValue("Policy.windows_signing_policy.xml")]
    [Aliases(OptionsConstants.SigningPolicyFileOption)]
    [WriteOptionToResponseFile]
    public string? SigningPolicyFile
    {
        get => Variables.SigningPolicyFile;
        set => Variables.SigningPolicyFile = value;
    }

    /// <summary>
    /// Gets or sets signing build config setting "signing.policy.filtersigning" as an option.
    /// </summary>
    [DefaultValue(null)]
    [Aliases("signing.policy.filtersigning")]
    [WriteOptionToResponseFile]
    public string? SigningPolicyFilterSigning
    {
        get => Variables.SigningPolicyFilterSigning;
        set => Variables.SigningPolicyFilterSigning = value;
    }

    /// <summary>
    /// Gets or sets signing build config setting "signing.policy.name" as an option.
    /// </summary>
    /// <remarks>
    /// THIS IS A CRITICAL SUMMARY EVENT, DO NOT REMOVE CATEGORY
    /// </remarks>
    [DefaultValue("Test")]
    [Aliases("signing.policy.name")]
    [Category(OptionsConstants.SummaryEvent)]
    [WriteOptionToResponseFile]
    public string? SigningPolicyName
    {
        get => Variables.SigningPolicyName;
        set => Variables.SigningPolicyName = value;
    }

    /// <summary>
    /// Gets or sets signing build config setting "signing.policy.scenariofilter"; defaults to Scenarios.xbox_on_rs_es_sign_ScenarioFilters.xml.
    /// </summary>
    [Aliases("signing.policy.scenariofilter")]
    [DefaultValue("Scenarios.CertificateInfo.ScenarioFilters.xml")]
    [Description("Optional: Signing policy scenario filter override, defaults to Scenarios.CertificateInfo.ScenarioFilters.xml")]
    [WriteOptionToResponseFile]
    public string? SigningPolicyScenarioFilter
    {
        get => Variables.SigningPolicyScenarioFilter;
        set => Variables.SigningPolicyScenarioFilter = value;
    }

    /// <summary>
    /// Gets or sets signing build config setting "signing.prss.esrpclientauthjson" as an option.
    /// </summary>
    [DefaultValue(null)]
    [Aliases(OptionsConstants.SigningPrssEsrpClientAuthJson)]
    [WriteOptionToResponseFile]
    public string? SigningPrssEsrpClientAuthJson
    {
        get => Variables.SigningPrssEsrpClientAuthJson;
        set => Variables.SigningPrssEsrpClientAuthJson = value;
    }

    /// <summary>
    /// Gets or sets signing build config setting "signing.prss.esrpclientauthjson.test" as an option.
    /// </summary>
    [DefaultValue(null)]
    [Aliases("signing.prss.esrpclientauthjson.test")]
    [WriteOptionToResponseFile]
    public string? SigningPrssEsrpClientAuthJsonTest
    {
        get => Variables.SigningPrssEsrpClientAuthJsonTest;
        set => Variables.SigningPrssEsrpClientAuthJsonTest = value;
    }
    /// <summary>
    /// Gets or sets signing build config setting "signing.prss.esrpclientauthjson.flight" as an option.
    /// </summary>
    [DefaultValue(null)]
    [Aliases("signing.prss.esrpclientauthjson.flight")]
    [WriteOptionToResponseFile]
    public string? SigningPrssEsrpClientAuthJsonFlight
    {
        get => Variables.SigningPrssEsrpClientAuthJsonFlight;
        set => Variables.SigningPrssEsrpClientAuthJsonFlight = value;
    }
    /// <summary>
    /// Gets or sets signing build config setting "signing.prss.esrpclientauthjson.production" as an option.
    /// </summary>

    [DefaultValue(null)]
    [Aliases("signing.prss.esrpclientauthjson.production")]
    [WriteOptionToResponseFile]
    public string? SigningPrssEsrpClientAuthJsonProduction
    {
        get => Variables.SigningPrssEsrpClientAuthJsonProduction;
        set => Variables.SigningPrssEsrpClientAuthJsonProduction = value;
    }
    /// <summary>
    /// Gets or sets signing build config setting "signing.prss.esrpclientflightloadpercentage" as an option.
    /// </summary>
    [DefaultValue(0)]
    [Aliases("signing.prss.esrpclientflightloadpercentage")]
    [WriteOptionToResponseFile]
    public int SigningPrssEsrpClientFlightLoadPercentage
    {
        get => Variables.SigningPrssEsrpClientFlightLoadPercentage;
        set => Variables.SigningPrssEsrpClientFlightLoadPercentage = value;
    }

    /// <summary>
    /// Gets or sets signing build config setting "signing.prss.esrpclientflightsigntimeout" as an option.
    /// Timeout in seconds for flight signing when per-level timeouts are enabled.
    /// </summary>
    [DefaultValue(3600)]
    [Aliases("signing.prss.esrpclientflightsigntimeout")]
    public int? SigningPrssEsrpClientFlightSignTimeout
    {
        get => Variables.SigningPrssEsrpClientFlightSignTimeout;
        set => Variables.SigningPrssEsrpClientFlightSignTimeout = value;
    }

    /// <summary>
    /// Gets or sets signing build config setting "signing.prss.esrpclientloadpercentage" as an option.
    /// Value ranges from 0-100
    /// This value will determine test signing traffic redirection between signtool and esrpclient
    /// </summary>
    [DefaultValue(0)]
    [Aliases("signing.prss.esrpclientloadpercentage")]
    [Category(OptionsConstants.SummaryEvent)]
    [WriteOptionToResponseFile]
    public int SigningPrssEsrpClientLoadPercentage
    {
        get => Variables.SigningPrssEsrpClientLoadPercentage;
        set => Variables.SigningPrssEsrpClientLoadPercentage = value;
    }

    /// <summary>
    /// Gets or sets signing build config setting "signing.prss.esrpclientmaxattempts" as an option.
    /// </summary>
    [DefaultValue(1)]
    [Aliases("signing.prss.esrpclientmaxattempts")]
    public int SigningPrssEsrpClientMaxAttempts
    {
        get => Variables.SigningPrssEsrpClientMaxAttempts;
        set => Variables.SigningPrssEsrpClientMaxAttempts = value;
    }

    /// <summary>
    /// Gets or sets signing build config setting "signing.prss.esrpclientperformancetarget" as an option.
    /// </summary>
    [DefaultValue("00:02:00")]
    [Aliases("signing.prss.esrpclientperformancetarget")]
    public string? SigningPrssEsrpClientPerformanceTarget
    {
        get => Variables.SigningPrssEsrpClientPerformanceTarget;
        set => Variables.SigningPrssEsrpClientPerformanceTarget = value;
    }

    /// <summary>
    /// Gets or sets signing build config setting "signing.prss.esrpclientproductionsigntimeout" as an option.
    /// Timeout in seconds for production signing when per-level timeouts are enabled.
    /// </summary>
    [DefaultValue(7200)]
    [Aliases("signing.prss.esrpclientproductionsigntimeout")]
    public int? SigningPrssEsrpClientProductionSignTimeout
    {
        get => Variables.SigningPrssEsrpClientProductionSignTimeout;
        set => Variables.SigningPrssEsrpClientProductionSignTimeout = value;
    }

    /// <summary>
    /// Gets or sets signing build config setting "signing.prss.esrpclienttestsigntimeout" as an option.
    /// Timeout in seconds for test signing when per-level timeouts are enabled.
    /// </summary>
    [DefaultValue(3600)]
    [Aliases("signing.prss.esrpclienttestsigntimeout")]
    public int? SigningPrssEsrpClientTestSignTimeout
    {
        get => Variables.SigningPrssEsrpClientTestSignTimeout;
        set => Variables.SigningPrssEsrpClientTestSignTimeout = value;
    }

    /// <summary>
    /// Gets or sets signing build config setting "signing.prss.esrpclientusetimeouts" as an option.
    /// When true, per-level ESRP client timeouts are used.
    /// </summary>
    [DefaultValue(false)]
    [Aliases("signing.prss.esrpclientusetimeouts")]
    public bool SigningPrssEsrpClientUseTimeouts
    {
        get => Variables.SigningPrssEsrpClientUseTimeouts;
        set => Variables.SigningPrssEsrpClientUseTimeouts = value;
    }

    /// <summary>
    /// Gets or sets signing build config setting "signing.prss.lazyscan" as an option.
    /// </summary>
    [DefaultValue(null)]
    [Aliases("signing.prss.lazyscan")]
    public string? SigningPrssLazyScan
    {
        get => Variables.SigningPrssLazyScan;
        set => Variables.SigningPrssLazyScan = value;
    }

    /// <summary>
    /// Gets or sets signing build config setting "signing.prss.maxretrywaitseconds" as an option.
    /// </summary>
    [DefaultValue(60)]
    [Aliases("signing.prss.maxretrywaitseconds")]
    public int SigningPrssMaxRetryWaitSeconds
    {
        get => Variables.SigningPrssMaxRetryWaitSeconds;
        set => Variables.SigningPrssMaxRetryWaitSeconds = value;
    }

    /// <summary>
    /// Gets or sets signing build config setting "signing.prss.minretrywaitseconds" as an option.
    /// </summary>
    [DefaultValue(1)]
    [Aliases("signing.prss.minretrywaitseconds")]
    public int SigningPrssMinRetryWaitSeconds
    {
        get => Variables.SigningPrssMinRetryWaitSeconds;
        set => Variables.SigningPrssMinRetryWaitSeconds = value;
    }

    /// <summary>
    /// Gets or sets signing build config setting "signing.smartsign.enabled" as an option.
    /// </summary>
    [DefaultValue(null)]
    [Aliases("signing.smartsign.enabled")]
    [WriteOptionToResponseFile]
    public string? SigningSmartSignEnabled
    {
        get => Variables.SigningSmartSignEnabled;
        set => Variables.SigningSmartSignEnabled = value;
    }

    /// <summary>
    /// Gets or sets path to SignTool exe.
    /// </summary>
    [DefaultValue($@"$({nameof(Variables.TheWaysDir)})\external\{GenericConstants.DesktopSigningToolsDir}\SignTool.exe")]
    [Aliases($"{OptionsConstants.OptionAliasPrefix}.SignToolPath")]
    [ToolPathOption("SIGNTOOL")]
    public string? SignToolPath
    {
        get => Variables.SignToolPath;
        set => Variables.SignToolPath = value;
    }

    /// <summary>
    /// Gets or sets path to 32bit sn.exe
    /// </summary>
    [DefaultValue($@"$({nameof(Variables.TheWaysDir)})\external\sn\x86\sn.exe")]
    [Aliases($"{OptionsConstants.OptionAliasPrefix}.SnToolPath")]
    [WriteOptionToResponseFile]
    public string? SnToolPath
    {
        get => Variables.SnToolPath;
        set => Variables.SnToolPath = value;
    }

    /// <summary>
    /// Gets or sets path to 64bit sn.exe
    /// </summary>
    [DefaultValue($@"$({nameof(Variables.TheWaysDir)})\external\sn\x64\sn.exe")]
    [Aliases($"{OptionsConstants.OptionAliasPrefix}.Sn64ToolPath")]
    [WriteOptionToResponseFile]
    public string? Sn64ToolPath
    {
        get => Variables.Sn64ToolPath;
        set => Variables.Sn64ToolPath = value;
    }

    /// <summary>
    /// Gets or sets SDXROOT environment variable.
    /// Represents path to OS src.
    /// </summary>
    [DefaultValue("%SDXROOT%")]
    [Aliases($"{OptionsConstants.OptionAliasPrefix}.SourceRoot")]
    public string? SourceRoot
    {
        get => Variables.SDXROOT;
        set => Variables.SDXROOT = value;
    }

    /// <summary>
    /// Gets or sets whether this instance is for a synthetic source like a test process
    /// </summary>
    [DefaultValue(null)]
    [Aliases($"{OptionsConstants.OptionAliasPrefix}.SyntheticSource")]
    public string? SyntheticSource
    {
        get => Variables.SyntheticSource;
        set => Variables.SyntheticSource = value;
    }

    /// <summary>
    /// Gets or sets TEMP variable.
    /// Path to Temp directory. Constantly changing temporary file area during TimeBuild.
    /// </summary>
    [DefaultValue(null)]
    [Aliases($"{OptionsConstants.OptionAliasPrefix}.TempDirectory")]
    [Description("The temp directory. Defaults to [Path.GetTempPath()] if left null")]
    public string? TempDirectory
    {
        get => Variables.Temp;
        set => Variables.Temp = value;
    }

    /// <summary>
    /// Gets or sets TestCertificates store location.
    /// </summary>
    [DefaultValue("CurrentUser")]
    [Aliases($"{OptionsConstants.OptionAliasPrefix}.TestCertificatesStoreLocation")]
    public string? TestCertificatesStoreLocation
    {
        get => Variables.TestCertificatesStoreLocation;
        set => Variables.TestCertificatesStoreLocation = value;
    }

    /// <summary>
    /// Gets or sets TestCertificates store name.
    /// </summary>
    [DefaultValue(CertStoreNames.My)]
    [Aliases($"{OptionsConstants.OptionAliasPrefix}.certstore.test")]
    public string? TestCertificatesStoreName
    {
        get => Variables.TestCertificatesStoreName;
        set => Variables.TestCertificatesStoreName = value;
    }

    /// <summary>
    /// Gets or sets value representing the path where TheWays vpack is deployed.
    /// </summary>
    [DefaultValue($@"$({nameof(Variables.OSBuildToolsRoot)})\Ringed\TheWays")]
    [Aliases($"{OptionsConstants.OptionAliasPrefix}.TheWaysDir")]
    [ToolPathOption(OptionsConstants.TheWaysDirToolSymbolicName)]
    public string? TheWaysDir
    {
        get => Variables.TheWaysDir;
        set => Variables.TheWaysDir = value;
    }

    /// <summary>
    /// Gets or sets a value for ThumbprintsFolderPath.
    /// </summary>
    [DefaultValue($@"$({nameof(Variables.MachineDataSigning)})\{GenericConstants.ThumbprintsFolderName}")]
    [Description($"Path to write thumbprints into %OSBuildtoolsRoot%\\.machinedata\\%_BuildArch%%_BuildType%\\signing\\thumbprints")]
    [Aliases($"{OptionsConstants.OptionAliasPrefix}.ThumbprintsFolderPath")]
    public string? ThumbprintsFolderPath
    {
        get => Variables.ThumbprintsFolderPath;
        set => Variables.ThumbprintsFolderPath = value;
    }

    /// <summary>
    /// Gets or sets the path to folder containing tool definitions.
    /// </summary>
    [NotAnOption]
    public string? ToolDefinitionsPath { get; private set; }

    /// <summary>
    /// Gets or sets StrongNameCopsId.
    /// </summary>
    [DefaultValue("72")]
    [Aliases($"{OptionsConstants.OptionAliasPrefix}.StrongNameCopsId")]
    public string? StrongNameCopsId
    {
        get => Variables.StrongNameCopsId;
        set => Variables.StrongNameCopsId = value;
    }

    /// <summary>
    /// Gets or sets path to 32bit urtrun command.
    /// </summary>
    [DefaultValue($@"$({nameof(Variables.RazzleToolPath)})\urtrun.cmd")]
    [Aliases($"{OptionsConstants.OptionAliasPrefix}.UrtRunPath")]
    [ToolPathOption("URT_RUN")]
    public string? UrtRunPath
    {
        get => Variables.UrtRunPath;
        set => Variables.UrtRunPath = value;
    }

    /// <summary>
    /// Gets or sets path to 64bit urtrun command.
    /// </summary>
    [DefaultValue($@"$({nameof(Variables.RazzleToolPath)})\urtrun64.cmd")]
    [Aliases($"{OptionsConstants.OptionAliasPrefix}.UrtRunPath64")]
    [ToolPathOption("URTRUN64")]
    public string? UrtRunPath64
    {
        get => Variables.UrtRunPath64;
        set => Variables.UrtRunPath64 = value;
    }

    /// <summary>
    /// Gets or sets USERDOMAIN environment variable.
    /// </summary>
    [NotAnOption]
    public string? UserDomain
    {
        get => Variables.UserDomain;
        set => Variables.UserDomain = value;
    }

    /// <summary>
    /// Gets or sets USERNAME environment variable.
    /// </summary>
    [NotAnOption]
    public string? UserName
    {
        get => Variables.UserName;
        set => Variables.UserName = value;
    }

    /// <summary>
    /// Gets or sets path to version.xml file.
    /// </summary>
    [DefaultValue($@"$({nameof(Variables.RazzleDataPath)})\versions.xml")]
    [Aliases($"{OptionsConstants.OptionAliasPrefix}.VersionsFilePath")]
    public string? VersionsFilePath
    {
        get => Variables.VersionsFilePath;
        set => Variables.VersionsFilePath = value;
    }

    /// <summary>
    /// Gets or sets path to vsix sign tool exe.
    /// </summary>
    [DefaultValue($@"$({nameof(Variables.TheWaysDir)})\external\vsixsigntool\vsixsigntool.exe")]
    [Aliases($"{OptionsConstants.OptionAliasPrefix}.VsixSignToolPath")]
    [ToolPathOption("VSIXSIGNTOOL")]
    public string? VsixSignToolPath
    {
        get => Variables.VsixSignToolPath;
        set => Variables.VsixSignToolPath = value;
    }

    /// <summary>
    /// Gets or sets WBA_BRANCH environment variable.
    /// </summary>
    [DefaultValue(null)]
    [Aliases($"{OptionsConstants.OptionAliasPrefix}.WBABranch")]
    public string? WBABranch
    {
        get => Variables.WBABranch;
        set => Variables.WBABranch = value;
    }

    /// <summary>
    /// Gets or sets WBA_BUILDBRANCH environment variable.
    /// </summary>
    [DefaultValue(null)]
    [Aliases($"{OptionsConstants.OptionAliasPrefix}.WBABuildBranch")]
    public string? WBABuildBranch
    {
        get => Variables.WBABuildBranch;
        set => Variables.WBABuildBranch = value;
    }

    /// <summary>
    /// Gets or sets WBA_BUILDGUID environment variable.
    /// </summary>
    [DefaultValue(null)]
    [Aliases($"{OptionsConstants.OptionAliasPrefix}.WBABuildGuid")]
    public string? WBABuildGuid
    {
        get => Variables.WBABuildGuid;
        set => Variables.WBABuildGuid = value;
    }

    /// <summary>
    /// Gets or sets WBA_BUILDPLATFORMGUID environment variable.
    /// </summary>
    [DefaultValue(null)]
    [Aliases($"{OptionsConstants.OptionAliasPrefix}.WBABuildPlatformGuid")]
    public string? WBABuildPlatformGuid
    {
        get => Variables.WBABuildPlatformGuid;
        set => Variables.WBABuildPlatformGuid = value;
    }

    /// <summary>
    /// Gets or sets the windows alternate key.
    /// </summary>
    [DefaultValue("insecure")]
    [Aliases($"{OptionsConstants.OptionAliasPrefix}.WindowsAlternateKey")]
    public string? WindowsAlternateKey
    {
        get => Variables.WindowsAlternateKey;
        set => Variables.WindowsAlternateKey = value;
    }

    /// <summary>
    /// Gets or sets WSD_DELAYSIGN environment variable.
    /// Determines if deferred signing is enabled.
    /// </summary>
    [DefaultValue(null)]
    [Aliases($"{OptionsConstants.OptionAliasPrefix}.WSDDelaySign")]
    public string? WSDDelaySign
    {
        get => Variables.WSDDelaySign;
        set => Variables.WSDDelaySign = value;
    }

    /// <summary>
    /// Gets or sets NT_TARGET_VERSION environment variable.
    /// </summary>
    [DefaultValue(null)]
    [Aliases($"{OptionsConstants.OptionAliasPrefix}.NtTargetVersion")]
    public string? NtTargetVersion
    {
        get => Variables.NtTargetVersion;
        set => Variables.NtTargetVersion = value;
    }

#pragma warning restore CA1822 // Mark members as static

    /// <summary>
    /// Collection of unknown options encountered by OptionsParser.
    /// </summary>
    protected ReadOnlySpan<string> UnknownOptions => CollectionsMarshal.AsSpan(UnknownArguments);

    /// <summary>
    /// Unknown option is the one for which there's no associated C# property defined in the command.
    /// Default behavior of OptionsParser is to throw FatalError on encountering such an option.
    /// Override to not throw FatalError on encountering unknown option while parsing the command options.
    /// This enables us to add options dynamically to response file and pass to command,
    /// while allowing command options parsing to continue without failing with FatalError.
    /// The unknown option is logged and there will be a C# property defined for it in the command eventually to read its value.
    /// </summary>
    /// <param name="parsedArgument">The array passed is the parsed option (in index 0) plus, if there is one, the value of the option (in index 1).
    /// Thus the array will always have at least 1 element and usually 2.
    /// </param>
    protected override void UnknownArgument(string[] parsedArgument)
    {
        UnknownArguments ??= [];
        string? unknownArg = parsedArgument?.FirstOrDefault();

        if (!string.IsNullOrWhiteSpace(unknownArg) &&
            !OptionsConstants.UnknownArgumentsToIgnore.ContainsIgnoreCase(unknownArg))
        {
            UnknownArguments.Add(unknownArg);
        }
    }

    /// <summary>
    /// Initialize the logger, telemetry and other common functionality.
    /// </summary>
    /// <param name="commandName">The command name</param>
    protected virtual void Initialize(string commandName)
    {
        AttachDebuggerIfEnabled();
        Log.LoggedError = false;
        PropertiesCache = GetType().GetProperties();

        try
        {
            InitializeEnvironmentOptions();
            ReadBuildInfoFromObjectRootBuildAlt();

            // Initialize options from different sources like tool definition files, build config entries, directory search etc.
            // Perform only if the response file is not provided:
            // - when GenerateStaticResponseFileCommand is invoked
            // - when signer is invoked without response file like: signer.exe [options] or TARVALON_CMD [options]
            // The options value initialized are eventually just written to the response file based on the option attribute
            // if GenerateStaticResponseFileCommand is invoked.
            if (IsResponseFileProvided is false)
            {
                OptionsInitializeHelper helper = new(this);
                ConfigData = helper.InitializeOptionsFromDifferentSources();
            }
            else
            {
                Variables.ExpandAllStringVariables();
            }

            SetDefaultValuesForUninitializedCompositeOptions();
        }
        catch (Exception ex)
        {
            Log.Error(ErrorCodes.UnhandledException, $"{commandName}: Options initialization failed with exception {ex}.");
            throw;
        }

        RetryFileHelper.RetryCount = RetryCount;
        RetryFileHelper.RetryDelayMilliseconds = RetryDelayInSecs * 1000;
    }

    /// <summary>
    /// Attaches the debugger if enabled. If environment variable (set SignerWaitForDebugAttach=1) is set,
    /// will wait for a debugger to attach Clear variable do 'set SignerWaitForDebugAttach'
    /// </summary>
    private static void AttachDebuggerIfEnabled()
    {
        if (Environment.GetEnvironmentVariable("SignerWaitForDebugAttach")?.EqualsIgnoreCase("1") is true)
        {
            Console.Error.WriteLine("Waiting for debugger to attach...");
            Console.Error.WriteLine("Execute 'set SignerWaitForDebugAttach=' if you do not want wait for debugger attach enabled");
            while (!Debugger.IsAttached)
            {
                Thread.Sleep(1000);
            }

            Console.Error.WriteLine("Debugger attached");
        }
    }

    /// <summary>
    /// Initialize environment options.
    /// Few options like SourceRoot, OSBuildToolsRoot etc which are absolutely required for signer are set in DefaultValue attribute.
    /// </summary>
    private void InitializeEnvironmentOptions()
    {
        BuildAlt ??= Environment.GetEnvironmentVariable("_BUILDALT");
        BuildBranch ??= Environment.GetEnvironmentVariable("_BuildBranch");
        BuildingInDatt ??= Environment.GetEnvironmentVariable("BUILDINGINDATT");
        BuildOfficialBranch ??= Environment.GetEnvironmentVariable("_BuildOfficialBranch");
        BuildSignedWithPrsFlightCert ??= Environment.GetEnvironmentVariable("BUILD_SIGNED_WITH_PRS_FLIGHT_CERT");

        string? buildConfigFile = Environment.GetEnvironmentVariable("BUILD_CONFIG_FILE");
        if (InputBuildConfigs.IsNullOrEmpty() && string.IsNullOrEmpty(buildConfigFile) is false)
        {
            InputBuildConfigs = [buildConfigFile];
        }

        MakeDir ??= Environment.CurrentDirectory;
        if (string.IsNullOrWhiteSpace(MakeDirRelativeToBaseDir))
        {
            MakeDirRelativeToBaseDir = Utilities.GetRelativePath(MakeDir, SourceRoot);
        }
        
        MSEngSysActivityId ??= Environment.GetEnvironmentVariable("_MS_ENGSYS_ACTIVITY_ID");
        NTTreeBak ??= Environment.GetEnvironmentVariable("_NTTREE_BAK");
        OfficialBuildMachine = Environment.GetEnvironmentVariable("OFFICIAL_BUILD_MACHINE");
        OSBuildBranchConfig ??= Environment.GetEnvironmentVariable("OSBuildBranchConfig") ?? Path.Combine(SourceRoot, "build", "config");
        PRSSign ??= Environment.GetEnvironmentVariable("_PRS_SIGN");
        PublicRoot ??= Environment.GetEnvironmentVariable("Public_Root");
        RazzleDataPath ??= Environment.GetEnvironmentVariable("RazzleDataPath") ?? Path.Combine(SourceRoot, "data");
        RazzleToolPath ??= Environment.GetEnvironmentVariable("RazzleToolPath") ?? Path.Combine(SourceRoot, "tools");
        TempDirectory ??= Path.GetTempPath()?.TrimEnd('\\');
        ToolDefinitionsPath = Environment.GetEnvironmentVariable("ToolDefinitionsPath") ?? Path.Combine(OSBuildToolsRoot, "ToolDefinitions");
        UserDomain = EnvironmentHelper.GetUserDomainName();
        UserName = EnvironmentHelper.GetUserName();
        WBABranch ??= Environment.GetEnvironmentVariable("WBA_BRANCH");
        WBABuildBranch ??= Environment.GetEnvironmentVariable("WBA_BUILDBRANCH");
        WBABuildGuid ??= Environment.GetEnvironmentVariable("WBA_BUILDGUID");
        WBABuildPlatformGuid ??= Environment.GetEnvironmentVariable("WBA_BUILDPLATFORMGUID");
        WSDDelaySign ??= Environment.GetEnvironmentVariable("WSD_DELAYSIGN");
        NtTargetVersion ??= Environment.GetEnvironmentVariable("NT_TARGET_VERSION");
    }

    /// <summary>
    /// Initialize options composed of other basic options here with default values which:
    /// - are not marked with DefaultValue attribute due to additional logic required for initialization.
    /// - are not written to the response file and hence calculated on every invocation of signer if not set already.
    /// - no other options depend on them.
    /// </summary>
    private void SetDefaultValuesForUninitializedCompositeOptions()
    {
        if (RootPrefixes.IsNullOrEmpty())
        {
            List<string> prefixes = [ObjectRoot!, SourceRoot!, NTTree!, TempDirectory!, OSBuildToolsRoot!];
            if (!string.IsNullOrWhiteSpace(NTTreeBak))
            {
                prefixes.Add($"{NTTreeBak}.dep");
            }

            RootPrefixes = [.. prefixes];
        }

        SignInfoPublishRoots ??= [NTTree!, NTTreeBak!];

        // Consolidate file paths to search for strongname keys.
        if (!string.IsNullOrEmpty(PublicRoot) && KeyFileSearchPaths is null)
        {
            string publicRootOneCoreDirectory = Path.Combine(PublicRoot, "onecore");
            string publicRootOneCorePrivateDirectory = Path.Combine(publicRootOneCoreDirectory, "private");
            string publicRootOneCoreInternalDirectory = Path.Combine(publicRootOneCoreDirectory, "internal");
            string publicRootOneCoreUapInternalDirectory = Path.Combine(PublicRoot, "onecoreuap", "internal");
            string publicRootDesktopPrivateDirectory = Path.Combine(PublicRoot, "desktop", "private");
            string strongnamekeysFakeDirectory = Path.Combine("strongnamekeys", "fake");
            string sdkRefDirectory = Path.Combine("sdk", "ref");
            KeyFileSearchPaths =
            [
                Path.Combine(publicRootOneCorePrivateDirectory, strongnamekeysFakeDirectory),
                Path.Combine(publicRootOneCorePrivateDirectory, sdkRefDirectory, strongnamekeysFakeDirectory),
                Path.Combine(publicRootOneCoreInternalDirectory, strongnamekeysFakeDirectory),
                Path.Combine(publicRootOneCoreInternalDirectory, sdkRefDirectory, strongnamekeysFakeDirectory),
                Path.Combine(publicRootOneCoreUapInternalDirectory, strongnamekeysFakeDirectory),
                Path.Combine(publicRootOneCoreUapInternalDirectory, sdkRefDirectory, strongnamekeysFakeDirectory),
                Path.Combine(PublicRoot, "internal", strongnamekeysFakeDirectory),
                Path.Combine(publicRootDesktopPrivateDirectory, "inetsrv", "ref", strongnamekeysFakeDirectory),
                Path.Combine(publicRootDesktopPrivateDirectory, "net", "ref", strongnamekeysFakeDirectory),
                Path.Combine(publicRootDesktopPrivateDirectory, "sdktools", "ref", strongnamekeysFakeDirectory),
            ];
        }
    }

    /// <summary>
    /// Read build info from %OBJECT_ROOT%\%_BUILDALT% folder.
    /// This is particularly useful for prime builds where BuildGuid is not available and _BuildOfficialBranch env var value is set
    /// to a generic value of "WindowsBranch".
    /// </summary>
    private void ReadBuildInfoFromObjectRootBuildAlt()
    {
        try
        {
            if (!string.IsNullOrWhiteSpace(ObjectRoot) && !string.IsNullOrWhiteSpace(BuildAlt))
            {
                string objRootBuildAltPath = Path.Combine(ObjectRoot, BuildAlt);
                string adoBuildIdFilePath = Path.Combine(objRootBuildAltPath, GenericConstants.ADOBuildIdFileName);
                if (File.Exists(adoBuildIdFilePath))
                {
                    // Update ADO build id.
                    PrimeBuildId = RetryFileHelper.ReadAllText(adoBuildIdFilePath).Trim();

                    if (string.IsNullOrWhiteSpace(BuildOfficialBranch) || BuildOfficialBranch.EqualsIgnoreCase("WindowsBranch") ||
                        BuildOfficialBranch.EqualsIgnoreCase(LogConstants.Unknown))
                    {
                        UpdateBuildOfficialBranch(objRootBuildAltPath);
                    }
                }
            }
        }
        catch (Exception ex)
        {
            // Ignore errors as this is the best effort to read build info from files for telemetry.
            Log.WarningTelemetry($"{nameof(ReadBuildInfoFromObjectRootBuildAlt)} failed. Exception: {ex}");
        }
    }

    private void UpdateBuildOfficialBranch(string objRootBuildAltPath)
    {
        string bldBranchFilePath = Path.Combine(objRootBuildAltPath, GenericConstants.BranchFileName);
        if (File.Exists(bldBranchFilePath))
        {
            string[] lines = RetryFileHelper.ReadAllLines(bldBranchFilePath);
            foreach (string line in lines)
            {
                if (line.Contains("_BuildOfficialBranch=", StringComparison.OrdinalIgnoreCase))
                {
                    string? buildOfficialBranchName = line.Split('=').Last();
                    if (!string.IsNullOrWhiteSpace(buildOfficialBranchName))
                    {
                        BuildOfficialBranch = buildOfficialBranchName;
                    }
                }
                else if (line.Contains("_BUILDBRANCH=", StringComparison.OrdinalIgnoreCase))
                {
                    string? buildBranch = line.Split('=').Last();
                    if (!string.IsNullOrWhiteSpace(buildBranch))
                    {
                        BuildBranch = buildBranch;
                    }
                }
            }
        }
    }
}