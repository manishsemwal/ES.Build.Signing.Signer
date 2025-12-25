// <copyright file="AuthenticodeSignCommand.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

// Ignore Spelling: Authenticode Eku Signinfo

namespace ES.Build.Signing.Library;

using System.ComponentModel;
using System.Diagnostics;

/// <summary>
/// Command line options to perform authenticode signing.
/// </summary>
[Description("Authenticode signs the specified files using the specified scenario.")]
[VerbName("authenticode")]
[SupportSpaceAsOptionValueSeparator]
public class AuthenticodeSignCommand : TelemetryOptionsBase
{
    /// <summary>
    /// The actual list of files to sign.
    /// </summary>
    private readonly List<FileMetadata> FilesToSign = [];

    /// <summary>
    /// Gets or sets a value indicating whether to time stamp while signing.
    /// </summary>
    [Description("Adds time stamp while signing.")]
    [DefaultValue(false)]
    [Aliases("TimeStamp")]
    public bool AddTimeStamp { get; set; }

    /// <summary>
    /// Gets or sets the type of the algorithm.
    /// </summary>
    [Description("The algorithm type to override the default value with. Defaults are application configuration specified.")]
    [DefaultValue(null)]
    [Aliases("alg")]
    public string? AlgorithmType { get; set; }

    /// <summary>
    /// Gets or sets the architecture.
    /// </summary>
    [Description("The architecture to override the default value with. Defaults to environment configuration.")]
    [DefaultValue(null)]
    [Aliases("arch")]
    public string? Architecture { get; set; }

    /// <summary>
    /// Gets or sets the binary id used in signing commands.
    /// </summary>
    [Description("Binary Id used in signing commands.")]
    [DefaultValue(null)]
    public string? BinaryId { get; set; }

    /// <summary>
    /// Gets or sets the certificate root.
    /// </summary>
    [Description("The certificate root to override the default value with. Defaults are application configuration specified.")]
    [DefaultValue(null)]
    [Aliases("root")]
    public string? CertificateRoot { get; set; }

    /// <summary>
    /// Gets or sets the type of the EKU.
    /// </summary>
    [Description("The EKU type to override the default value with. Defaults are application configuration specified.")]
    [DefaultValue(null)]
    [Aliases("eku")]
    public string? EkuType { get; set; }

    /// <summary>
    /// Gets or sets the files to sign.
    /// </summary>
    [Description("The files to sign, or input files if the /InputFile or /i option is true.")]
    [Aliases(OptionsConstants.FilesOption)]
    [Category(OptionsConstants.SummaryEvent)]
    public string[]? Files { get; set; }

