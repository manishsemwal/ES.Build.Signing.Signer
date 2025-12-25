// ---------------------------------------------------------------------------
// <copyright file="BootstrapCertsService.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ---------------------------------------------------------------------------

namespace Microsoft.Internal.Windows.Build.Signing.CertInstallation.Telemetry;

public sealed class BootstrapCertsService : IService
{
    ///<inheritdoc/>
    public string Name => "BootstrapCerts";

    ///<inheritdoc/>
    public string? AssemblyVersion { get; }

    /// <summary>
    /// Gets the properties of interest for reporting.
    /// </summary>
    /// <returns>A set of key value pairs to include in telemetry output.</returns>
    public IEnumerable<KVP> GetProperties()
    {
        yield return new KVP(nameof(AssemblyVersion), AssemblyVersion);
    }

    /// <summary>
    /// Initializes the BootstrapCerts service for reporting AppInsights data.
    /// </summary>
    public BootstrapCertsService()
    {
        Assembly executingAssembly = Assembly.GetExecutingAssembly();
        AssemblyVersion = executingAssembly?.GetName().Version?.ToString();

        // if assembly versioning is broken, try the file version
        if (!string.IsNullOrWhiteSpace(AssemblyVersion) && AssemblyVersion == "1.0.0.0")
        {
            try
            {
                string? assemblyLocation = executingAssembly?.Location;
                if (assemblyLocation is not null)
                {
                    FileVersionInfo fileVersion = FileVersionInfo.GetVersionInfo(assemblyLocation);
                    AssemblyVersion = fileVersion.FileVersion;
                }
            }
            catch
            {
                // not ideal, but it failed to load (probably because it is a single file executable)
            }
        }
    }
}
