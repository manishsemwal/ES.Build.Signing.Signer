// ---------------------------------------------------------------------------
// <copyright file="BootstrapCerts.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ---------------------------------------------------------------------------

// Ignore Spelling: Akv

namespace Microsoft.Internal.Windows.Build.Signing.CertInstallation;

using System.Security.Cryptography.X509Certificates;
using ES.Build.Signing.SignCertInstaller.Library.Types;
using ES.Build.Signing.Utilities;
using Microsoft.ApplicationInsights.Extensibility;
using Microsoft.Internal.Windows.Build.Signing.CertInstallation.Telemetry;
using Newtonsoft.Json;

/// <summary>
/// Command that verifies all needed certificate are installed and if missing installs them
/// </summary>
[Description("Loads the first available build configuration file specified in " + nameof(MergedConfigFiles) + " and calls SignCertInstaller to install certificates based on the config values." +
    "\r\nIf " + nameof(MaxWaitTime) + " is set, it will wait up to that number of seconds for a valid merged config file to appear." +
    "\r\nIf no merged config file is available, it will load a configuration from " + nameof(DefaultConfigFile))]
[VerbName("Install")]
public class BootstrapCerts : OptionsParser
{
    /// <summary>
    /// The minimum SignCertInstaller file version that supports /WhatIf.
    /// </summary>
    private const string MIN_SCI_VERSION_FOR_WHATIF_OPTION = "2.0.210618001";

    /// <summary>
    /// The osgwiki link to seek assistance at
    /// </summary>
    private const string OsgWiki = "https://www.osgwiki.com/wiki/Signing_Error_Troubleshooting";

    /// <summary>
    /// String matching last update token files.
    /// </summary>
    private const string TOKEN_FILE_EXPRESSION = "*.token";

    /// <summary>
    /// Default path to the directory containing last update tokens.
    /// </summary>
    private const string DEFAULT_LAST_UPDATE_TOKEN_FOLDER = "%OSBuildToolsRoot%\\.machinedata\\%_BuildArch%%_BuildType%\\signing\\tokens";

    /// <summary>
    /// Default path to the evidence directory containing last update tokens used for certificate installation.
    /// </summary>
    private const string DEFAULT_LAST_UPDATE_TOKEN_EVIDENCE_FOLDER = "%_NTTREE%\\evidence\\signing";

    /// <summary>
    /// The default retry milliseconds
    /// </summary>
    private const int DefaultRetryMilliseconds = 3000;

    /// <summary>
    /// String containing ToolDefinitionsPath
    /// </summary>
    private readonly string? TOOLDEFINITIONSPATH = Environment.GetEnvironmentVariable("ToolDefinitionsPath");

    /// <summary>
    /// Extension for tool definitions
    /// </summary>
    private const string TOOLDEFINITIONEXT = ".txt";

    /// <summary>
    /// The default retry timeout
    /// </summary>
    private TimeSpan DefaultRetryTimeout = TimeSpan.FromSeconds(30);

    /// <summary>
    /// List of alternate SCI paths to try
    /// </summary>
    private string[] FallbackInstallerPaths =
    [
        @"%THEWAYSDIR%\signcertinstaller\signcertinstaller.exe",
        @"%SIGNCERTINSTALLERDIR%\signcertinstaller.exe",
        @"%OSBuildToolsRoot%\signcertinstaller\signcertinstaller.exe",
        @"%OSBuildToolsRoot%\theways\signcertinstaller\signcertinstaller.exe",
        @"%OSBuildToolsRoot%\malkier\signcertinstaller.exe"
    ];

    /// <summary>
    /// The set of merged build configuration files to look for if none are specified on the command line.
    /// </summary>
    public static readonly string[] DefaultMergedConfigFiles = ["%BUILD_CONFIG_FILE%", "%OSBUILDTOOLSROOT%\\timebuild\\timebuild-merged.config", "%OBJECT_ROOT%\\%_BuildAlt%\\build-exe-merged.config"];

    #region Command line options

    /// <summary>
    /// The paths to one or more files that a complete build config can be read from.
    /// BootstrapCerts will wait up to the value of MaxWaitTime, if set, until one of these is found before attempting to install certificates.
    /// </summary>
    [Description("The paths to one or more files that a complete build config can be read from." +
        "\r\nBootstrapCerts will wait up to the value of MaxWaitTime, if set, until one of these is found before attempting to install certificates." +
        "Default values are: %BUILD_CONFIG_FILE%, %OSBUILDTOOLSROOT%\\timebuild\\timebuild-merged.config, and %OBJECT_ROOT%\\%_BuildAlt%\\build-exe-merged.config")]
    [DefaultValue(null)]
    [DisableEnvironmentVariableExpansion]
    [Aliases("configs", "cfg")]
    public string[] MergedConfigFiles { get; set; } = default!;

