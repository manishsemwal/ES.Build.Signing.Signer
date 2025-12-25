// <copyright file="KeyVaultClientFactory.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

// Ignore Spelling: app auth


namespace ES.Build.Signing.SignCertInstaller.Implementations;
using Polly.Retry;

/// <summary>
/// A factory for KeyVaultClients
/// </summary>
internal sealed class KeyVaultClientFactory : IKeyVaultClientFactory
{
    private AppSettings AppSettings { get; }
    private PolicyNames ConfigurationNames { get; }

    private IAuthChainFactory AuthChainFactory { get; }
    private IHttpClientBuilder HttpClientBuilder { get; }
    private IX509Wrapper CertWrapper { get; }
    private IPollyPolicies Policies { get; }
    private ISCILogger Log { get; }
    private ITelemetryContext TelemetryContext { get; }

    internal AuthenticationSettings? AuthenticationSettings { get; set; }

    // Defined constants
    private static string Scope { get; } = "https://vault.azure.net/.default";

    private Lazy<TokenCredential> LazyTokenCredential { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="KeyVaultClientFactory"/> class.
    /// </summary>
    public KeyVaultClientFactory(
        AuthenticationSettings? authenticationSettings,
        PolicyNames? names = null,
        AppSettings? appSettings = null,
        IAuthChainFactory? authChainFactory = null,
        IHttpClientBuilder? builder = null,
        IX509Wrapper? x509Wrapper = null,
        ISCILogger? logger = null,
        IPollyPolicies? policies = null,
        ITelemetryContext? telemetryContext = null)
    {
        AuthenticationSettings = authenticationSettings;
        ConfigurationNames = names ?? PollyPolicies.DefaultPolicyNames;

        AppSettings = appSettings ?? AppSettings.Instance;
        HttpClientBuilder = builder ?? new HttpClientBuilder(policies);
        CertWrapper = x509Wrapper ?? new X509Wrapper(null, telemetryContext);
        Policies = policies ?? PollyPolicies.Instance;
        AuthChainFactory = authChainFactory ?? new AuthChainFactory();
        TelemetryContext = telemetryContext ?? Telemetry.TelemetryContext.Instance;
        Log = logger ?? SCILogger.Instance;

        // This can now be multi threaded, we should only try to get 1 token at a time
        // If we already have a token, we should return that cached instead
        LazyTokenCredential = new(() => GetTokenCredential(), LazyThreadSafetyMode.ExecutionAndPublication);
    }

    /// <summary>
    /// Creates and returns a KeyVaultClient
    /// </summary>
    /// <param name="uri">KeyVault uri to connect to.</param>
    /// <returns>The secret client.</returns>
    public SecretClient GetClient(Uri uri)
    {
        return CreateKeyVaultClient(uri);
    }

    /// <summary>
    /// Creates the key vault client
    /// </summary>
    private SecretClient CreateKeyVaultClient(Uri uri)
    {
        TokenCredential credential = LazyTokenCredential.Value;
        SecretClientOptions options = new()
        {
            Diagnostics =
            {
                ApplicationId = nameof(SignCertInstaller),
                IsLoggingContentEnabled = false,
                IsDistributedTracingEnabled = true,
            },
            // https://learn.microsoft.com/en-us/azure/key-vault/general/overview-throttling#how-to-throttle-your-app-in-response-to-service-limits
            Retry =
            {
                Delay = TimeSpan.FromSeconds(2),
                MaxDelay = TimeSpan.FromSeconds(16),
                MaxRetries = 5,
                Mode = RetryMode.Exponential
             }
        };

        return new SecretClient(
            uri,
            credential,
            options);
    }

    /// <summary>
    /// Gets an access token for a key vault client based on the scenario as defined in AppSettings.
    /// </summary>
    /// <returns>The access token.</returns>
    internal TokenCredential GetTokenCredential()
    {
        using var w = TelemetryContext.WatchMethod();
        if (AuthenticationSettings is null || AppSettings.OverrideRequestConfigAuthSettings)
        {
            AuthenticationSettings = ResolveAuthenticationSettings();
        }

        AsyncRetryPolicy retryPolicy = Policies.Get<AsyncRetryPolicy>(ConfigurationNames.MsalRetryPolicyName);

        try
        {
            IAuthChainConfiguration? configuration = null;
            switch (AuthenticationSettings.Type)
            {
                case AuthenticationType.AzureARC:
                    ARCAuthChainConfiguration arcConfiguration = new()
                    {
                        TenantID = AuthenticationSettings.TenantID
                    };

                    configuration = arcConfiguration;

                    break;
                case AuthenticationType.Certificate:
                    // this must not be null at this point or we have a problem
                    ArgumentNullException.ThrowIfNull(AuthenticationSettings.AuthCertSubjectName, nameof(AuthenticationSettings.AuthCertSubjectName));

                    // ensure subject name is prefaced by the common name prefix
                    string subjectName = AuthenticationSettings.AuthCertSubjectName;
                    if (subjectName.StartsWith("CN=", StringComparison.OrdinalIgnoreCase) is false)
                    {
                        subjectName = "CN=" + subjectName;
                    }

                    CertificateAuthChainConfiguration certConfiguration = new()
                    {
                        SubjectName = subjectName
                    };

                    // use the array, but we have to search the cert store to see if it is there first
                    foreach (var location in AuthenticationSettings.AuthCertLocations ?? [])
                    {
                        X509Certificate2Collection storeCerts = CertWrapper.GetStoreCertificates(location.AuthCertStoreName, location.AuthCertStoreLocation ?? StoreLocation.CurrentUser);
                        // we have to remove the CN= for the subject name or the cert will not be found.
                        X509Certificate2Collection foundCerts = storeCerts.Find(X509FindType.FindBySubjectName, subjectName.Substring(3), validOnly: false);

                        if (foundCerts.Count > 0)
                        {
                            // set the values
                            certConfiguration.StoreName = location.AuthCertStoreName;
                            certConfiguration.StoreLocation = location.AuthCertStoreLocation ?? StoreLocation.CurrentUser;

                            // we found this cert exists, so we are good to go.
                            break;
                        }
                        else
                        {
                            Log.Verbose($"⚠️ Authentication Certificate {subjectName} not found at {location.AuthCertStoreLocation}\\{location.AuthCertStoreName}");
                            TelemetryContext.Warning("Authentication Certificate not found in location",
                            [
                                new KVP("SubjectName", subjectName),
                                new KVP("StoreName", location.AuthCertStoreName),
                                new KVP("StoreLocation", location.AuthCertStoreLocation?.ToString())
                            ]);

                            Log.Error($"ℹ️ Dumping Certifications in store {location.AuthCertStoreLocation}\\{location.AuthCertStoreName}");
                            foreach (X509Certificate2 cert in storeCerts)
                            {
                                Log.Error($"ℹ️ {cert.Subject} {cert.Thumbprint}");
                            }
                        }
                    }

                    if(certConfiguration.StoreName is null || certConfiguration.StoreLocation is null)
                    {
                        Log.Error($"🛑 Authentication Certificate '{subjectName}' not found in any location");

                        SignCertInstallerException exc = new($"Authentication Certificate '{subjectName}' not found in any location");
                        TelemetryContext.Failed(exc,
                        [
                            new KVP("SubjectName", subjectName),
                        ]);

                        throw exc;
                    }

                    configuration = certConfiguration;

                    break;
                case AuthenticationType.User:
                    UserAuthChainConfiguration userConfiguration = new(useTokenCredentialAuthSources: true)
                    {
                        AllowInteractive = AuthenticationSettings.AllowInteractive,
                        PersistentCacheName = "SignCertInstaller",
                        IsConsole = true
                    };

                    configuration = userConfiguration;

                    break;
                case AuthenticationType.ManagedIdentity:
                    ManagedIdentityAuthChainConfiguration managedConfiguration = new();

                    configuration = managedConfiguration;
                    break;
                case AuthenticationType.Custom:
                    CustomAuthChainConfiguration customConfiguration = new(AppSettings, AuthenticationSettings.AuthSources)
                    {
                        AllowInteractive = AuthenticationSettings.AllowInteractive,
                        IsConsole = true
                    };

                    configuration = customConfiguration;
                    break;
                default:
                    SignCertInstallerException exd = new($"Scenario {AuthenticationSettings.Type} not defined.");
                    TelemetryContext.Failed(exd);
                    throw exd;
            }

            // set defaults
            configuration.ClientID = AuthenticationSettings.ClientID;
            configuration.AuthScope = Scope;
            configuration.TenantName = AuthenticationSettings.TenantName;

            IAuthChain chain = AuthChainFactory.CreateAuthChain(configuration);

            return retryPolicy.ExecuteAsync(async () => await chain.GetTokenCredentialAsync(TelemetryContext, Log).ConfigureAwait(false))
                .ConfigureAwait(false)
                .GetAwaiter().GetResult();
        }
        catch (Exception ex)
        {
            TelemetryContext.Failed("Failed to get access token.", ex);
            throw;
        }
    }

    private AuthenticationSettings ResolveAuthenticationSettings()
    {
        // Create an initial object with values from AppSettings since override is true.
        // AuthCertSubjectName, AuthCertStoreName and AuthCertStoreLocation are mandatory if override is true,
        // hence they are just picked from AppSettings.
        // Properties like ClientID, TenantID, TenantName are not mandatory and hence can be re-evaluated further.
        AuthenticationSettings newAuthSettings = new()
        {
            AllowInteractive = AppSettings.OfficialBuild is false,
            AuthCertLocations =
            [
                new AuthCertLocation
                {
                    AuthCertStoreLocation = AppSettings.AuthCertStoreLocation,
                    AuthCertStoreName = AppSettings.AuthCertStoreName,
                }
            ],
            AuthCertSubjectName = AppSettings.AuthCertSubjectName,
            AuthCertStoreName = AppSettings.AuthCertStoreName,
            AuthCertStoreLocation = AppSettings.AuthCertStoreLocation,
            ClientID = AppSettings.ClientID,
            TenantID = AppSettings.TenantID,
            TenantName = AppSettings.TenantName,
            Type =
                AppSettings.UseAuthCert ? AuthenticationType.Certificate :
                AppSettings.UseAzureARC ? AuthenticationType.AzureARC : AuthenticationType.User
        };

        if (AuthenticationSettings is not null && AppSettings.OverrideRequestConfigAuthSettings)
        {
            // The scenario already has AuthenticationSettings defined.
            // Use the existing values from AuthenticationSettings if there's no override value provided.

            // If the new auth settings ClientID is DefaultClientID, that means there was no override provided for ClientID.
            // Check if we have ClientID from AuthenticationSettings.
            //  - If so, update new auth settings with AuthenticationSettings.ClientID whose value is defined in the request file.
            if (newAuthSettings.ClientID.EqualsIgnoreCase(AppSettings.DefaultClientID) &&
                AuthenticationSettings.ClientID is not null)
            {
                newAuthSettings.ClientID = AuthenticationSettings.ClientID;
            }

            newAuthSettings.TenantID ??= AuthenticationSettings.TenantID;
            newAuthSettings.TenantName ??= AuthenticationSettings.TenantName;
        }

        return newAuthSettings;
    }
}