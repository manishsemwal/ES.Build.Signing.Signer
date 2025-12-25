// <copyright file="AuthenticodeScriptSignCommand.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Library;

using System.ComponentModel;
using System.Diagnostics;

/// <summary>
/// Command line options to perform authenticode script signing.
/// </summary>
[Description("Authenticode signs the specified script files using the specified scenario.")]
[VerbName("AuthenticodeScriptSign")]
[SupportSpaceAsOptionValueSeparator]
public sealed class AuthenticodeScriptSignCommand : AuthenticodeSignCommand
{
    private readonly List<FileMetadata> FilesToSign = [];

    /// <summary>
    /// Gets or sets the authenticated attributes file of the script file.
    /// </summary>
    [Description("Authenticated attributes file of the script file.")]
    [DefaultValue(null)]
    public string? AuthenticatedAttributesFile { get; set; }

    /// <summary>
    /// Gets or sets the author of the script file.
    /// </summary>
    [Description("Author of the script file.")]
    [DefaultValue("Microsoft")]
    public string? Author { get; set; }

    /// <summary>
    /// Gets or sets the email address of the script file.
    /// </summary>
    [Description("Email address of the script file.")]
    [DefaultValue(null)]
    public string? EmailAddress { get; set; }

    /// <summary>
    /// Gets or sets the description of the script file.
    /// </summary>
    [Description("Description of the script file.")]
    public string? FileDescription { get; set; }

    /// <summary>
    /// Gets or sets the verison of the script file.
    /// </summary>
    [Description("Verison of the script file.")]
    public string? FileVersion { get; set; }

    /// <summary>
    /// Gets or sets the internal name of the script file.
    /// </summary>
    [Description("Internal name of the script file.")]
    public string? InternalName { get; set; }

    /// <summary>
    /// Gets or sets the language of the script file.
    /// </summary>
    [Description("Language of the script file.")]
    [DefaultValue("English")]
    public string? Language { get; set; }

    /// <summary>
    /// Gets or sets the original filename of the script file.
    /// </summary>
    [Description("Original filename of the script file.")]
    public string? OriginalFilename { get; set; }

    /// <summary>
    /// Gets or sets the product name of the script file.
    /// </summary>
    [Description("Product name of the script file.")]
    public string? Product { get; set; }

    /// <summary>
    /// Gets or sets the product version of the script file.
    /// </summary>
    [Description("Product version of the script file.")]
    public string? ProductVersion { get; set; }

    /// <summary>
    /// Gets or sets the publish time of the script file.
    /// </summary>
    [Description("Publish time of the script file.")]
    public string? PublishTime { get; set; }

    /// <summary>
    /// Gets or sets the source URL of the script file.
    /// </summary>
    [Description("Source URL of the script file.")]
    [DefaultValue(null)]
    public string? SourceUrl { get; set; }

    /// <summary>
    /// This is the method that gets called once arguments are fully parsed.
    /// </summary>
    /// <returns>The exit code for the command - zero is success.</returns>
    protected override int Run()
    {
        Initialize(nameof(AuthenticodeScriptSignCommand));
        using ITelemetryWatcher w = WatchRun();

        int returnCode = RunCommand();
        return LogTelemetrySummary(nameof(AuthenticodeScriptSignCommand), exitCode: returnCode);
    }

    /// <summary>
    /// Signs the files according to the scenario description.
    /// </summary>
    /// <param name="description">The scenario description.</param>
    /// <returns>True if the signing was successful, false otherwise.</returns>
    protected override bool Sign(ScenarioDescription description)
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
            FilesToSign.AddRange(Files.Select(fileName => new FileMetadata(fileName, InternalName, FileVersion, FileDescription, Product, ProductVersion, OriginalFilename, PublishTime, Language, Author, EmailAddress, SourceUrl, AuthenticatedAttributesFile)));
        }
        else
        {
            foreach (string file in Files)
            {
                FilesToSign.AddRange(RetryFileHelper.ReadAllLines(file, Log.InfoTelemetry).Where(line => !string.IsNullOrWhiteSpace(line)).Select(fileName => new FileMetadata(fileName, InternalName, FileVersion, FileDescription, Product, ProductVersion, OriginalFilename, PublishTime, Language, Author, EmailAddress, SourceUrl, AuthenticatedAttributesFile)));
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
        IScenarioHandleFactory scenarioHandleFactory = new ScenarioHandleFactory();
        ScenarioHandle handle = scenarioHandleFactory.Create(description);

        CompositionRoot compositionRoot = new();
        compositionRoot.Initialize();
        AuthenticodeSigner authenticodeSigner = new(compositionRoot.AllowListVerifier, compositionRoot.SignInfoFactory, compositionRoot.AuthenReleaseSign, compositionRoot.AuthenTestSign, compositionRoot.AuthenFlightSign, compositionRoot.ScenarioFilterProvider, compositionRoot.DeferredSign);
        bool returnValue = authenticodeSigner.Sign(handle, FilesToSign);

        watch.Stop();

        ISigningTelemetry signingTelemetry = compositionRoot.SigningTelemetry;
        signingTelemetry.WriteSigningOperationTelemetry(FilesToSign.Select(f => f.FileName).ToList(), handle.SigningType, handle.Scenario.Name, watch.Elapsed);

        return returnValue;
    }
}