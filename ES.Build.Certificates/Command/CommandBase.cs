// <copyright file="CommandBase.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

// Ignore Spelling: Eku cred

namespace ES.Build.Certificates.Command;

using System.ComponentModel;
using System.Text;
using System.Threading.Tasks;
using Azure.Core;
using Azure.Identity;
using Azure.Security.KeyVault.Certificates;
using ES.Build.Certificates.Configuration;
using ES.Build.Certificates.Configuration.Esrp;
using ES.Build.Certificates.Enums;
using ES.Build.Certificates.Exceptions;
using ES.Build.Certificates.Interfaces;
using ESRP.Gateway.Client.Abstractions.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Identity.Client.Platforms.Features.DesktopOs.Kerberos;
using Microsoft.Internal.Windows.Tools.Auth.Implementations;
using Microsoft.Internal.Windows.Tools.Auth.Interfaces;
using Microsoft.Internal.Windows.Tools.Build.Utilities;
using Pkita.Gateway.Client;
using static ES.Build.Certificates.Command.AppSettings;

/// <summary>
/// Command line options to create Windows test certificates.
/// </summary>
[SupportSpaceAsOptionValueSeparator]
public abstract class CommandBase : OptionsParser
{
    /// <summary>
    /// Allows interactive Azure credential methods.
    /// </summary>
    [DefaultValue(false)]
    [Description("Optional: Allows interactive Azure credential methods")]
    [Aliases("i")]
    public bool AllowInteractive { get; set; }

    /// <summary>
    /// Azure Key Vault URI.
    /// </summary>
    [DefaultValue(null)]
    [Description("Optional: The URI of the Azure Key Vault to store the self-signed certificates")]
    [Aliases("akv")]
    public Uri? AzureKeyVault { get; set; }

    /// <summary>
    /// String appended to certificate friendly name.
    /// </summary>
    [Description("Optional: String appended to certificate friendly name")]
    [DefaultValue("")]
    [Aliases("s")]
    public string? FriendlyNameSuffix { get; set; }

    /// <summary>
    /// Regex used to filter certificates by name.
    /// </summary>
    [Description("Optional: Regex used to filter certificates by name.")]
    [DefaultValue(".*")]
    [Aliases("cf")]
    public string? CertificateNameFilter {  get; set; }

    /// <summary>
    /// Regex used to filter certificates by name.
    /// </summary>
    [Description("Optional: If set, will attempt to submit CSRs to the configured CA.")]
    [DefaultValue(false)]
    [Aliases("sca")]
    public bool SubmitToCA { get; set; }

    /// <summary>
    /// Logger for the command.
    /// </summary>
    internal ILogger? Logger { get; set; }

    /// <summary>
    /// Certificate client for Azure Key Vault.
    /// </summary>
    internal CertificateClient? AzureClient { get; set; } = null;

    /// <summary>
    /// Options for the Azure Key Vault client.
    /// </summary>
    internal CertificateClientOptions ClientOptions { get; set; } = new();

    /// <summary>
    /// Options for the Azure credential.
    /// </summary>
    internal TokenCredential? Credential { get; set; }

    internal ICertificateFileAndStoreWrapper? X509StoreWrapper { get; set; }

    internal const string CertEnrollReqStore = "REQUEST";

    internal ICertificateRequestSubmitter? CertificateRequestSubmitter { get; set; }

    internal Guid SessionId { get; set; } = Guid.NewGuid();

    /// <summary>
    /// This is the method that gets called once arguments are fully parsed.
    /// </summary>
    /// <returns>The exit code for the command - zero is success.</returns>
    protected override int Run()
    {
        return RunAsync().GetAwaiter().GetResult();
    }

    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1031:Do not catch general exception types", Justification = "<Pending>")]
    internal async Task<int> RunAsync()
    {
        ErrorCode exitCode = ErrorCode.None;
        string exitMsg = string.Empty;

        try
        {
            // Setup logging
            using ILoggerFactory loggerFactory = LoggerFactory.Create(builder => builder.AddConsole().SetMinimumLevel(LogLevel.Debug));
            Logger = loggerFactory.CreateLogger("WindowsTestCertificateLogger");

            LoadConfiguration();

            // Call concrete command class to get the list of tasks
            List<Task<ICertificateOperationResult>> tasks = await RunCommandAsync().ConfigureAwait(false);

            // Process the results
            StringBuilder sb = new($"{nameof(SessionId)}: {SessionId}\n");
            int failCount = 0;
            int successCount = 0;
            foreach (Task<ICertificateOperationResult> task in tasks)
            {
                // This will return the value immediately because the task
                // was already awaited by Task.WhenAll()
                ICertificateOperationResult result = await task.ConfigureAwait(false);
                _ = result.Success ? successCount++ : failCount++;
                if (!result.Success || Verbose)
                {
                    exitCode = !result.Success ? ErrorCode.OneOrMoreCertificateOperationsFailed : exitCode;
                    sb.AppendLine(result.ToString(Verbose));
                }
            }

            string summaryString = $"{Environment.NewLine}Summary:{Environment.NewLine}" +
                $"✅ ({successCount}) successful certificate operations{Environment.NewLine}" +
                $"⚠️ ({failCount}) failed certificate operations";

            sb.AppendLine(summaryString);

            exitMsg += sb.ToString();
        }
        catch (CertificateRequestFolderException e)
        {
            exitCode = ErrorCode.CertificateRequestFolderError;
            exitMsg = $"Exception when creating request directory:{Environment.NewLine}{e}";
        }
        catch (Exception e) when (e is ArgumentException or ArgumentNullException)
        {
            exitCode = ErrorCode.BadArguments;
            exitMsg += $"Invalid arguments:{Environment.NewLine}{e}";
        }
        catch (Exception e) when (e is DirectoryNotFoundException or FileNotFoundException)
        {
            exitCode = ErrorCode.FileNotFound;
            exitMsg += $"Failed to find file or directory:{Environment.NewLine}{e}";
        }
        catch (Exception e)
        {
            exitCode = ErrorCode.UnhandledException;
            exitMsg += $"Unhandled exception:{Environment.NewLine}{e}";
        }
        finally
        {
            exitMsg += $"\nCommand will return with exit code: '{(int)exitCode}'";
            Logger?.Log(LogLevel.Critical, exitMsg);
            Console.Error.WriteLine(exitMsg);
        }

        return (int)exitCode;
    }

