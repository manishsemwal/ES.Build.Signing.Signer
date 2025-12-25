// <copyright file="MakeCatWapper.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Library.OemCabResign;

/// <summary>
/// A wrapper class for making calls to makecat.exe. Makecat.exe is used to generate .cat file for catalog signing.
/// </summary>
public class MakeCatWrapper
{

    /// <summary>
    /// Gets path to tooling.
    /// </summary>
    public string? ToolPath { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="MakeCatWrapper"/> class.
    /// </summary>
    /// <param name="toolPath">Path to tooling</param>
    public MakeCatWrapper(string toolPath)
    {
        ArgumentNullException.ThrowIfNull(toolPath);
        ToolPath = toolPath;
    }

    /// <summary>
    /// Method that uses makecat.exe to make catalog.
    /// </summary>
    /// <param name="fileName">Path to file to make its catalog</param>
    public void MakeCat(string fileName)
    {
        if (ToolPath is null)
        {
            throw new MakeCatWrapperException($"{nameof(ToolPath)} cannot be null.");
        }
        if (!RetryFileHelper.FileExists(ToolPath))
        {
            throw new MakeCatWrapperException($"Unable to find {ToolPath}");
        }

        ProcessHelper proc = new();

        string args = $"\"{fileName}\"";
        ProcessHelperResult result = proc.Execute(ToolPath, args);

        if (!result.Succeeded)
        {
            // ReSharper disable once UseObjectOrCollectionInitializer
            throw new MakeCatWrapperException(Utility.ConstructOutputMessage(ToolPath, args, result));
        }
    }
}