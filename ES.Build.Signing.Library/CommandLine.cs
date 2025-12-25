// <copyright file="CommandLine.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Library;

using ES.Build.Signing.Library.Commands;

/// <summary>
/// Class used as the entry point to process commands.
/// </summary>
public static class CommandLine
{
    /// <summary>
    /// Execute the command using OptionsParser.
    /// </summary>
    /// <param name="args">The arguments</param>
    /// <returns>The exit code</returns>
    public static int Execute(string[] args)
    {
        ArgumentNullException.ThrowIfNull(args);

        return OptionsParser.Execute<
            AuthenticodeScriptSignCommand,
            AuthenticodeSignCommand,
            CertSubjectNameCommand,
            CheckScenarioCommand,
            ScanCommand,
            SignInfoGen,
            SnPolicyCheckCommand,
            StrongNameSignCommand,
            ValidateThumbprintsCommand,
            WriteThumbprintsCommand,
            WriteExpirationDateCommand,
            CabResign,
            InfResign,
            GenerateStaticResponseFileCommand>(args);
    }
}