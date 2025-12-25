// <copyright file="Inf2CatWrapper.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Library.OemCabResign;

/// <summary>
///  A wrapper class for making calls to inf2cat.exe. Inf2cat.exe is used to create catalog file for the inf files of given folder.
/// </summary>
public class Inf2CatWrapper
{
    /// <summary>
    /// Gets target OS for which the Inf file has be signed.
    /// </summary>
    public string Inf2CatTargetOS { get; }

    /// <summary>
    /// Gets path to urtrun64.cmd.
    /// </summary>
    public string UrtRun64Path { get; }

    /// <summary>
    /// Gets path to inf2cat.exe.
    /// </summary>
    public string? ToolPath { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="Inf2CatWrapper"/> class.
    /// </summary>
    /// <param name="urtrun64Path">Path to urtrun64.cmd</param>
    /// <param name="toolPath">Path to Inf2Cat.exe</param>
    /// <param name="targetArch">Target OS (x86, arm, amd64 or arm64)</param>
    public Inf2CatWrapper(string urtrun64Path, string toolPath, string targetArch)
    {
        ArgumentNullException.ThrowIfNull(toolPath);

        ToolPath = toolPath;
        UrtRun64Path = urtrun64Path;
        Inf2CatTargetOS = SetTargetOS(targetArch);
    }

    /// <summary>
    /// Method that uses inf2cat.exe to recreate the catalog files for Inf in a folder.
    /// </summary>
    /// <param name="folderName">Directory name containing inf files</param>
    public void Inf2Cat(string folderName)
    {
        if (!RetryFileHelper.FileExists(UrtRun64Path))
        {
            throw new Inf2CatWrapperException($"Unable to find {UrtRun64Path}");
        }

        if (ToolPath is null)
        {
            throw new Inf2CatWrapperException("ToolPath is null");
        }

        if (!RetryFileHelper.FileExists(ToolPath))
        {
            throw new Inf2CatWrapperException($"Unable to find {ToolPath}");
        }

        ProcessHelper proc = new();

        string args = $"4.Latest {ToolPath} /drv:\"{folderName}\" /os:{Inf2CatTargetOS} /uselocaltime /verbose";
        ProcessHelperResult result = proc.Execute(UrtRun64Path, args);

        if (!result.Succeeded)
        {
            // ReSharper disable once UseObjectOrCollectionInitializer
            throw new Inf2CatWrapperException(Utility.ConstructOutputMessage(ToolPath, args, result));
        }
    }

    /// <summary>
    /// Method that converts the target architecture value to the equivalanet target OS string used by inf2cat.exe.
    /// </summary>
    /// <param name="targetArch">Target OS (x86, arm, amd64 or arm64)</param>
    /// <returns>Target OS for which the Inf file has be signed </returns>
    private static string SetTargetOS(string targetArch)
    {
        if (string.IsNullOrWhiteSpace(targetArch))
        {
            Log.Info("W! 'Inf2CatTargetOS is not set");
            Log.Info("W! Defaulting Inf2Cat TargetOS to x86");
            targetArch = "x86";
        }

        string inf2catTargetOS = targetArch.ToLowerInvariant() switch
        {
            "x86" => "10_rs4_x86",
            "amd64" => "10_rs4_x64",
            "arm" => "8_arm",
            "arm64" => "10_rs4_arm64",
            _ => throw new Inf2CatWrapperException($"Can't set Inf2CatTargetOS, input value {targetArch} is an invalid architecture"),
        };
        return inf2catTargetOS;
    }
}