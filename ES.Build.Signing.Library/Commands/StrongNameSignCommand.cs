// <copyright file="StrongNameSignCommand.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

// Ignore Spelling: Urt

namespace ES.Build.Signing.Library;

using System.ComponentModel;
using ES.Build.Signing.Data.Extensions;

/// <summary>
/// Command line options to perform strong name signing.
/// </summary>
[Description("Strong name signs the specified files.")]
[VerbName("strongname")]
[SupportSpaceAsOptionValueSeparator]
public sealed class StrongNameSignCommand : TelemetryOptionsBase
{
    /// <summary>
    /// The actual list of files to sign.
    /// </summary>
    private readonly List<string> ActualFiles = [];

    /// <summary>
    /// Gets or sets the files to sign.
    /// </summary>
    [Description("The file to sign. If multiple files need to be signed, specify this option for each file.")]
    [Aliases(OptionsConstants.FilesOption)]
    [Category(OptionsConstants.SummaryEvent)]
    public string[]? Files { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the files are input files whose contents should be consumed instead.
    /// </summary>
    [Description("If this is specified, the files provided in the files option contain the list of files to be signed, one per line. These files should not be signed themselves.")]
    [Aliases(OptionsConstants.InputFileOption)]
    [DefaultValue(false)]
    public bool InputFile { get; set; }

    /// <summary>
    /// Gets or sets the name of the key to use for test signing.
    /// </summary>
    [Description("The name of the key to use for test signing. Defaults are application configuration specified.")]
    [Aliases("k")]
    [DefaultValue("insecure")]
    public string? Key { get; set; }

    /// <summary>
    /// Gets or sets the type of the signing to perform.
    /// </summary>
    [Description("The type of signing to perform. Defaults to environment configuration.")]
    [Aliases(OptionsConstants.SigningTypeOption)]
    [DefaultValue(null)]
    [Category(OptionsConstants.SummaryEvent)]
    public string? SigningType { get; set; }

    /// <summary>
    /// Gets or sets the URT version.
    /// Cannot remove option even though obsolete because the callers are using it in os repo and possibly in media creation as well.
    /// </summary>
    [Description("DEPRECATED. The URT version to perform the signing for. Defaults are application configuration specified.")]
    [Aliases("u")]
    [DefaultValue(null)]
    [Obsolete("Option is deprecated.")]
    public string? UrtVersion { get; set; }

    /// <summary>
    /// This is the method that gets called once arguments are fully parsed.
    /// </summary>
    /// <returns>The exit code for the command - zero is success.</returns>
    protected override int Run()
    {
        Initialize(nameof(StrongNameSignCommand));
        using ITelemetryWatcher w = WatchRun();

        int returnCode = default;
        try
        {
            SigningType? signingType = null;
            if (Enum.TryParse(SigningType, ignoreCase: true, result: out SigningType parsedSigningType))
            {
                signingType = parsedSigningType.SanitizeSigningType();
            }

            if (Files is null || Files.Length == 0)
            {
                throw new SignerException("No files to sign.");
            }

            if (!InputFile)
            {
                ActualFiles.AddRange(Files);
            }
            else
            {
                foreach (string file in Files)
                {
                    ActualFiles.AddRange(RetryFileHelper.ReadAllLines(file, Log.InfoTelemetry).Where(line => !string.IsNullOrWhiteSpace(line)));
                }
            }

            CompositionRoot compositionRoot = new();
            compositionRoot.Initialize();

            StrongNameSigner signer = new(compositionRoot.SignInfoFactory, compositionRoot.StrongNameTestSign, compositionRoot.PrsIdProvider,compositionRoot.StrongNameReleaseSign, compositionRoot.AuthenFlightSign, compositionRoot.AuthenReleaseSign, compositionRoot.DeferredSign);

            if (Key is null)
            {
                throw new SignerException("No key specified.");
            }

            returnCode = signer.Sign(signingType, Key, ActualFiles) ? ExitCode_Success : (int)ErrorCodes.StrongNameSignError;
            if (returnCode != ExitCode_Success)
            {
                Log.Info($"Signer.exe failed to sign files. Please see {LogConstants.SigningSelfhelpWiki} for help.");
            }
        }
        catch (Exception e)
        {
            Log.Error(ErrorCodes.UnhandledException, $"Unhandled exception when running command {nameof(StrongNameSignCommand)}");
            Log.Exception(ErrorCodes.UnhandledException, e);
            returnCode = (int)ErrorCodes.UnhandledException;
        }

        Log.Info($"Signer.exe {nameof(StrongNameSignCommand)} will return exit code '{returnCode}' for files '{string.Join(";", ActualFiles)}'.");
        return LogTelemetrySummary(nameof(StrongNameSignCommand), exitCode: returnCode);
    }
}