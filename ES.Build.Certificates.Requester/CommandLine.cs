// <copyright file="CommandLine.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Certificates.Requester;

using Microsoft.Internal.Windows.Tools.Build.Utilities;

/// <summary>
/// Entry point for the certificate requester
/// </summary>
public static class CommandLine
{
    /// <summary>
    /// Execute the command using OptionsParser
    /// </summary>
    /// <param name="args">The arguments</param>
    /// <returns>The exit code</returns>
    public static int Execute(string[] args)
    {
        ArgumentNullException.ThrowIfNull(args);

        return OptionsParser.Execute<
            GenerateCertRequestsCommand,
            MergeCertRequestsCommand>(args);
    }
}
