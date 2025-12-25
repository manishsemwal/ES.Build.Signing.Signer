// <copyright file="HashUtilWrapper.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Library.OemCabResign;

/// <summary>
/// A wrapper class for making calls to hashutil.exe. Hashutil.exe is used to check if the file is signed with /PH option (page hashes).
/// </summary>
public class HashUtilWrapper
{
    /// <summary>
    /// Gets path to hashutil tool.
    /// </summary>
    public string? ToolPath { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="HashUtilWrapper"/> class.
    /// </summary>
    /// <param name="toolPath">Path to hashutil tool</param>
    public HashUtilWrapper(string? toolPath)
    {
        ArgumentNullException.ThrowIfNull(toolPath);
        ToolPath = toolPath;
    }

    /// <summary>
    /// Using HashUtil, determines if file is signed with /PH option.
    /// </summary>
    /// <param name="fileName">Name of the file to be checked for /PH option signing</param>
    /// <returns>True if file is signed with /PH, false otherwise</returns>
    public bool FileHasPageHashes(string fileName)
    {
        if (ToolPath is null)
        {
            throw new HashUtilWrapperException("ToolPath is null");
        }
        if (!RetryFileHelper.FileExists(ToolPath))
        {
            throw new HashUtilWrapperException($"Unable to find {ToolPath}");
        }

        ProcessHelper proc = new();

        string args = $"view {fileName}";
        ProcessHelperResult result = proc.Execute(ToolPath, args);

        if (!result.Succeeded)
        {
            // ReSharper disable once ConditionIsAlwaysTrueOrFalse
            return result.Succeeded;
        }

        if (HasErrors(result.AllStandardOutputLines))
        {
            // ReSharper disable once UseObjectOrCollectionInitializer
            throw new HashUtilWrapperException(Utility.ConstructOutputMessage(ToolPath, args, result));
        }

        return HasPageHashes(result.AllStandardOutputLines);
    }

    /// <summary>
    /// Checks if standard output lines conatain any error.
    /// </summary>
    /// <param name="input">Standard output lines</param>
    /// <returns>True if input contains any error, false otherwise</returns>
    public static bool HasErrors(List<string> input)
    {
        return input.Any(t => t.Contains("Error"));
    }

    /// <summary>
    /// Checks if standard output lines contains page hashes.
    /// </summary>
    /// <param name="input">Standard output lines</param>
    /// <returns>True if input contains page hashes, false otherwise</returns>
    public static bool HasPageHashes(List<string> input)
    {
        return input.Any(t => t.Contains("Page hash"));
    }
}