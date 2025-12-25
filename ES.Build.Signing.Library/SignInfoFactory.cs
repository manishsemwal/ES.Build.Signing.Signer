// <copyright file="SignInfoFactory.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Library;

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using ES.Build.Signing.Data;
using ES.Build.Signing.Data.Enums;
using HashAlgorithm = System.Security.Cryptography.HashAlgorithm;

/// <summary>
/// Initializes a new instance of the <see cref="SignInfoFactory"/> class.
/// </summary>
public sealed class SignInfoFactory(IRelativePathProvider pathProvider) : ISignInfoFactory
{
    /// <summary>
    /// Max length of the signinfo file name
    /// </summary>
    private const int MAX_FILE_LENGTH = 255;

    /// <summary>
    /// SignInfo file extension
    /// </summary>
    private const string SignInfoFileExtension = ".signinfo";

    /// <summary>
    /// Authenticode signing command
    /// </summary>
    private const string Authenticode = "authenticode";

    /// <summary>
    /// StrongName signing command
    /// </summary>
    private const string StrongName = "strongname";

    /// <summary>
    /// Relative path provider
    /// </summary>
    private IRelativePathProvider RelativePathProvider { get; } = pathProvider;

    /// <summary>
    /// Path to the directory where signinfo files are published
    /// </summary>
    private string ExpandedSignInfoPublishPath { get; } = GetSignInfoPublishPath();

    /// <summary>
    /// Creates a new SignInfo for StrongName signing use.
    /// </summary>
    /// <param name="fileName">Name of file signinfo is for</param>
    /// <param name="signingType">SigningType used for this signing operation</param>
    /// <returns>SignInfo representing the file</returns>
    public SignInfo CreateStrongNameSignInfo(
        string fileName,
        SigningType signingType
        )
    {
        SignInfo signInfo = new(fileName)
        {
            SigningCommand = StrongName,
            SigningScenario = StrongName,
            SigningType = signingType
        };
        signInfo.SignInfoFilePath = ComputeSignFilePath(signInfo);

        SetBinaryHash(signInfo, signingType, fileName);

        return signInfo;
    }

    /// <summary>
    /// Creates a new SignInfo with binaryId and codeAuthorization set
    /// </summary>
    /// <param name="fileName">Name of file signinfo is for</param>
    /// <param name="binaryId">binaryId string</param>
    /// <param name="codeAuthorization">Code Authorization string</param>
    /// <param name="scenarioName">Signing scenario named used to sign this file</param>
    /// <param name="signingType">SigningType used for this signing operation</param>
    /// <returns>SignInfo representing the file</returns>
    public SignInfo CreateSignInfo(
        string fileName,
        string? binaryId,
        string codeAuthorization,
        string scenarioName,
        SigningType signingType
        )
    {
        ArgumentNullException.ThrowIfNull(fileName);
        return CreateSignInfo(new FileMetadata(fileName), binaryId, codeAuthorization, scenarioName, signingType);
    }

    /// <summary>
    /// Creates a new SignInfo with FileMetadata, binaryId and codeAuthorization set
    /// </summary>
    /// <param name="fileMetadata">MetaData of file signinfo is for</param>
    /// <param name="binaryId">binaryId string</param>
    /// <param name="codeAuthorization">Code Authorization string</param>
    /// <param name="scenarioName">Signing scenario named used to sign this file</param>
    /// <param name="signingType">SigningType used for this signing operation</param>
    /// <returns>SignInfo representing the file</returns>
    public SignInfo CreateSignInfo(
        FileMetadata fileMetadata,
        string? binaryId,
        string codeAuthorization,
        string scenarioName,
        SigningType signingType
        )
    {
        SignInfo signInfo = new(fileMetadata)
        {
            SigningCommand = Authenticode,
            CodeAuthorization = codeAuthorization,
            SigningScenario = scenarioName,
            SigningType = signingType
        };
        signInfo.SignInfoFilePath = ComputeSignFilePath(signInfo);
        signInfo.BinaryId = string.IsNullOrEmpty(binaryId) ? ComputeBinaryId(signInfo) : binaryId;

        SetBinaryHash(signInfo, signingType, fileMetadata.FileName);

        return signInfo;
    }

