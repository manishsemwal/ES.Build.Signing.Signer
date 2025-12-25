// <copyright file="AllowListVerifier.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Library;

using Microsoft.Extensions.FileSystemGlobbing;

/// <summary>
/// A class to verify File Allow Lists in the given certificate are matching with files to be signed for.
/// </summary>
public sealed class AllowListVerifier : IAllowListVerifier
{
    /// <summary>
    /// Initializes a new instance of the <see cref="AllowListVerifier"/> class.
    /// </summary>
    /// <param name="binaryRoot">The root directory for binaries.</param>
    public AllowListVerifier(string? binaryRoot)
    {
        BinaryRoot = !string.IsNullOrWhiteSpace(binaryRoot) ? binaryRoot.TrimEnd(Path.DirectorySeparatorChar) : string.Empty;
        InstrumentationPrefixes = Variables.InstrumentationPrefixes ?? [];
    }

    /// <summary>
    /// Gets the root directory for binaries.
    /// </summary>
    /// <value>
    /// The root directory for binaries.
    /// </value>
    public string BinaryRoot { get; }

    /// <summary>
    /// Gets or sets the instrumentation prefixes.
    /// </summary>
    private string[] InstrumentationPrefixes { get; }

    /// <summary>
    /// Merges FileAllowList into CertificateInfo
    /// File allow lists were removed from CertificateInfo object that are in ES.Build.Signing.Data. We need to
    /// merge the FileAllowList from the OS repo, if found, into this object to match legacy behavior.
    /// We use the name of the scenarios file to link them together.
    /// </summary>
    /// <param name="certificateInfo">The CertificateInfo to update</param>
    /// <returns>The CertificateInfo with the FileAllowList added if one matches the scenario in [Variables.FileAllowListPaths]</returns>
    public CertificateInfo MergeFileAllowList(CertificateInfo certificateInfo)
    {
        ArgumentNullException.ThrowIfNull(certificateInfo);

        if (certificateInfo.FileAllowList.Count == 0 && !Variables.FileAllowListPaths.IsNullOrEmpty())
        {
            string? certificateInfoXmlFileName = certificateInfo.FileName;
            string? manifestResourceXmlFileName = ResourceHelper.GetFileName(certificateInfoXmlFileName);
            string? fileNameToCompare = manifestResourceXmlFileName is not null ? manifestResourceXmlFileName : certificateInfoXmlFileName;

            // See if we have a match between the file names
            string? fileAllowListPath = Variables.FileAllowListPaths?.FirstOrDefault(f => Path.GetFileName(f).EqualsIgnoreCase(fileNameToCompare));
            if (!string.IsNullOrWhiteSpace(fileAllowListPath))
            {
                if (!RetryFileHelper.FileExists(fileAllowListPath))
                {
                    Log.Error(
                        ErrorCodes.FileNotFound,
                        "Unable to find file allow list to merge into CertificateInfo because file does not exists",
                        new KVP(nameof(fileAllowListPath), fileAllowListPath).ToList());
                }

                CertificateInfo? certificateInfoWithFileAllowList = CertificateInfo.Deserialize(fileAllowListPath);
                if (certificateInfoWithFileAllowList is not null)
                {
                    certificateInfo.FileAllowList = certificateInfoWithFileAllowList.FileAllowList;
                }
            }
        }

        return certificateInfo;
    }

