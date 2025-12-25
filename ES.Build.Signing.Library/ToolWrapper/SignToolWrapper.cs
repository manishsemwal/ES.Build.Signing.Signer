// <copyright file="SignToolWrapper.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

// Ignore Spelling: thumbprint Appx

namespace ES.Build.Signing.Library;

using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Security.Cryptography;
using ES.Build.Signing.Library.Constants;
using ES.Build.Signing.Utilities;

/// <summary>
/// Wrapper class for operations on Signtool.exe
/// </summary>
public class SignToolWrapper : ToolWrapperBase, ISignToolWrapper
{
    /// <summary>
    /// Format string for the SignTool.exe default sign command arguments.
    /// </summary>
    private const string SignToolCommandBase = "sign /v /debug";

    /// <summary>
    /// Flag for adding an additional signature to a file.
    /// </summary>
    private const string SignToolAddSignatureArgument = @"/as";

    /// <summary>
    /// The default root subject name.
    /// </summary>
    private const string DefaultRoot = "Microsoft Testing Root Certificate Authority 2010";

    private string StoreName { get; set; } = CertStoreNames.My;

    /// <summary>
    /// NT_TARGET_VERSION for Win10 or TH1
    /// </summary>
    private const string NtTargetVersionWin10 = "0xA00";

    /// <summary>
    /// The tool name to match in the <see cref="CertificateInfo"/>
    /// </summary>
    public override string ToolName => "SIGNTOOL";

    /// <summary>
    /// The path to signtool.exe
    /// </summary>
    public override string ToolPath => GetFullToolPath(Variables.SignToolPath);

    /// <summary>
    /// Creates an instance of the <see cref="SignToolWrapper"/> class.
    /// </summary>
    /// <param name="handle">The handle to the scenario that is used to sign this file</param>
    /// <param name="signingTelemetry">Telemetry</param>
    /// <exception cref="ArgumentNullException">Thrown if <paramref name="handle"/> is empty</exception>
    public SignToolWrapper(ScenarioHandle? handle, ISigningTelemetry signingTelemetry)
        : base(signingTelemetry)
    {
        Handle = handle ?? throw new ArgumentNullException(nameof(handle));
    }

    /// <summary>
    /// Handles any tool-specific preparatory steps that apply to a given CertificateInfo before generating command arguments for individual files to sign.
    /// </summary>
    /// <param name="certInfo">A CertificateInfo that describes the certificate to sign with.</param>
    /// <param name="thumbprint">The thumb print of the certificate.</param>
    /// <param name="storeName">The name of the certificate store to use.</param>
    /// <exception cref="ArgumentNullException>Thrown if <paramref name="certInfo"/> or <paramref name="thumbprint"/> is empty</exception>
    public override void Prepare(CertificateInfo? certInfo, string thumbprint, string? storeName)
    {
        CertInfo = certInfo ?? throw new ArgumentNullException(nameof(certInfo));
        Thumbprint = thumbprint ?? throw new ArgumentNullException(nameof(thumbprint));
        StoreName = storeName ?? Variables.TestCertificatesStoreName ?? CertStoreNames.My;
    }

    /// <summary>
    /// Cleans up any cert-specific files and objects created by the Prepare method.
    /// </summary>
    public override void Cleanup() => CertInfo = null;

    /// <inheritdoc />
    public override bool IsCertStoreError(ProcessHelperResult result) =>
        result.OutputErrorLines.FirstOrDefault(e =>
        e.Contains("No certificates were found that met all the given criteria.")) is not null;

