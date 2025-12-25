// <copyright file="SignInfoGen.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Library;

using System.ComponentModel;

/// <summary>
/// Command line options to generate .signinfo file for a FCIB file.
/// </summary>
[Description("Generate a .signinfo file for a FCIB file.")]
[VerbName("signinfogen")]
[SupportSpaceAsOptionValueSeparator]
public sealed class SignInfoGen : TelemetryOptionsBase
{
    /// <summary>
    /// The actual list of files to sign.
    /// </summary>
    private readonly List<string> ActualFiles = [];

    /// <summary>
    /// Gets or sets the files to sign.
    /// </summary>
    [Description("The file to generate .signinfo file for.")]
    [Aliases(OptionsConstants.FilesOption)]
    [Category(OptionsConstants.SummaryEvent)]
    public string[]? Files { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether to time stamp while signing.
    /// </summary>
    [Description("Binary Id used in signing commands.")]
    [DefaultValue(null)]
    public string? BinaryId { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the files are input files whose contents should be consumed instead.
    /// </summary>
    [Description("If this is specified, the files provided in the files option contain the list of files to be signed, one per line. These files should not be signed themselves.")]
    [Aliases(OptionsConstants.InputFileOption)]
    [DefaultValue(false)]
    [Category(OptionsConstants.SummaryEvent)]
    public bool InputFile { get; set; }

    /// <summary>
    /// This is the method that gets called once arguments are fully parsed.
    /// </summary>
    /// <returns>The exit code for the command - zero is success.</returns>
    protected override int Run()
    {
        Initialize(nameof(SignInfoGen));
        using var w = WatchRun();

        int returnCode = default;
        try
        {
            returnCode = GenFcibSignInfo() ? ExitCode_Success : (int)ErrorCodes.SignInfoGenError;
            if (returnCode != ExitCode_Success)
            {
                Log.Error(ErrorCodes.SignInfoGenError, "Signer.exe failed to generate all signinfo files.");
            }
        }
        catch (Exception e)
        {
            Log.Error(ErrorCodes.UnhandledException, $"Unhandled exception when running command {nameof(SignInfoGen)}");
            Log.Exception(ErrorCodes.UnhandledException, e);
            returnCode = (int)ErrorCodes.UnhandledException;
        }

        return LogTelemetrySummary(nameof(SignInfoGen), exitCode: returnCode);
    }

    /// <summary>
    /// Signs the files according to the scenario description.
    /// </summary>
    /// <returns>True if the signing was successful, false otherwise.</returns>
    private bool GenFcibSignInfo()
    {
        bool returnValue = true;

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

        for (int index = 0; index < ActualFiles.Count; index++)
        {
            ActualFiles[index] = Path.GetFullPath(ActualFiles[index]);
        }

        string? buildingDattInitialValue = Variables.BuildingInDatt;
        try
        {
            Variables.BuildingInDatt = "signinfogen";

            foreach (string file in ActualFiles)
            {
                if (!RetryFileHelper.FileExists(file))
                {
                    Log.Error(ErrorCodes.FileNotFound, "Unable to find file:" + file);
                    returnValue = false;
                    continue;
                }

                RelativePathProvider relativePathProvider = new(Variables.RootPrefixes ?? [], Variables.InstrumentationPrefixes ?? []);
                ISignInfoFactory signInfoFactory = new SignInfoFactory(relativePathProvider);

                SignInfo signInfo = signInfoFactory.CreateSignInfo(
                    file,
                    BinaryId,
                    null,
                    "SignInfoGen",
                    SigningType.TestSignOnly
                    );

                string signInfoFileName = Path.ChangeExtension(Path.Combine(Path.GetDirectoryName(file), Path.GetFileName(signInfo.SignInfoFilePath)),
                    "fcib.signinfo");

                SignInfo.SerializeWithRetry(signInfo, new FileInfo(signInfoFileName));
            }
        }
        finally
        {
            Variables.BuildingInDatt = buildingDattInitialValue;
        }

        return returnValue;
    }
}