    /// <summary>
    /// Gets or sets the type of the hash.
    /// </summary>
    [Description("The hash type to override the default value with. Defaults are application configuration specified.")]
    [DefaultValue(null)]
    [Aliases("hash")]
    [Category(OptionsConstants.SummaryEvent)]
    public string? HashType { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the files are input files whose contents should be consumed instead.
    /// </summary>
    [Description("If this is specified, the files provided in the files option contain the list of files to be signed, one per line. These files should not be signed themselves.")]
    [DefaultValue(false)]
    [Aliases(OptionsConstants.InputFileOption)]
    [Category(OptionsConstants.SummaryEvent)]
    public bool InputFile { get; set; }

    /// <summary>
    /// Gets or sets the name of the scenario to retrieve certificates for.
    /// </summary>
    /// <remarks>
    /// THIS IS A CRITICAL SUMMARY EVENT, DO NOT REMOVE CATEGORY
    /// </remarks>
    [Description("The name of the scenario to sign the files with.")]
    [DefaultValue(null)]
    [Aliases(OptionsConstants.ScenarioOption)]
    [Category(OptionsConstants.SummaryEvent)]
    public string? ScenarioName { get; set; }

    /// <summary>
    /// Gets or sets the type of the signing to perform.
    /// </summary>
    [Description("The type of signing to perform. Defaults to environment configuration.")]
    [DefaultValue(null)]
    [Aliases(OptionsConstants.SigningTypeOption)]
    [Category(OptionsConstants.SummaryEvent)]
    public string? SigningType { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether to skip marker checks in generated signature.
    /// </summary>
    [Description("Skips marker checks in generated signature.")]
    [DefaultValue(false)]
    public bool SkipMarkerChecks { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether to skip sign info generation.
    /// </summary>
    [Description("Disable .signinfo metadata file generation.")]
    [DefaultValue(false)]
    [Aliases("nosigninfo")]
    public bool SkipSigninfoGeneration { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether to skip test signing.
    /// </summary>
    [Description("Skips test signing.")]
    [DefaultValue(false)]
    public bool SkipTest { get; set; }

    /// <summary>
    /// This is the method that gets called once arguments are fully parsed.
    /// </summary>
    /// <returns>The exit code for the command - zero is success.</returns>
    protected override int Run()
    {
        Initialize(nameof(AuthenticodeSignCommand));
        using ITelemetryWatcher w = WatchRun();

        int returnCode = RunCommand();
        return LogTelemetrySummary(nameof(AuthenticodeSignCommand), exitCode: returnCode);
    }

    /// <summary>
    /// This is the method that gets called once arguments are fully parsed and Initialize() & WatchRun() have already done their work.
    /// </summary>
    /// <returns>The exit code for the command - zero is success.</returns>
    internal int RunCommand()
    {
        int returnCode = default;
        try
        {
            bool name = !string.IsNullOrWhiteSpace(ScenarioName);
            bool overrides = !string.IsNullOrWhiteSpace(EkuType) && !string.IsNullOrWhiteSpace(AlgorithmType) && !string.IsNullOrWhiteSpace(HashType);
            if ((overrides && name) || (!overrides && !name))
            {
                Log.Error(ErrorCodes.UnsupportedOptions, "Specify EITHER scenario name, or ALL THREE of EKU type, algorithm type, and hash type. Specifying both or none is not supported.");
                returnCode = (int)ErrorCodes.UnsupportedOptions;
            }
            else
            {
                ScenarioDescription? description = null;
                if (name && ScenarioName is not null)
                {
                    description = new ScenarioDescription(ScenarioName);
                }
                else
                {
                    if (AlgorithmType is null)
                    {
                        Log.Error(ErrorCodes.UnsupportedOptions, $"Cannot {nameof(RunCommand)}. Expected {nameof(AlgorithmType)}, but it was null");
                        returnCode = ExitCode_InvalidArgumentValue;
                    }
                    else if (HashType is null)
                    {
                        Log.Error(ErrorCodes.UnsupportedOptions, $"Cannot {nameof(RunCommand)}. Expected {nameof(HashType)}, but it was null");
                        returnCode = ExitCode_InvalidArgumentValue;
                    }
                    else
                    {
                        AlgorithmType algorithmType = (AlgorithmType)Enum.Parse(typeof(AlgorithmType), AlgorithmType, ignoreCase: true);
                        HashType hashType = (HashType)Enum.Parse(typeof(HashType), HashType, ignoreCase: true);

                        if (EkuType is null)
                        {
                            Log.Error(ErrorCodes.UnsupportedOptions, $"Cannot {nameof(RunCommand)}. Expected {nameof(EkuType)}, but it was null");
                            returnCode = ExitCode_InvalidArgumentValue;
                        }
                        else
                        {
                            description = new ScenarioDescription(EkuType, algorithmType, hashType);
                        }
                    }
                }

                if (description is not null)
                {
                    description.TimeStamp = AddTimeStamp;
                    description.CertificateRoot = CertificateRoot;
                    description.Architecture = Architecture;
                    description.SkipTest = SkipTest;
                    description.SkipMarkerChecks = SkipMarkerChecks;
                    description.BinaryId = BinaryId;
                    description.SkipSignInfoGeneration = SkipSigninfoGeneration;

                    returnCode = Sign(description) ? ExitCode_Success : (int)ErrorCodes.AuthenticodeSignError;
                }

                if (returnCode != ExitCode_Success)
                {
                    Log.Error(Log.LoggedError ? Log.LastErrorCode : ErrorCodes.AuthenticodeSignError, $"Signer.exe failed to sign files. Please see {LogConstants.SigningSelfhelpWiki} for help.");
                }
            }
        }
        catch (CertificateException e)
        {
            Log.Error(ErrorCodes.CertificateMissing, $"Certificate missing exception when running command {nameof(AuthenticodeSignCommand)}");
            Log.Exception(ErrorCodes.CertificateMissing, e);
            returnCode = (int)ErrorCodes.CertificateMissing;
        }
        catch (Exception e)
        {
            Log.Error(ErrorCodes.UnhandledException, $"Unhandled exception when running command {nameof(AuthenticodeSignCommand)}");
            Log.Exception(ErrorCodes.UnhandledException, e);
            returnCode = (int)ErrorCodes.UnhandledException;
        }

        Log.Info($"Signer.exe {nameof(AuthenticodeSignCommand)} will return exit code '{returnCode}' for files '{string.Join(";", FilesToSign.Select(f => f?.FileName))}'.");
        return returnCode;
    }

    /// <summary>
    /// Signs the files according to the scenario description.
    /// </summary>
    /// <param name="description">The scenario description.</param>
    /// <returns>True if the signing was successful, false otherwise.</returns>
    protected virtual bool Sign(ScenarioDescription description)
    {
        if (Enum.TryParse(SigningType, ignoreCase: true, result: out SigningType signingType))
        {
            description.SigningType = signingType;
        }

        if (Files is null || Files.Length == 0)
        {
            Log.Error(ErrorCodes.UnsupportedOptions, $"Cannot {nameof(Sign)}. Expected {nameof(Files)}, but it was null");
            return false;
        }

        if (!InputFile)
        {
            FilesToSign.AddRange(Files.Select(file => new FileMetadata(file)));
        }
        else
        {
            foreach (string file in Files)
            {
                FilesToSign.AddRange(RetryFileHelper.ReadAllLines(file, Log.InfoTelemetry).Where(line => !string.IsNullOrWhiteSpace(line)).Select(fileName => new FileMetadata(fileName)));
            }
        }

        // CodeSign.Submitter does not support long paths.  Oddly packaging tools will take a standard path
        // and user long path format
        for (int index = 0; index < FilesToSign.Count; index++)
        {
            // Remove any prepended \\?\
            if (FilesToSign[index].FileName.StartsWith(GenericConstants.LongPathPrefix, StringComparison.OrdinalIgnoreCase))
            {
                FilesToSign[index].FileName = FilesToSign[index].FileName.Remove(0, GenericConstants.LongPathPrefix.Length);
            }

            // Make sure the file paths are absolute file paths not relative paths.  MsBuild
            // entry path does this for us which is why we do it here and not in the common
            // code
            FilesToSign[index].FileName = Path.GetFullPath(FilesToSign[index].FileName);
        }

        Stopwatch watch = Stopwatch.StartNew();
        ScenarioHandleFactory scenarioHandleFactory = new();
        ScenarioHandle handle = scenarioHandleFactory.Create(description);

        CompositionRoot compositionRoot = new();
        compositionRoot.Initialize();
        AuthenticodeSigner authenticodeSigner = new(compositionRoot.AllowListVerifier, compositionRoot.SignInfoFactory, compositionRoot.AuthenReleaseSign, compositionRoot.AuthenTestSign, compositionRoot.AuthenFlightSign, compositionRoot.ScenarioFilterProvider, compositionRoot.DeferredSign);
        bool returnValue = authenticodeSigner.Sign(handle, FilesToSign);

        watch.Stop();

        ISigningTelemetry signingTelemetry = compositionRoot.SigningTelemetry;
        signingTelemetry.WriteSigningOperationTelemetry(FilesToSign.Select(f => f.FileName).ToList(), handle.SigningType, handle.Scenario?.Name, watch.Elapsed);

        return returnValue;
    }
}