    /// <summary>
    /// Akv configuration keys to read from build config file.
    /// </summary>
    [Description("Akv configuration keys to read from build config file.")]
    [DefaultValue(null)]
    [Aliases("akvConfigNames")]
    [SplitOn(",")]
    public string[] BuildAkvConfigurationNames { get; set; } = default!;

    /// <summary>
    /// A default configuration file to use in IC scenarios or when a merged config is not expected.
    /// </summary>
    [Description("A default configuration file to use in IC scenarios or when a merged config is not expected." +
        "\r\nThe default value is %RazzleToolPath%\\build-default.config")]
    [DefaultValue("%RazzleToolPath%\\build-default.config")]
    [Aliases("def")]
    public string DefaultConfigFile { get; set; } = default!;

    /// <summary>
    /// A default configuration file to use in IC scenarios or when a merged config is not expected.
    /// </summary>
    [Description("The build config value name that contains the path to the akv configuration file." +
        "\r\nThe default value is signing.policy.akvconfiguration")]
    [DefaultValue(CommandLineBuilder.DefaultKeyVaultSetsConfigurationName)]
    [Aliases("acn")]
    public string AkvConfigurationName { get; set; } = default!;

    /// <summary>
    /// The maximum number of seconds to wait for a valid merged config file before reverting to the default config.
    /// </summary>
    [Description("The maximum number of seconds to wait for a valid merged config file before reverting to the default config." +
        "\r\nThe default value is '0', meaning that BootstrapCerts will attempt to run immediately with those configs already present.")]
    [DefaultValue(0)]
    [Aliases("wait", "w")]
    public int MaxWaitTime { get; set; }

    /// <summary>
    /// Gets the full file path to SignCertInstaller
    /// </summary>
    [Description("The full file path to SignCertInstaller.")]
    [DefaultValue(null)]
    public string? Installer { get; set; }

    /// <summary>
    /// Invokes SignCertInstaller in 'clean' mode, which removes certificates instead of installing them.
    /// </summary>
    [Description("Invokes SignCertInstaller in 'clean' mode, which removes certificates instead of installing them.")]
    [DefaultValue(false)]
    public bool Clean { get; set; }

    /// <summary>
    /// Writes the complete command that would call SignCertInstaller to Standard Out but does not call SignCertInstaller.
    /// </summary>
    [Description("Writes the complete command that would call SignCertInstaller to Standard Out but does not call SignCertInstaller.")]
    [DefaultValue(false)]
    public bool WhatIf { get; set; }

    /// <summary>
    /// A text file, in the same format as the build configuration files, that contains custom default values for BootstrapCerts.
    /// </summary>
    [Description("A text file, in the same format as the build configuration files, that contains custom default values for BootstrapCerts." +
        "\r\nIf supplied, the values in this file override the defaults from the application, but are overridden by anything on the actual command line.")]
    [DefaultValue(null)]
    [Aliases("uc")]
    public string? UserConfigFile { get; set; }

    /// <summary>
    /// Path to the directory containing last update tokens.
    /// </summary>
    [Description("Path to the directory containing last update tokens. This is hard-coded in SignCertInstaller")]
    [DefaultValue(null)]
    public string LastUpdateTokenFolderPath { get; set; } = default!;

    /// <summary>
    /// Path to the evidence directory containing last update tokens used for certificate installation.
    /// </summary>
    [Description("Path to the evidence directory containing last update tokens used for certificate installation.")]
    [DefaultValue(null)]
    public string LastUpdateTokenEvidenceFolderPath { get; set; } = default!;

    #endregion Command line options

    /// <summary>
    /// The telemetry context for the app.
    /// </summary>
    [NotAnOption]
    public ITelemetryContext Telemetry { get; set; } = default!;

    /// <summary>
    /// A telemetry summary to set before exiting.
    /// </summary>
    [NotAnOption]
    public BootstrapCertsSummary Summary { get; set; } = default!;

    /// <summary>
    /// Passes the command line arguments to OptionsParser for processing.
    /// Program flow happens in the Run() method.
    /// </summary>
    /// <param name="args">The command line arguments.</param>
    /// <returns>An integer exit code representing success or failure.</returns>
    public static int Main(string[] args)
    {
        Encoding oldOutputEncoding = Console.OutputEncoding;
        try
        {
            Console.OutputEncoding = Encoding.UTF8;
            int returnCode = Run<BootstrapCerts>(args);
            return returnCode;
        }
        finally
        {
            Console.OutputEncoding = oldOutputEncoding;
        }
    }

