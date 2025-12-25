// <copyright file="SnVerifier.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Library;

/// <summary>
/// A verifier for strong name test signing.
/// </summary>
public sealed class SnVerifier : IStrongNameTestVerifier
{
    private IProcessHelper ProcessHelper { get; }
    private ISnPathProvider SnPathProvider { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="SnVerifier"/> class.
    /// </summary>
    public SnVerifier(
        IProcessHelper processExec,
        ISnPathProvider snPathProvider)
    {
        ProcessHelper = processExec;
        SnPathProvider = snPathProvider;
    }

    /// <summary>
    /// Verifies the file is signed.
    /// </summary>
    /// <param name="file">The file.</param>
    /// <returns>
    /// True if the file is signed, false otherwise.
    /// </returns>
    public bool VerifyFileSigned(string file)
    {
        if (string.IsNullOrWhiteSpace(file))
        {
            throw new ArgumentException("Path is null or whitespace.", nameof(file));
        }

        if (!RetryFileHelper.FileExists(file))
        {
            throw new FileNotFoundException("Unable to find file.", file);
        }

        string? snToolPath = SnPathProvider.SnToolPath();
        if (string.IsNullOrWhiteSpace(snToolPath))
        {
            throw new InvalidOperationException("SN tool path is not defined.");
        }

        string args = $"-vf \"{file}\"";

        // TODO: Pick a reasonable timeout
        return ProcessHelper.Execute(TimeSpan.MaxValue, snToolPath, args, Log.Info).Succeeded;
    }
}