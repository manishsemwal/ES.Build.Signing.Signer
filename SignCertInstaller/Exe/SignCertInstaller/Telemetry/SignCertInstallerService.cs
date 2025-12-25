// <copyright file="SignCertInstallerService.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.SignCertInstaller.Telemetry;

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using TDK;

internal sealed class SignCertInstallerService : IService
{
    public string Name { get; } = nameof(SignCertInstaller);

    public string SignCertInstallerVersion { get; }

    private KVP[] Properties { get; }

    public SignCertInstallerService()
    {
        string? assemblyVersion = null;
        string path;
        string location = Assembly.GetExecutingAssembly().Location;

        try
        {
            if (string.IsNullOrWhiteSpace(location))
            {
                string baseDir = AppContext.BaseDirectory;
                path = Path.Combine(baseDir, "SignCertInstaller.exe");
            }
            else
            {
                path = location;
            }

            FileVersionInfo fileData = FileVersionInfo.GetVersionInfo(path);
            assemblyVersion = fileData.FileVersion;
        }
        catch (FileNotFoundException)
        {
            // if we cannot find the binary, that means we might be in a strange state
            // below can try a last ditch effort to load the version for the executing assembly
        }

        if (assemblyVersion is null)
        {
            string? version = Assembly.GetExecutingAssembly()?.GetName()?.Version?.ToString();
            assemblyVersion = version ?? "FailedToGetVersion";
        }

        SignCertInstallerVersion = assemblyVersion;

        Properties =
        [
            new KVP(nameof(SignCertInstallerVersion), SignCertInstallerVersion)
        ];
    }

    public IEnumerable<KVP> GetProperties() => Properties;
}