    /// <summary>
    /// Main program flow for the application.
    /// </summary>
    protected override int Run()
    {
        // Set up logging and telemetry
        TelemetryConfiguration configuration = new() { ConnectionString = Constants.TelemetryConnectionString };
        EventTypes eventTypes = EventTypes.NotVerbose | (Verbose ? EventTypes.Verbose : EventTypes.None);

        using ITelemetryContext telemetry = TelemetryFactory.CreateTelemetryContext(new BootstrapCertsWorkflow(), new BootstrapCertsService(), [
            ApplicationInsightsLogger.BuildConstructor(configuration, eventTypes),
        ]);

        Telemetry = telemetry;
        using ITelemetryWatcher w = Telemetry.WatchMethod([new KVP("CommandLine", string.Empty)]);

        // Get build logging
        InitializeBuildLogging();

        bool writeEvidence = false;
        DateTime currentTime = DateTime.Now;
        try
        {
            // To be able to use toolpath definitions we need to set them as environment variables
            SetEnvironmentVariablesNeededForSCI();

            // Attempt to use user provided SCI path
            string userInstaller = Installer;
            Installer = SanitizeFilePath(Installer);
            if (string.IsNullOrWhiteSpace(Installer) || !File.Exists(Installer))
            {
                Telemetry.Warning($"⚠️ User provided null or invalid installer path: {userInstaller ?? "Undefined"}. BootstrapCerts will attempt to use fallback paths",
                [
                    new KVP("Installer", Installer)
                ]);

                // Get installer from fallback paths when it is not passed as an argument.
                Installer = GetInstallerPath();

                Telemetry.Info("BootstrapCerts will use the following installer from fallback paths",
                [
                    new KVP("Installer", Installer)
                ]);
            }

            // Set the %CertInstallStatus% variable on the machine, process user options, and load the build config.
            // If there's an error at any of these steps, or we don't need to install certs, a Summary object will be created and we can exit.
            BuildConfig config = default!;
            Action[] preparatorySteps = [FinalizeSettings, new Action(() => config = ProcessBuildConfig())];
            foreach (Action step in preparatorySteps)
            {
                step();
                if (Summary is not null)
                {
                    return Summary.ReturnCode;
                }
            }

            //Skip writing evidence when running on IC machines
            writeEvidence = config.TryGetConfig("release.includesbom", string.Empty).Equals("1") &&
               (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("OFFICIAL_BUILD_MACHINE")) ||
               !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("PCV_MACHINE")));

            // We cannot run SCI in SSC with the build-default.config, so stop
            if (config.ConfigFile.EndsWith(Constants.BuildDefaultConfigFileName, StringComparison.OrdinalIgnoreCase) &&
                Environment.UserDomainName.Equals(Constants.SecureEnvironmentDomainName, StringComparison.OrdinalIgnoreCase))
            {
                Telemetry.Info("Skipping SCI Call, running in SSC Environment with build-default.config",
                [
                    new KVP("ConfigFile", config.ConfigFile)
                ]);
                Summary = new BootstrapCertsSummary(ExitReason.SCC_CantRunSCIWithDefaultConfig, (int)ExitReason.SCC_CantRunSCIWithDefaultConfig);

                return Summary.ReturnCode;
            }
            // Check if "secretservice.policy.akvconfiguration" is set before calling SCI
            if (!AkvConfigurationName.EqualsIgnoreCase(CommandLineBuilder.DefaultKeyVaultSetsConfigurationName) &&
                string.IsNullOrEmpty(config.TryGetConfig(AkvConfigurationName, string.Empty)))
            {
                Telemetry.Info($"Skipping call to SignCertInstaller as {AkvConfigurationName} is not set");
                Summary = new BootstrapCertsSummary(ExitReason.SCI_Skipped, (int)ExitReason.SCI_Skipped);

                return Summary.ReturnCode;
            }
            // Build the command line
            string args = new CommandLineBuilder(config, AkvConfigurationName, BuildAkvConfigurationNames).GetOptions() + (Clean ? @" /clean" : string.Empty);
            Telemetry.Info("SignCertInstallerArgs", args);

