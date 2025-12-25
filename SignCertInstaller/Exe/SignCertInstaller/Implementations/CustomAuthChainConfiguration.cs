// <copyright file="CustomAuthChainConfiguration.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

// Ignore Spelling: Auth app

namespace ES.Build.Signing.SignCertInstaller.Implementations;

using Microsoft.Extensions.Logging;
using Microsoft.Internal.Windows.Tools.Auth.Implementations.AuthSources;

public class CustomAuthChainConfiguration : IARCAuthChainConfiguration, ICertificateAuthChainConfiguration, IUserAuthChainConfiguration
{
    public string? AuthScope
    {
        get => "https://vault.azure.net/.default";
        set => _ = value;
    }

    public string? ClientID
    {
        get => "872cd9fa-d31f-45e0-9eab-6e460a02d1f1";
        set => _ = value;
    }

    public Uri? RedirectUri
    {
        get => new("http://localhost");
        set => _ = value;
    }

    public bool? AllowInteractive
    {
        get => AppSettings.NonInteractive is false;
        set => AppSettings.NonInteractive = value is false;
    }

    public bool? IsConsole { get; set; } = true;

    public string? TenantID
    {
        get => AppSettings.TenantID;
        set => AppSettings.TenantID = value;
    }

    public string? SubjectName
    {
        get => AppSettings.AuthCertSubjectName;
        set => AppSettings.AuthCertSubjectName = value;
    }

    public string? StoreName
    {
        get => AppSettings.AuthCertStoreName;
        set => AppSettings.AuthCertStoreName = value;
    }

    public StoreLocation? StoreLocation
    {
        get => AppSettings.AuthCertStoreLocation;
        set => AppSettings.AuthCertStoreLocation = value;
    }

    public string? TenantName { get; set; } = "microsoft";

    public string[] AuthSourceNames { get; }
    public AppSettings AppSettings { get; }
    public string? PersistentCacheName { get; set; }

    public CustomAuthChainConfiguration(AppSettings appSettings, string[] authSourceNames)
    {
        AppSettings = appSettings ?? throw new ArgumentNullException(nameof(appSettings));
        AuthSourceNames = authSourceNames ?? throw new ArgumentNullException(nameof(authSourceNames));
    }

    public IAuthSource[] GetChain(ITelemetryContext? telemetry = null, ILogger? logger = null)
    {
        IAuthSource[] sources = new IAuthSource[AuthSourceNames.Length];

        for (int i = 0; i < AuthSourceNames.Length; i++)
        {
            sources[i] = AuthSourceNames[i] switch
            {
                "ARCAuthSource" => new ARCAuthSource(this, telemetry: telemetry, logger: logger),
                "CacheAuthSource" => new CacheAuthSource(this, telemetry: telemetry, logger: logger),
                "CertificateAuthSource" => new CertificateSNIAuthSource(this, telemetry: telemetry, logger: logger),
                "CertificateSNIAuthSource" => new CertificateSNIAuthSource(this, telemetry: telemetry, logger: logger),
                "DeviceLoginAuthSource" => new DeviceLoginAuthSource(this, telemetry: telemetry, logger: logger),
                "IntegratedAuthSource" => new IntegratedAuthSource(this, telemetry: telemetry, logger: logger),
                "InteractiveAuthSource" => new InteractiveAuthSource(this, telemetry: telemetry, logger: logger),
                "WAMSilentAuthSource" => new WAMSilentAuthSource(this, telemetry: telemetry, logger: logger),
                "WAMInteractiveAuthSource" => new WAMInteractiveAuthSource(this, telemetry: telemetry, logger: logger),
                _ => throw new InvalidOperationException($"Unknown AuthSource: {AuthSourceNames[i]}")
            };
        }

        return sources;
    }

    public bool IsValid()
    {
        return true;
    }
}
