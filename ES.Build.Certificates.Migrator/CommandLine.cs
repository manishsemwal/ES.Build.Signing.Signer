// <copyright file="CommandLine.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Certificates.Migrator;

using Microsoft.Internal.Windows.Tools.Build.Utilities;

/// <summary>
/// Entry point for the certificate migrator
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

        return OptionsParser.Execute<MigrateCommand>(args);
    }
}