            // This is temporary code to test a theory -- remove once we have a definitive answer
            if (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("BUILDINGINDATT")))
            {
                Telemetry.Info("BUILDINGINDATT", "defined");
            }

            // Call SignCertInstaller (or write to the console if we're in WhatIf mode)
            int returnCode = CallSCI(args);

            Summary = new BootstrapCertsSummary(returnCode == ExitCode_Success ? ExitReason.Success : ExitReason.SCI_Error, returnCode);
        }
        catch (Exception ex)
        {
            if (ex is BuildConfigurationException)
            {
                Summary = new BootstrapCertsSummary(ExitReason.InvalidBuildConfig, (int)ExitReason.InvalidBuildConfig);
                Console.Error.WriteLine($"🛑 Failed to successfully bootstrap signing certificates: {ex.Message}");
            }

            if (ex.Message.Contains("System.BadImageFormatException"))
            {
                Summary = new BootstrapCertsSummary(ExitReason.BadImageFormat, (int)ExitReason.BadImageFormat);
                Console.Error.WriteLine($"🛑 Please see {OsgWiki}#.22Failed_to_successfully_bootstrap_signing_certificates.22_during_Razzle_startup_.28System.BadImageFormatException_in_SignCertInstaller.29 for assistance");
            }

            if (Summary is null)
            {
                Summary = new BootstrapCertsSummary(ExitReason.SCI_Error, ExitCode_UnhandledException);
            }

            string outPrefix = Summary.ReturnCode switch
            {
                0 => "✅",
                -2 => "⚠️",
                _ => "🛑"
            };

            Console.Error.WriteLine($"{outPrefix} BootstrapCerts exited with exitCode: {Summary.ReturnCode}. SessionId: {Telemetry.Workflow.TelemetryGuid}, {ex.Message}");

            Telemetry.Failed(ex);
            return Summary.ReturnCode;
        }
        finally
        {
            if (writeEvidence)
            {
                WriteEvidence(currentTime);
            }
            Telemetry.Summary(Summary);
        }
        return Summary.ReturnCode;
    }

    #region ProgramFlow

    /// <summary>
    /// Loads any settings specified in a user config file and sets remaining defaults.
    /// </summary>
    public void FinalizeSettings()
    {
        using ITelemetryWatcher? w = Telemetry.WatchMethod();

        // Apply user-supplied defaults if defined. These will overwrite values from app defaults.
        if (UserConfigFile is not null)
        {
            string sanitizedConfigPath = SanitizeFilePath(UserConfigFile);
            Telemetry.Info("Loading user config", "ConfigFile", sanitizedConfigPath);
            try
            {
                // Get the list of properties that were not set on the command line
                List<PropertyInfo> props = GetType().GetProperties().Where(p => !IsGivenOption(p.Name)).ToList();

                // Load them from the config file
                LoadPropsFromConfigFile(new BuildConfig(sanitizedConfigPath), props);
            }
            catch (Exception ex)
            {
                Telemetry.Failed(ex, "File", sanitizedConfigPath);
                Summary = new BootstrapCertsSummary(ExitReason.InvalidUserConfig, (int)ExitReason.InvalidUserConfig);
                throw;
            }
        }

        // Apply default set of merged configs if not already defined
        MergedConfigFiles ??= DefaultMergedConfigFiles;
        Telemetry.Info("FinalizedSettings",
        [
            new KVP("MergedConfigFiles", string.Join(", ", MergedConfigFiles)),
            new KVP("DefaultConfigFile", DefaultConfigFile),
            new KVP("MaxWaitTime", MaxWaitTime.ToString()),
            new KVP("Installer", Installer.ToString()),
            new KVP("Clean", Clean.ToString()),
            new KVP("WhatIf", WhatIf.ToString())
        ]);
    }

    /// <summary>
    /// Loads the best available build configuration file.
    /// If the configuration includes the NoSigning policy, exits.
    /// </summary>
    /// <returns>A BuildConfig object that represents the configuration file.</returns>
    public BuildConfig ProcessBuildConfig()
    {
        using ITelemetryWatcher w = Telemetry.WatchMethod();
        BuildConfig config;
        try
        {
            config = ConfigLoader.GetBuildConfig(MergedConfigFiles, DefaultConfigFile, MaxWaitTime, Telemetry, out List<KVP> warning);
            if (warning.Any())
            {
                Telemetry.Warning(warning);
            }

            // Send values from build config to help trace configuration errors (this is non-nullable because Where defaults to an empty collection)
            IEnumerable<KVPnn> relevantConfigValues = config.Where(k => k.Key.StartsWith("Signing", StringComparison.OrdinalIgnoreCase));
            Telemetry.Info("Relevant values", relevantConfigValues);
        }
        catch (BuildConfigurationException ex)
        {
            Telemetry.Failed(ex);
            Summary = new BootstrapCertsSummary(ExitReason.NoValidBuildConfig, (int)ExitReason.NoValidBuildConfig);
            throw;
        }

        // If we don't need to sign anything we can exit here
        if (config.TryGetConfig("signing.policy.name", "none")?.EqualsIgnoreCase("NoSigning") ?? false && !Clean)
        {
            Summary = new BootstrapCertsSummary(ExitReason.PolicyNoSigning, ExitCode_Success);
        }

        return config;
    }

    /// <summary>
    /// Calls SignCertInstaller with the supplied arguments unless in WhatIf mode, reads the result, updates the machine environment, and exits.
    /// </summary>
    /// <param name="args">The arguments to call SignCertInstaller with.</param>
    /// <returns>An integer result code.</returns>
    public int CallSCI(string args)
    {
        using ITelemetryWatcher w = Telemetry.WatchMethod() ?? default!;

        // If we're in WhatIf mode, and using an old version of SignCertInstaller, write the command to console and exit
        if (WhatIf && Telemetry is not null && Installer is not null && !string.IsNullOrWhiteSpace(Installer))
        {
            Telemetry.Verbose("BootstrapCerts in WhatIf mode");

            string? installerVersion = FileVersionInfo.GetVersionInfo(Installer).ProductVersion;
            Telemetry.Verbose("Installer", "version", installerVersion ?? "null");

            if (string.IsNullOrWhiteSpace(installerVersion) || !IsCurrentWith(MIN_SCI_VERSION_FOR_WHATIF_OPTION, installerVersion))
            {
                var reason = Clean ? ExitReason.CleanSuccess : ExitReason.Success;
                Summary = new BootstrapCertsSummary(reason, ExitCode_Success);
                Console.WriteLine("❓ BootstrapCerts would have executed the following command line:");
                Console.WriteLine($"❓ {Installer} {args}");
                return 0;
            }
        }

        // Pass WhatIf and Verbose options through to SignCertInstaller if set
        args = (WhatIf) ? $"{args} /WhatIf" : args;
        args = (Verbose) ? $"{args} /Verbose" : args;
        args = (File.Exists(Installer)) ? $"{args} /SelfBinaryPath={Installer}" : args;

        // Shell out to SignCertInstaller and capture the output
        Telemetry.Info("Calling SignCertInstaller", [
            new KVP("Arguments", args)
        ]);

        using var proc = new Process()
        {
            StartInfo = new ProcessStartInfo()
            {
                FileName = Installer,
                Arguments = args,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false
            }
        };

        StringBuilder stdOut = new(), stdErr = new();
        proc.OutputDataReceived += new DataReceivedEventHandler((obj, e) =>
        {
            // don't write empty lines
            if (!string.IsNullOrEmpty(e.Data))
            {
                Console.WriteLine(e.Data);
            }
            stdOut.AppendLine(e.Data);
        });
        proc.ErrorDataReceived += new DataReceivedEventHandler((obj, e) =>
        {
            // don't write empty lines
            if (!string.IsNullOrEmpty(e.Data))
            {
                Console.Error.WriteLine(e.Data);
            }
            stdErr.AppendLine(e.Data);
        });

        proc.Start();
        proc.BeginOutputReadLine();
        proc.BeginErrorReadLine();
        proc.WaitForExit();

        switch (proc.ExitCode)
        {
            case 0:
                var reason = Clean ? ExitReason.CleanSuccess : ExitReason.Success;
                Summary = new BootstrapCertsSummary(reason, ExitCode_Success);
                break;

            case -2:
                Telemetry?.Failed("Ran without elevation");
                Summary = new BootstrapCertsSummary(ExitReason.ErrorNotElevated, (int)ExitReason.ErrorNotElevated);
                break;

            default:
                Telemetry?.Failed("SCI returned failure",
                [
                    new KVP("ReturnCode", proc.ExitCode.ToString()),
                    new KVP("CommandString", proc.StartInfo.Arguments),
                    new KVP("StandardError", string.Join("\r\n", stdErr.ToString())),
                    new KVP("StandardOut", string.Join("\r\n", stdOut.ToString()))
                ]);
                Summary = new BootstrapCertsSummary(ExitReason.SCI_Error, proc.ExitCode);
                Logger.LogError("SignCertInstaller failed to install certificates.");
                break;
        }

        return proc.ExitCode;
    }

    #endregion ProgramFlow

    #region Helper Methods

    /// <summary>
    /// Initializes the tool logger
    /// </summary>
    public void InitializeBuildLogging()
    {
        ToolsLogger logger = ToolsLogger.SetupLogHandler(RootActivity, nameof(BootstrapCerts));
        logger.SetConsoleLogLevel(Verbose ? LogEntry.LoggingLevel.Verbose : LogEntry.LoggingLevel.Information);
    }

    /// <summary>
    /// Loads selected properties from a BuildConfig object if defined.
    /// </summary>
    /// <param name="config">The BuildConfig object to read from.</param>
    /// <param name="props">The properties to set.</param>
    public void LoadPropsFromConfigFile(BuildConfig config, List<PropertyInfo> props)
    {
        var pairs = new List<KVP>();
        foreach (var prop in props)
        {
            object? val = prop.PropertyType == typeof(string[]) ? config.TryGetConfigValueSet(prop.Name, ',') : config.TryGetConfig(prop.Name, null);
            pairs.Add(new KVP(prop.Name, (val is string[]) ? string.Join(", ", val) : val as string ?? string.Empty));
            prop.SetValue(this, val);
        }
        if (Telemetry is not null) // This check needed for some unit tests
        {
            Telemetry.Info("PropsLoadedFromConfigFile", pairs);
        }
    }

    /// <summary>
    /// Compares two version numbers consisting of numerals and periods.
    /// </summary>
    /// <param name="minVersion">The base version number</param>
    /// <param name="versionToCompare">The version you are comparing</param>
    /// <returns>true if versionToCompare is equal or greater than baseVersion</returns>
    public static bool IsCurrentWith(string minVersion, string versionToCompare, ITelemetryContext? telemetry = null)
    {
        telemetry?.Verbose("Checking version against minimum");

        try
        {
            string[] a = minVersion.Split("."), b = versionToCompare.Split(".");
            int maxSegments = Math.Max(a.Length, b.Length);
            for (int i = 0; i < maxSegments; i++)
            {
                if (i == b.Length)
                {
                    return false;
                }

                if (i == a.Length)
                {
                    return true;
                }

                int aValue = int.Parse(a[i]);
                int bValue = int.Parse(b[i]);
                if (aValue == bValue)
                {
                    continue;
                }

                return aValue < bValue;
            }
            return true;
        }
        catch (Exception)
        {
            telemetry?.Warning("InvalidSCIVersionNumber", "Version", versionToCompare);
            Console.Error.WriteLine($"⚠️ SignCertInstaller version {versionToCompare} does not match expected format of dot-separated integers.");
            return false;
        }
    }

    internal void WriteEvidence(DateTime time)
    {
        using ITelemetryWatcher w = Telemetry.WatchMethod(
        [
            new KVP("EvidenceTime", time.ToString())
        ]);

        // Writing evidence files used for certificate installation.
        try
        {
            LastUpdateTokenFolderPath = string.IsNullOrEmpty(LastUpdateTokenFolderPath) ? DEFAULT_LAST_UPDATE_TOKEN_FOLDER : LastUpdateTokenFolderPath;
            LastUpdateTokenFolderPath = SanitizeFilePath(LastUpdateTokenFolderPath);

            if (Directory.Exists(LastUpdateTokenFolderPath))
            {
                // Filter tokens that were created or updated by this call to bootstrapcerts.
                List<string> tokensToCopy = Directory.GetFiles(LastUpdateTokenFolderPath, TOKEN_FILE_EXPRESSION, SearchOption.TopDirectoryOnly)
                    .Where(file => File.GetLastWriteTime(file) > time)
                    .ToList();

                if (tokensToCopy.Count > 0)
                {
                    LastUpdateTokenEvidenceFolderPath = string.IsNullOrEmpty(LastUpdateTokenEvidenceFolderPath) ? DEFAULT_LAST_UPDATE_TOKEN_EVIDENCE_FOLDER : LastUpdateTokenEvidenceFolderPath;
                    LastUpdateTokenEvidenceFolderPath = SanitizeFilePath(LastUpdateTokenEvidenceFolderPath);
                    Console.Error.WriteLine($"✏️ Writing certificate evidence to {LastUpdateTokenEvidenceFolderPath}");

                    Directory.CreateDirectory(LastUpdateTokenEvidenceFolderPath);

                    foreach (string lastUpdateTokenFilePath in tokensToCopy)
                    {
                        string lastUpdateEvidencePath = lastUpdateTokenFilePath.Replace(LastUpdateTokenFolderPath, LastUpdateTokenEvidenceFolderPath);
                        if (File.Exists(lastUpdateEvidencePath) is true)
                        {
                            Telemetry.Info("Skipping copying last update token, output already exists",
                            [
                                new KVP("FilePath", lastUpdateEvidencePath),
                            ]);
                        }
                        else
                        {
                            RetryHelper.Retry(DefaultRetryTimeout, DefaultRetryMilliseconds, () => File.Copy(lastUpdateTokenFilePath, lastUpdateEvidencePath, true));

                            Telemetry.Info("Copied last update token to evidence",
                            [
                                new KVP("FilePath", lastUpdateEvidencePath),
                            ]);
                        }

                        // try to parse the file
                        LastUpdateToken? lastUpdateToken = null;
                        try
                        {
                            lastUpdateToken = JsonConvert.DeserializeObject<LastUpdateToken>(File.ReadAllText(lastUpdateTokenFilePath));
                            if (lastUpdateEvidencePath is null)
                            {
                                throw new JsonSerializationException($"Could not parse Json into type {nameof(LastUpdateToken)}");
                            }
                        }
                        catch (Exception ex)
                        {
                            Telemetry.Warning("Failed to parse token file", ex, [
                                new KVP("FilePath", lastUpdateTokenFilePath),
                            ]);
                            return;
                        }

                        StoreLocation storeLocation = lastUpdateToken.StoreLocation;
                        string? storeName = lastUpdateToken.StoreName ?? "My";

                        Parallel.ForEach(lastUpdateToken.CertNameThumbprints, kvp =>
                        {
                            using ITelemetryWatcher w = Telemetry.WatchOperation("WriteEvidenceForCertificate",
                            [
                                new KVP("CertificateName", kvp.Key),
                                new KVP("Thumbprint", kvp.Value),
                            ]);

                            string certNiceName = kvp.Key;
                            string thumbprint = kvp.Value;
                            string location = storeLocation is StoreLocation.CurrentUser ? "-user" : string.Empty;
                            string certUtilArgs = $"{location} -silent -v -unicode -store {storeName} {thumbprint}";
                            string certUtilCommand = "certutil";

                            string certUtilFileName = $"{thumbprint}.certutil";
                            string certUtilFilePath = Path.Combine(LastUpdateTokenEvidenceFolderPath, certUtilFileName);

                            if (File.Exists(certUtilFilePath) is true)
                            {
                                Telemetry.Info("Skipping CertUtil, output already exists",
                                [
                                    new KVP("Thumbprint", thumbprint),
                                    new KVP("CertName", certNiceName),
                                    new KVP("StoreLocation", lastUpdateToken.StoreLocation.ToString()),
                                    new KVP("StoreName", lastUpdateToken.StoreName ?? "<Null>"),
                                    new KVP("FilePath", certUtilFilePath),
                                ]);
                                return;
                            }

                            ProcessHelperResult? result = null;
                            try
                            {
                                using ITelemetryWatcher o = Telemetry.WatchOperation("CallCertUtil",
                                [
                                    new KVP("CertificateName", kvp.Key),
                                    new KVP("Thumbprint", kvp.Value),
                                    new KVP("CertUtilCommand", $"{certUtilCommand} {certUtilArgs}"),
                                ]);

                                ProcessHelper process = new(Telemetry);
                                result = process.Execute(TimeSpan.FromSeconds(120), certUtilCommand, certUtilArgs);

                                Telemetry.Info("CertUtil Result",
                                [
                                    new KVP("Thumbprint", thumbprint),
                                    new KVP("CertName", certNiceName),
                                    new KVP("StoreLocation", lastUpdateToken.StoreLocation.ToString()),
                                    new KVP("StoreName", lastUpdateToken.StoreName ?? "<Null>"),
                                    new KVP("ReturnCode", ((int)result.ReturnCode).ToString()),
                                    new KVP("First10Lines", string.Join(Environment.NewLine, result.AllStandardOutputLines.Take(10))),
                                    new KVP("Last10Lines", string.Join(Environment.NewLine, result.AllStandardOutputLines.TakeLast(10))),
                                ]);
                            }
                            catch (Exception ex)
                            {
                                Telemetry.Warning("Unexpected failure when running CertUtil", ex,
                                [
                                    new KVP("Thumbprint", thumbprint),
                                    new KVP("CertName", certNiceName),
                                    new KVP("StoreLocation", lastUpdateToken.StoreLocation.ToString()),
                                    new KVP("StoreName", lastUpdateToken.StoreName ?? "<Null>"),
                                ]);
                                return;
                            }

                            if (result.Succeeded)
                            {
                                RetryHelper.Retry(DefaultRetryTimeout, DefaultRetryMilliseconds, () => File.WriteAllLines(certUtilFilePath, result.AllStandardOutputLines));

                                Telemetry.Info("Wrote Certificate Evidence", [
                                    new KVP("Thumbprint", thumbprint),
                                    new KVP("CertName", certNiceName),
                                    new KVP("StoreLocation", lastUpdateToken.StoreName.ToString()),
                                    new KVP("StoreName", lastUpdateToken.StoreName ?? "<Null>"),
                                    new KVP("FilePath", certUtilFilePath),
                                ]);
                            }
                        });
                    }
                }
            }
            else
            {
                Telemetry.Info("Could not write evidence as TokenFolderPath was not found",
                [
                    new KVP("LastUpdateTokenFolderPath", LastUpdateTokenFolderPath),
                    new KVP("LastUpdateTokenEvidenceFolderPath", LastUpdateTokenEvidenceFolderPath)
                ]);
            }
        }
        catch (Exception ex) when (
            ex is IOException
            || ex is ArgumentException
            || ex is NotSupportedException
            || ex is UnauthorizedAccessException
        )
        {
            Telemetry.Failed("Failed when creating evidence",
            [
                new KVP("LastUpdateTokenFolderPath", LastUpdateTokenFolderPath),
                new KVP("LastUpdateTokenEvidenceFolderPath", LastUpdateTokenEvidenceFolderPath),
                new KVP("Error", ex.Message)
            ]);

            //Reset summary only when we don't have other critical errors.
            if (Summary.IsSuccess)
            {
                Summary = new BootstrapCertsSummary(ExitReason.FailedEvidenceCreation, (int)ExitReason.FailedEvidenceCreation);
            }
        }
    }

    /// <summary>
    /// Sets needed toolpath definitions as environment variables
    /// </summary>
    private void SetEnvironmentVariablesNeededForSCI()
    {
        string[] ToolPathDefinitionsForSCI = [
            "THEWAYSDIR",
            "SIGNCERTINSTALLERDIR",
            "SIGNCERTINSTALLER_KEYSETDIR",
            "SIGNCERTINSTALLER_SCAASDIR",
            "SCAAS_SECRETSDIR",
        ];

        foreach (string tool in ToolPathDefinitionsForSCI)
        {
            string toolPathDef = LongPath.Combine(TOOLDEFINITIONSPATH ?? "", $"{tool}{TOOLDEFINITIONEXT}");
            if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(tool)) && File.Exists(toolPathDef))
            {
                string toolPath = File.ReadAllText(toolPathDef);
                if (string.IsNullOrEmpty(toolPath))
                {
                    Telemetry.Warning("ToolPath exists, but is empty", "ToolPath", tool);
                }
                else
                {
                    Environment.SetEnvironmentVariable(tool, Environment.ExpandEnvironmentVariables(toolPath));
                }
            }
            else
            {
                Telemetry.Warning("ToolPath does not exist", "ToolPath", tool);
            }
        }
    }

    /// <summary>
    /// Loop through fall-back paths
    /// </summary>
    private string GetInstallerPath()
    {
        var expandedPaths = new List<string>();

        foreach (string fallbackPath in FallbackInstallerPaths)
        {
            string combinedPath = Path.Combine(Environment.ExpandEnvironmentVariables(fallbackPath));

            if (File.Exists(combinedPath))
            {
                return combinedPath;
            }
            expandedPaths.Add(combinedPath);
        }

        var attemptedPaths = string.Join("\n", expandedPaths);

        var ex = new FileNotFoundException($"BootstrapCerts failed to find a valid SCI path from available fall-backs:\n{attemptedPaths}");
        Telemetry.Failed(ex, "Files", attemptedPaths);
        Console.Error.WriteLine($"🛑 Please see {OsgWiki}#SignCertInstaller_was_not_found for assistance");
        Summary = new BootstrapCertsSummary(ExitReason.SCI_NotFound, (int)ExitReason.SCI_NotFound);
        throw ex;
    }

    private string SanitizeFilePath(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return path;
        }

        string expandedPath = Environment.ExpandEnvironmentVariables(path);
        char[] invalidPathChars = Path.GetInvalidPathChars();
        char[] customInvalidChars = new char[invalidPathChars.Length + 1];

        // Copy the characters from Path.GetInvalidPathChars()
        Array.Copy(invalidPathChars, customInvalidChars, invalidPathChars.Length);

        // Add the '\"' char because for some reason it isn't included in Path.GetInvalidPathChars()
        customInvalidChars[customInvalidChars.Length - 1] = '\"';

        // return string with illegal characters removed
        return string.Join("", expandedPath.Split(customInvalidChars));
    }

    #endregion Helper Methods
}