    internal abstract Task<List<Task<ICertificateOperationResult>>> RunCommandAsync();

    /// <summary>
    /// Load configuration settings from appsettings.json
    /// </summary>
    public void LoadConfiguration()
    {
        IConfigurationRoot config = new ConfigurationBuilder()
            .AddJsonFile("appsettings.json", true)
            .Build();

        AppSettings settings = new();
        config.Bind(settings);

        ClientOptions.Retry.Delay = settings.AkvRetry.Delay;
        ClientOptions.Retry.MaxDelay = settings.AkvRetry.MaxDelay;
        ClientOptions.Retry.MaxRetries = settings.AkvRetry.MaxRetries;
        ClientOptions.Retry.Mode = settings.AkvRetry.Mode;

        // TODO: We should consider adding pipeline cred to Windows.Tools.Auth and using that lib instead.
        Credential ??=
            AllowInteractive
            ? new InteractiveBrowserCredential() // Always use interactive browser if requested
            : settings.Auth is not null
                ? GetTokenCredential(settings.Auth)
                // Fallback to null for no auth cases
                : null;

        if (SubmitToCA)
        {
            CertificateRequestSubmitter ??= new PkitaCertificateRequestSubmitter(BuildPkitaClient(settings.PkitaConfiguration, null, Logger));
        }
    }

    /// <summary>
    /// Builds a PKITA gateway client.
    /// </summary>
    /// <param name="pkitaConfig"></param>
    /// <param name="credential"></param>
    /// <param name="logger"></param>
    /// <returns>A configured <see cref="PkitaGatewayClient"/> instance for PRSS certificate operations.</returns>
    internal static PkitaGatewayClient BuildPkitaClient(
        PkitaSettings pkitaConfig,
        TokenCredential? credential = null,
        ILogger? logger = null)
    {
        ArgumentNullException.ThrowIfNull(pkitaConfig);
        ArgumentNullException.ThrowIfNull(pkitaConfig.EsrpConfig);
        ArgumentNullException.ThrowIfNull(pkitaConfig.EsrpConfig.ClientId);
        ArgumentNullException.ThrowIfNull(pkitaConfig.EsrpConfig.RequestSigningCert);
        ArgumentException.ThrowIfNullOrEmpty(pkitaConfig.EsrpConfig.TenantId, nameof(pkitaConfig.EsrpConfig.TenantId));

        // ESRP keyvault credential
        TokenCredential esrpKeyvaultCredential = credential ?? GetTokenCredential(pkitaConfig.PkitaAkvAuth);

        // Get certificate provider info for ESRP request signing cert
        CertificateSourceInfo requestCertInfo = pkitaConfig.EsrpConfig.RequestSigningCert;
        CertificateConfigHandler configHandler = new();
        IClientCertificateProvider requestSigningCertProvider = configHandler.GetCertificateProvider(
            requestCertInfo,
            esrpKeyvaultCredential,
            logger);

        // Esrp client identity credential
        TokenCredential esrpIdentityCred = credential ?? GetTokenCredential(pkitaConfig.PkitaClientAuth);

        // Load tenant information
        string tenant = pkitaConfig.EsrpConfig.TenantId;

        // Determine the ESRP registration ID to use. If an explicit one is not provided, use the client ID.
        // (old behavior before ESRP supported auth identities with client IDs != ESRP client IDs).
        string esrpRegistrationId = string.IsNullOrWhiteSpace(pkitaConfig.EsrpConfig.EsrpClientId)
            ? pkitaConfig.EsrpConfig.ClientId
            : pkitaConfig.EsrpConfig.EsrpClientId;

        // Use endpoint from config if provided, otherwise use PPE endpoint
        Uri endpoint = pkitaConfig.EsrpConfig.AADAuthorityBaseUri.IsNullOrEmpty()
            ? PkitaGatewayClientOptions.PpeEndpoint
            : new Uri(pkitaConfig.EsrpConfig.AADAuthorityBaseUri);

        PkitaGatewayClientOptions options = new(esrpRegistrationId, requestSigningCertProvider)
        {
            Diagnostics =
            {
                IsLoggingContentEnabled = true,
                IsDistributedTracingEnabled = true,
            },
            TenantId = tenant,
            ResourceId = endpoint,
            EsrpBaseUri = endpoint,
        };

        return new PkitaGatewayClient(esrpIdentityCred, options);
    }

    private static TokenCredential GetTokenCredential(IAuthChainConfiguration authChainConfig)
    {
        if (!authChainConfig.IsValid())
        {
            throw new ArgumentException("Authentication configuration is invalid.");
        }

        AuthChainFactory authChainFactory = new();
        IAuthChain chain = authChainFactory.CreateAuthChain(authChainConfig);
        return chain.GetChainedTokenCredential();
    }
}