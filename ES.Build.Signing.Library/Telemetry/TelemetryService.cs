// <copyright file="TelemetryService.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Library.Telmetry;

using System.Diagnostics;
using System.Reflection;
using TDK;

/// <summary>
/// Class used to provide app-level metadata to the TDK
/// </summary>
public sealed class TelemetryService : IService
{
    /// <summary>
    /// Gets the name of the telemetry service
    /// </summary>
    public string Name { get; } = "TarValon";

    /// <summary>
    /// Initializes a new instance of the <see cref="TelemetryService"/> class
    /// </summary>
    public TelemetryService()
    {
        string? assemblyVersion = null;
        string path;
        string? location = Assembly.GetExecutingAssembly().Location;

        try
        {
            if (string.IsNullOrWhiteSpace(location))
            {
                string baseDir = AppContext.BaseDirectory;
                path = Path.Combine(baseDir, "signer.exe");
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

        Properties =
        [
            new KVP(nameof(assemblyVersion), assemblyVersion),
            new KVP(nameof(Environment.UserName), Variables.UserName),
            new KVP(nameof(Environment.UserDomainName), Variables.UserDomain)
        ];
    }

    /// <summary>
    /// Gets the properties for this telemetry context
    /// </summary>
    /// <returns></returns>
    public IEnumerable<KVP> GetProperties() => Properties;

    /// <summary>
    /// Gets the properties for this telemetry context
    /// </summary>
    internal KVP[] Properties { get; }
}