    /// <summary>
    /// Writes out unique signinfo files
    /// </summary>
    /// <param name="signInfos">Set of signinfo to write files for</param>
    public void WriteUniqueSignInfos(
        IEnumerable<SignInfo> signInfos
        )
    {
        ArgumentNullException.ThrowIfNull(signInfos);

        IEnumerable<SignInfo> distinctSignInfos = signInfos.Distinct();

        HashAlgorithm? hashAlgo = null;

        try
        {
            if (Variables.SignInfoHashEnabled)
            {
                hashAlgo = SHA256.Create();
            }

            foreach (SignInfo signInfo in distinctSignInfos)
            {
                try
                {
                    // Get the full file hash of the file after all signing changes are done
                    if (Variables.SignInfoHashEnabled)
                    {
                        signInfo.Hash = [
                                            HashInfo.GetHashInfo(signInfo.FileName, hashAlgo!)
                                        ];
                    }

                    SignInfo.SerializeWithRetry(signInfo, new FileInfo(signInfo.SignInfoFilePath));
                }
                catch (Exception e)
                {
                    Log.Error(ErrorCodes.SignInfoGenError, $"Caught exception while writing signinfo file {signInfo.SignInfoFilePath} for {signInfo.FileName}: {e}");
                    throw;
                }
            }
        }
        finally
        {
            hashAlgo?.Dispose();
        }
    }

    private string ComputeBinaryId(SignInfo signInfo)
    {
        bool isOfficialOrBuildXL = !string.IsNullOrWhiteSpace(Variables.OfficialBuildMachine) ||
                                    !string.IsNullOrWhiteSpace(Variables.BuildingInDatt);

        string binaryId;

        // If we are building an official build or we are building under BuildXL produce binaryid
        if (isOfficialOrBuildXL)
        {
            string? arch = Variables._BuildArch;
            if (string.IsNullOrEmpty(arch))
            {
                throw new InvalidDataException("_BuildArch must be a valid environment variable");
            }

            // On an official build use the relative path of the file to _NTTREE.  If the path is not
            // relative to _NTTREE then
            binaryId = arch + RelativePathProvider.RelativePath(signInfo.FileName, true).ToLower(CultureInfo.InvariantCulture);
        }
        else
        {
            // On test builds or non-official builds use this value
            binaryId = "DebugFileId";
        }

        return binaryId;
    }

    private string ComputeSignFilePath(SignInfo signInfo)
    {
        // Generate a signinfo file name that doesn't change
        string signInfoFileNamePrefix = GetSignInfoFileNamePrefix(signInfo);

        string signfileName = Path.GetFileName(signInfo.FileName);
        string signingCommand = string.IsNullOrEmpty(signInfo.SigningCommand) ? "na" : signInfo.SigningCommand;

        string signinfoFileName = GetFormattedSignInfoFileName(signInfoFileNamePrefix, signfileName, signingCommand);

        signinfoFileName = HandleLongFileName(signInfoFileNamePrefix, signfileName, signingCommand, signinfoFileName);

        // Remove leading '-' if present, incases where there is no parent dir and just filename
        signinfoFileName = signinfoFileName.TrimStart('-');

        // Merge into final filename with lower case
        string signFilePath = Path.Combine(ExpandedSignInfoPublishPath, signinfoFileName).ToLowerInvariant();

        return signFilePath;
    }

