// <copyright file="InstallScenarioPassword.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.SignCertInstaller.Library.Types;

using System.Security.Cryptography;
using System.Text;
using ES.Build.Signing.Extensions;
using Newtonsoft.Json;

/// <summary>
/// Class used to store the password configuration
/// </summary>
public sealed class InstallScenarioPassword
{
    /// <summary>
    /// Gets or sets the algorithm used to generate the password
    /// </summary>
    [JsonProperty]
    public string? Algorithm { get; set; }

    /// <summary>
    /// Gets or sets the file path that will contain the password seed
    /// </summary>
    [JsonProperty]
    public string? FilePath { get; set; }

    /// <summary>
    /// Gets or sets the type of password input.
    /// Prompt: Prompts the user for the password
    /// CommandLine: Password to be supplied on the command line
    /// Algorithm: Password to be generated from [FilePath] data seed
    /// </summary>
    [JsonProperty]
    public string? Type { get; set; }

    /// <summary>
    /// Gets the password based on the configuration.
    /// Defaults to HODL.
    /// </summary>
    /// <returns>password</returns>
    public static string GetPassword(InstallScenarioPassword installScenarioPassword)
    {
        string? password = null;

        if (installScenarioPassword.Type is not null &&
            installScenarioPassword.Type.EqualsIgnoreCase("Algorithm") &&
            installScenarioPassword.Algorithm is not null)
        {
            if (installScenarioPassword.Algorithm.EqualsIgnoreCase("FileContent"))
            {
                if (installScenarioPassword.FilePath is not null)
                {
                    string resolvedFilePath = Environment.ExpandEnvironmentVariables(installScenarioPassword.FilePath);
                    string fileContents = File.ReadAllText(resolvedFilePath);

                    if (!string.IsNullOrWhiteSpace(fileContents))
                    {
                        string seed = fileContents;
                        byte[] hashBytes = SHA256.HashData(Encoding.UTF8.GetBytes(seed));
                        string hashString = string.Concat(hashBytes.Select(b => b.ToString("x2")));
                        password = new(hashString.Reverse().ToArray());
                    }
                 }
            }
        }

        return password ?? "HODL";
    }
}