    /// <summary>
    /// Generates command arguments for Signtool.exe
    /// </summary>
    /// <param name="signInfo">A SignInfo object that points to the file to sign.</param>
    /// <param name="additionalSignature">True if this is an additional signature on a signed file.</param>
    /// <exception cref="SignerException">Thrown if <see cref="SignToolWrapper.CertInfo"/> or <see cref="SignToolWrapper.Thumbprint"/> is null</exception>
    /// <returns>The generated command arguments.</returns>
    [SuppressMessage("Microsoft.Globalization", "CA1305", Justification = "Internal tool does not need to switch cultures.")]
    public override string GenerateTestSignCommandArguments(SignInfo signInfo, bool additionalSignature)
    {
        if (CertInfo is null || Thumbprint is null)
        {
            throw new SignerException(
                $"You must call the {nameof(IToolWrapper.Prepare)} method with current CertificateInfo and Thumbprint " +
                $"before generating test sign command arguments for individual files.");
        }

        Scenario? scenario = Handle?.Scenario;
        List<string> args = [SignToolCommandBase];
        string binaryFileIdHash = signInfo.BinaryHash;
        string file = signInfo.FileName;
        string fullPath = string.IsNullOrEmpty(file) ? string.Empty : Path.ToLongPath(file);

        string? nextArg =
            scenario is not null && scenario.P7Info is not null ?
                $"/p7 \"{Path.GetDirectoryName(fullPath)}\" " +
                $"/p7co \"{scenario.P7Info.P7Eku}\" " +
                $"/p7ce \"{Enum.GetName(scenario.P7Info.P7ce)}\""
            : scenario?.Hash == HashType.File ? "/nph"
            : scenario?.Hash == HashType.Page ? "/ph"
            : null;

        AppendIf(args, nextArg is not null, nextArg ?? string.Empty);

        if (scenario?.SignedAttributes is not null)
        {
            foreach (string attribute in scenario.SignedAttributes)
            {
                args.Add($"/sa {attribute}");
            }
        }

        AppendIf(args, additionalSignature, SignToolAddSignatureArgument);

        string root = CertInfo?.RootSubjectName ?? DefaultRoot;

        // Specify a root depending on scenario
        args.Add($"/a /r \"{root}\"");

        string hash = Utilities.HasIxPackageExtension(file) ?
            Utilities.TryGetIxPackageHash(file, out HashAlgorithmName? appxHashName) ?
                appxHashName.Value.ToString() : // successfully extracted the appx hash method, so use that
                HashAlgorithmName.SHA256.ToString() : // if can't determine appx hash, default to sha256
            "certHash"; // if not an appx, use the cert algorithm

        // we should only use certHash argument to fd if we are providing signtool
        // otherwise signtool might not have that feature. Instead we will fallback to the defined algorithm
        if (hash is "certHash" && ToolPath.Contains("TheWays") is false)
        {
            FileVersionInfo versionInfo = FileVersionInfo.GetVersionInfo(ToolPath);
            Version fileVersion = new(versionInfo.ProductVersion);
            Version minVersion = new("10.0.27596.1007");

            // if the file version is lower than the minimum version, we fallback
            if (fileVersion < minVersion)
            {
                hash = $"{CertInfo.HashAlgorithm ?? Data.Enums.HashAlgorithm.Sha256}";
            }
        }

        // Add thumbprint, hash algorithm, and certificate store
        args.Add($"/sha1 {Thumbprint} /fd {hash} /s {StoreName}");

        // Add fully qualified user name if not /p7
        AppendIf(args, args.Any(arg => arg.ContainsIgnoreCase("/p7")) is false, $"/d \"{Variables.UserDomain}\\{Variables.UserName}\"");
        AppendIf(args, string.IsNullOrEmpty(binaryFileIdHash) is false, $"/sa 1.3.6.1.4.1.311.10.3.28 {binaryFileIdHash}");

        // Add "remove marker check" based on the rule here
        if (Handle?.SkipMarkerChecks is true || IsNtTargetVersionAboveWin10(Variables.NtTargetVersion))
        {
            args.Add("/rmc");
        }

        //New args added for AuthenticodeScriptSignCommand
        AddAdditionalAttributes(signInfo, args);

        // file path must be the last argument
        AppendIf(args, string.IsNullOrEmpty(file) is false, $"\"{fullPath}\"");

        return string.Join(" ", args);
    }

