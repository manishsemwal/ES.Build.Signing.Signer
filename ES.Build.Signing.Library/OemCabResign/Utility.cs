// <copyright file="Utility.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Library.OemCabResign;

using System.Text;

/// <summary>
/// Contains utility functions
/// </summary>
public class Utility
{
    /// <summary>
    /// Method that constructs standard output and error message.
    /// </summary>
    /// <param name="toolPath">Path to tooling</param>
    /// <param name="args">The args</param>
    /// <param name="result">Contains process information</param>
    /// <returns>The output message</returns>
    public static string ConstructOutputMessage(string toolPath, string args, ProcessHelperResult result)
    {
        StringBuilder messageLines = new();
        messageLines.AppendLine($"Running '{toolPath} {args}' resulted in failure");
        messageLines.AppendLine("Standard Output");
        foreach (string line in result.OutputStandardLines)
        {
            messageLines.AppendLine(line);
        }
        messageLines.AppendLine("Standard Error");
        foreach (string line in result.OutputErrorLines)
        {
            messageLines.AppendLine(line);
        }
        return messageLines.ToString();
    }
}