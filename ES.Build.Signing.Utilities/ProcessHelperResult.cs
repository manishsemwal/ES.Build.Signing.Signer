// <copyright file="ProcessHelperResult.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Utilities;

/// <summary>
/// Class used to store the ProcessHelperResult
/// </summary>
public class ProcessHelperResult
{
    /// <summary>
    /// Gets or sets all standard output and error lines
    /// </summary>
    public List<string> AllStandardOutputLines { get; set; } = [];

    /// <summary>
    /// Gets or sets the arguments used to execute the process
    /// </summary>
    public string? Arguments { get; set; }

    /// <summary>
    /// Gets or sets the executable path
    /// </summary>
    public string? ExecutablePath { get; set; }

    /// <summary>
    /// Gets or sets the standard error output
    /// </summary>
    public List<string> OutputErrorLines { get; set; } = [];

    /// <summary>
    /// Gets or sets the standard output
    /// </summary>
    public List<string> OutputStandardLines { get; set; } = [];

    /// <summary>
    /// Gets or sets the return code for the process
    /// </summary>
    public int ReturnCode { get; set; } = -1;

    /// <summary>
    /// Gets or sets the value indicating if the process succeeded
    /// </summary>
    public bool Succeeded { get; set; }

    /// <summary>
    /// Gets or sets the timeout used to execute the process
    /// </summary>
    public TimeSpan TimeOut { get; set; }
}