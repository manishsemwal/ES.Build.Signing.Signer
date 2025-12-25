// <copyright file="PackageSignToolWrapper.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Library.OemCabResign;

/// <summary>
///  A wrapper class for making calls to pkgsigntool.exe. Pkgsigntool is used to pack/unpack cab files and update their manifest file.
/// </summary>
public class PackageSignToolWrapper
{
    /// <summary>
    /// Gets path to 32bit urtrun command.
    /// </summary>
    public string UrtRunPath { get; }

    /// <summary>
    /// Gets path to tooling.
    /// </summary>
    public string? ToolPath { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="PackageSignToolWrapper"/> class.
    /// </summary>
    /// <param name="urtrunPath">Path to urtrun.cmd</param>
    /// <param name="packageSignToolPath">Path to pkgsigntool.exe</param>
    /// </summary>
    public PackageSignToolWrapper(string urtrunPath, string packageSignToolPath)
    {
        UrtRunPath = urtrunPath;
        if (!RetryFileHelper.FileExists(UrtRunPath))
        {
            throw new PackageSignToolWrapperException($"Unable to find {UrtRunPath}");
        }

        ToolPath = packageSignToolPath;
        if (!RetryFileHelper.FileExists(ToolPath))
        {
            throw new PackageSignToolWrapperException($"Unable to find {ToolPath}");
        }
    }

    /// <summary>
    /// Packs the file in the temp working folder, move it to destination.
    /// </summary>
    /// <param name="workingFolder">Path to a temp working folder</param>
    /// <param name="cab">Path to the signed cab file</param>
    public void Pack(string workingFolder, string cab)
    {
        ProcessHelper proc = new();

        string args = $"4.Latest {ToolPath} repack \\\"{workingFolder}\\\" /out:\\\"{cab}\\\"";
        ProcessHelperResult result = proc.Execute(UrtRunPath, args);
        if (!result.Succeeded)
        {
            throw new PackageSignToolWrapperException(Utility.ConstructOutputMessage(UrtRunPath, args, result));
        }
    }

    /// <summary>
    /// Unpacks the files to be signed.
    /// </summary>
    /// <param name="cab">Path to the signed cab file</param>
    /// <param name="workingFolder">Path to a temp working folder</param>
    /// <exception cref="PackageSignToolWrapperException"></exception>
    public void Unpack(string cab, string workingFolder)
    {
        ProcessHelper proc = new();
        string args = $"4.Latest {ToolPath} unpack {cab} /out:\\\"{workingFolder}\\\"";
        ProcessHelperResult result = proc.Execute(UrtRunPath, args);
        if (!result.Succeeded)
        {
            throw new PackageSignToolWrapperException(Utility.ConstructOutputMessage(UrtRunPath, args, result));
        }
    }

    /// <summary>
    /// Updates the manifest for the package.
    /// </summary>
    /// <param name="workingFolder">Path to a temp working folder</param>
    public void Update(string workingFolder)
    {
        ProcessHelper proc = new();

        string args = $"4.Latest {ToolPath} update \\\"{workingFolder}\\\"";
        ProcessHelperResult result = proc.Execute(UrtRunPath, args);
        if (!result.Succeeded)
        {
            throw new PackageSignToolWrapperException(Utility.ConstructOutputMessage(UrtRunPath, args, result));
        }
    }
}