    /// <summary>
    /// Verifies the files match the allow list of the provided certificate.
    /// </summary>
    /// <param name="certificateInfo">The certificate information.</param>
    /// <param name="files">The files.</param>
    /// <param name="testSignedBuild">Indicates if this is a test signed build.</param>
    /// <returns>
    /// True if all the files are valid, false otherwise.
    /// </returns>
    public bool VerifyAllowList(CertificateInfo certificateInfo, IEnumerable<string> files, bool testSignedBuild)
    {
        ArgumentNullException.ThrowIfNull(certificateInfo);
        ArgumentNullException.ThrowIfNull(files);

        System.Collections.ObjectModel.ReadOnlyCollection<string> localFiles = files.ToList().AsReadOnly();
        if (localFiles.Count == 0)
        {
            throw new ArgumentException("File list is null or empty.", nameof(files));
        }

        // File allow lists were removed from CertificateInfo object that are in ES.Build.Signing.Data. We need to
        // merge the FileAllowList from the OS repo, if found, into this object to match legacy behavior.
        // We use the name of the scenarios file to link them together.
        certificateInfo = MergeFileAllowList(certificateInfo);

        bool allowListValid = true;
        if (certificateInfo.FileAllowList.Count != 0)
        {
            foreach (string badFile in localFiles.Select(TrimBinaryRootAndInstrumentationPrefixes).Where(file => !VerifyFile(certificateInfo.FileAllowList, file)))
            {
                // As part of enabling allow list validation on all build types we need to log the issues
                // so the allow lists can be updated.
                if (testSignedBuild)
                {
                    Log.Info($"Signing AllowList exception for TestOnly signing on File '{badFile}' for '{certificateInfo.FileName}' certificate '{certificateInfo.Description}'.");
                    continue;
                }
                else
                {
                    string certInfoFileWithAllowList = Path.Combine(Variables.SigningFileAllowListDir ?? string.Empty, certificateInfo.FileName);
                    Log.Error(ErrorCodes.AllowListError,
                        $"File '{badFile}' is not in AllowList of '{certificateInfo.FileName}' for certificate '{certificateInfo.Description}'." +
                        $" Update '{certInfoFileWithAllowList}' for the impacted file.");
                }

                // Need to check if this has already been set this to false, otherwise it will reset every time.
                if (allowListValid)
                {
                    allowListValid = false;
                }
            }
        }

        return allowListValid;
    }

    /// <summary>
    /// Verifies the file.
    /// </summary>
    /// <param name="fileAllowList">The file allow list.</param>
    /// <param name="file">The file.</param>
    /// <returns>True if the file is in the allow list, false otherwise.</returns>
    private static bool VerifyFile(IEnumerable<AllowListFile> fileAllowList, string file)
    {
        Matcher matcher = new(StringComparison.OrdinalIgnoreCase);
        matcher.AddIncludePatterns([fileAllowList.Select(allowListFile => allowListFile.File)]);

        PatternMatchingResult result = matcher.Match(file);
        return result.HasMatches;
    }

    /// <summary>
    /// Trims the binary root and instrumentation prefixes from the file path.
    /// </summary>
    /// <param name="file">The file path.</param>
    /// <returns>The trimmed file path</returns>
    private string TrimBinaryRootAndInstrumentationPrefixes(string file)
    {
        string trimmedFile = file;
        string fullFile = Variables.ExpandVariables(file);
        bool binaryRootDefined = !string.IsNullOrWhiteSpace(BinaryRoot);

        // Check for TEMP case
        string? tmp = Variables.Temp;
        bool isTempRoot = fullFile.StartsWith(tmp + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) || (binaryRootDefined && BinaryRoot.Equals(tmp, StringComparison.OrdinalIgnoreCase));

        // In the constructor, the binary root was trimmed to make sure there were no extra trailing separators, but add in a single separator here to make sure that
        // it really is the root for the path. e.g. S:\foo vs S:\foobar, without the \, S:\foobar would give a false positive match for S:\foo.
        if (binaryRootDefined && fullFile.StartsWith(BinaryRoot + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
        {
            trimmedFile = fullFile.Substring(BinaryRoot.Length).TrimStart(Path.DirectorySeparatorChar);
        }
        else if (isTempRoot && tmp is not null)
        {
            trimmedFile = fullFile.Substring(tmp.Length).TrimStart(Path.DirectorySeparatorChar);
        }

        // Handle TEMP case for working directories generated by OEMResign, which uses %TEMP%\[a random GUID] as it's root, so we have to strip off the GUID as well as the root.
        if (isTempRoot)
        {
            string[] segments = trimmedFile.Split(Path.DirectorySeparatorChar);
            if (Guid.TryParse(segments[0], out _))
            {
                trimmedFile = trimmedFile.Substring(segments[0].Length).TrimStart(Path.DirectorySeparatorChar);
            }
        }

        // Similar to the binary root, add a single separator to ensure it really is the prefix. e.g. so coveragemap\ would not give a false positive match for coverage.
        string? prefix = InstrumentationPrefixes.SingleOrDefault(instrumentationPrefix => trimmedFile.StartsWith(instrumentationPrefix + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase));
        if (prefix is not null)
        {
            trimmedFile = trimmedFile.Substring(prefix.Length).TrimStart(Path.DirectorySeparatorChar);
        }

        return trimmedFile;
    }
}