    private static bool IsNtTargetVersionAboveWin10(string? ntTargetVersion)
    {
        // we need try-parse to catch potential exceptions
        int ntTargetVersionValue;
        // we don't need try-parse on a fixed input
        int ntTargetVersionWin10Value = Convert.ToInt32(NtTargetVersionWin10, 16);

        // the environmental variable isn't set
        if (string.IsNullOrWhiteSpace(ntTargetVersion))
        {
            return false;
        }
        if (int.TryParse(ntTargetVersion, System.Globalization.NumberStyles.HexNumber, null, out ntTargetVersionValue))
        {
            return ntTargetVersionValue > ntTargetVersionWin10Value;
        }
        Log.Warning($"Failed to parse NT_TARGET_VERSION: \"{ntTargetVersion}\"");
        return false;
    }

    private static void AppendIf(List<string> args, bool condition, string content)
    {
        if (condition)
        {
            args.Add(content);
        }
    }

    private static void AddAdditionalAttributes(SignInfo signInfo, List<string> args)
    {
        FileMetadata fileMetadata = signInfo.FileMetadata;
        if (fileMetadata == null)
        {
            return;
        }

        AppendIf(args, !string.IsNullOrEmpty(fileMetadata.InternalName), $"/{FileMetadataOptionsConstants.InternalName} \"{fileMetadata.InternalName}\"");
        AppendIf(args, !string.IsNullOrEmpty(fileMetadata.FileVersion), $"/{FileMetadataOptionsConstants.FileVersion} \"{fileMetadata.FileVersion}\"");
        AppendIf(args, !string.IsNullOrEmpty(fileMetadata.FileDescription), $"/{FileMetadataOptionsConstants.FileDescription} \"{fileMetadata.FileDescription}\"");
        AppendIf(args, !string.IsNullOrEmpty(fileMetadata.Product), $"/{FileMetadataOptionsConstants.Product} \"{fileMetadata.Product}\"");
        AppendIf(args, !string.IsNullOrEmpty(fileMetadata.ProductVersion), $"/{FileMetadataOptionsConstants.ProductVersion} \"{fileMetadata.ProductVersion}\"");
        AppendIf(args, !string.IsNullOrEmpty(fileMetadata.OriginalFilename), $"/{FileMetadataOptionsConstants.OriginalFileName} \"{fileMetadata.OriginalFilename}\"");
        AppendIf(args, !string.IsNullOrEmpty(fileMetadata.PublishTime), $"/{FileMetadataOptionsConstants.PublishTime} \"{fileMetadata.PublishTime}\"");
        AppendIf(args, !string.IsNullOrEmpty(fileMetadata.Language), $"/{FileMetadataOptionsConstants.Language} \"{fileMetadata.Language}\"");
        AppendIf(args, !string.IsNullOrEmpty(fileMetadata.Author), $"/{FileMetadataOptionsConstants.Author} \"{fileMetadata.Author}\"");
        AppendIf(args, !string.IsNullOrEmpty(fileMetadata.EmailAddress), $"/{FileMetadataOptionsConstants.EmailAddress} \"{fileMetadata.EmailAddress}\"");
        AppendIf(args, !string.IsNullOrEmpty(fileMetadata.SourceUrl), $"/{FileMetadataOptionsConstants.SourceUrl} \"{fileMetadata.SourceUrl}\"");

        AddAuthenticatedAttributes(args, fileMetadata);
    }

    private static void AddAuthenticatedAttributes(List<string> args, FileMetadata fileMetadata)
    {
        if (string.IsNullOrWhiteSpace(fileMetadata.AuthenticatedAttributesFile))
        {
            return;
        }

        string filePath = fileMetadata.AuthenticatedAttributesFile;
        if (!File.Exists(filePath))
        {
            string msg = $"{filePath} file not found.";
            Log.Error(ErrorCodes.FileNotFound, msg);
            throw new FileNotFoundException(msg);
        }

        foreach (string line in File.ReadLines(filePath))
        {
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            string[] parts = line.Split('=', 2);
            if (parts.Length != 2)
            {
                string msg = $"AuthenticatedAttributesFile data format not correct: {filePath}";
                Log.Error(ErrorCodes.InvalidDataFormatError, msg);
                throw new Exception(msg);
            }

            args.Add($"/sa {parts[0].Trim()} {parts[1].Trim()}");
        }
    }
}