    private string GetSignInfoFileNamePrefix(SignInfo signInfo)
    {
        string signInfoFileNamePrefix =
            Variables.MakeDirRelativeToBaseDir ??
            Utilities.GetRelativePath(Variables.MakeDir, Variables.SDXROOT) ??
            string.Empty;

        signInfoFileNamePrefix = signInfoFileNamePrefix.TrimEnd(Path.DirectorySeparatorChar);

        // Append DirectorySeparatorChar when passing directory path so that the logic in RelativePathProvider works correctly
        // when %_NTTree%\test.dll is passed.
        string relativePathToRootPrefix =
            RelativePathProvider.RelativePath(Path.GetDirectoryName(signInfo.FileName) + Path.DirectorySeparatorChar, false).TrimEnd(Path.DirectorySeparatorChar);
        if (string.IsNullOrWhiteSpace(signInfoFileNamePrefix))
        {
            signInfoFileNamePrefix = relativePathToRootPrefix;
        }
        else if (string.IsNullOrWhiteSpace(relativePathToRootPrefix) is false)
        {
            string relativePathToRootPrefixHash = Utilities.ComputeSha256HashHex(relativePathToRootPrefix).Substring(0, 7);
            signInfoFileNamePrefix += $"-{relativePathToRootPrefixHash}";
        }

        string signInfoFileNamePrefixWithUnderscore = signInfoFileNamePrefix.Replace(Path.DirectorySeparatorChar, '_').Replace(":", string.Empty);
        return signInfoFileNamePrefixWithUnderscore;
    }

    private static string GetFormattedSignInfoFileName(string signInfoFileNamePrefix, string signFileName, string signingCommand)
    {
        return $"{signInfoFileNamePrefix}-{signFileName}.{signingCommand}{SignInfoFileExtension}";
    }

    static string GetSignInfoPublishPath()
    {
        string[]? rootList = Variables.SignInfoPublishRoots;
        if (rootList is not null)
        {
            foreach (string? root in rootList)
            {
                if (!string.IsNullOrWhiteSpace(root))
                {
                    return Path.Combine(root.Trim(), Variables.SignInfoRelativePublishPath);
                }
            }
        }

        throw new SignerException("SignInfoPublishRoots setting in app's config file does not contain any valid roots");
    }

    private static string HandleLongFileName(string buildDirWithUnderscore, string signfileName, string signingCommand, string signinfoFileName)
    {
        bool isFileNameTooLong = signinfoFileName.Length > MAX_FILE_LENGTH;
        if (!isFileNameTooLong)
        {
            return signinfoFileName;
        }

        //shorten the buildDir
        string hashOfBuildDir = Utilities.ComputeSha256HashHex(buildDirWithUnderscore);

        signinfoFileName = GetFormattedSignInfoFileName(hashOfBuildDir, signfileName, signingCommand);

        isFileNameTooLong = signinfoFileName.Length > MAX_FILE_LENGTH;
        if (isFileNameTooLong)
        {
            //if still long shorten the signfileName aswell
            string hashOfSignFileName = Utilities.ComputeSha256HashHex(signfileName);
            signinfoFileName = GetFormattedSignInfoFileName(hashOfBuildDir, hashOfSignFileName, signingCommand);
        }

        return signinfoFileName;
    }

    private void SetBinaryHash(SignInfo signInfo, SigningType signingType, string filePath)
    {
        if (signingType == SigningType.ReleaseSignAlways && Variables.SignInfoHashEnabled)
        {
            if (RetryFileHelper.FileExists(filePath))
            {
                FileInfo longFileInfo = new(filePath);
                string hashStr;

                // if the file is possible to load into a single array, we should.
                // File.ReadAllBytes is significantly better performing than FileStream
                // For a 1MB file, Net 8.0
                //   File.ReadAllBytes: 643.49us
                //   FileStream       : 1490.49us (x2.31 slower)
                // For a 1GB file, Net 8.0
                //   File.ReadAllBytes: 642.46ms
                //   FileStream       : 1553.01ms (x2.42 slower)
                if (longFileInfo.Length <= Array.MaxLength)
                {
                    //@TODO change to RetryFileHelper.ReadAllBytes
                    byte[] fileContent = File.ReadAllBytes(filePath);
                    byte[] hash = SHA256.HashData(fileContent);
                    hashStr = hash.ToStringWithoutDashes();
                }
                else
                {
                    // @TODO change to RetryFileHelper.Open
                    using FileStream reader = new(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                    byte[] hash = SHA256.HashData(reader);
                    hashStr = hash.ToStringWithoutDashes();
                }

                signInfo.BinaryHash = hashStr;
            }
        }
    }
}