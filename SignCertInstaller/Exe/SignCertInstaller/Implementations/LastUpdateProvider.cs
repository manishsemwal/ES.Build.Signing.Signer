// <copyright file="LastUpdateProvider.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

// Ignore Spelling: Thumbprints

namespace ES.Build.Signing.SignCertInstaller.Implementations;

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography.X509Certificates;
using System.Threading;
using System.Threading.Tasks;
using ES.Build.Signing.SignCertInstaller.Interfaces;
using ES.Build.Signing.Utilities;
using Microsoft.Internal.Windows.Tools.Build.Utilities;
using Microsoft.Internal.Windows.Tools.Utilities.Certificates;
using Microsoft.Internal.Windows.Tools.Utilities.Certificates.Interfaces;
using Newtonsoft.Json;
using TDK;

/// <summary>
/// Creates this object
/// </summary>
/// <param name="certFactory">The certificate wrapper</param>
/// <param name="clientBuilder">The http client builder</param>
/// <param name="telemetryContext">The telemetry context</param>
#pragma warning disable CA1801 // Review unused parameters - used by unit tests
internal sealed class LastUpdateProvider(
    ICertificateFactory? certFactory = null,
    IHttpClientBuilder? clientBuilder = null,
    ITelemetryContext? telemetryContext = null) : ILastUpdateProvider
{
    /// <summary>
    /// Singleton self-building instance.
    /// </summary>
    public static LastUpdateProvider Instance = new();

    internal static readonly string TokenFolderPath = Environment.ExpandEnvironmentVariables(@"%OSBuildToolsRoot%\.machinedata\%_BuildArch%%_BuildType%\signing\tokens");

    private ICertificateFactory CertFactory { get; } = certFactory ?? new CertificateFactory();
    private IHttpClientBuilder ClientBuilder { get; } = clientBuilder ?? new HttpClientBuilder();
    private ITelemetryContext TelemetryContext { get; } = telemetryContext ?? Telemetry.TelemetryContext.Instance;

    /// <inheritdoc/>
    public async Task<TokenState> NeedsUpdate(Scenario scenario)
    {
        ArgumentNullException.ThrowIfNull(scenario, nameof(scenario));

        TokenState result = TokenState.Fresh;
        LastUpdateToken? token = null;
        List<KVP> extraContext = [];
        List<MVP> extraMetrics = [];

        // add some basic data
        extraContext.AddRange(
        [
            new KVP(nameof(scenario.Name), scenario.Name),
            new KVP(nameof(scenario.LastUpdateUri), scenario.LastUpdateUri?.ToString() ?? "<null>")
        ]);

        // start telemetry
        using var w = TelemetryContext.WatchMethod(extraContext);

        try
        {
            // no last update uri, means we must always update
            if (scenario.LastUpdateUri is null)
            {
                result = TokenState.NoLastUpdateUri;
                return result;
            }
            else
            {
                token = GetLastUpdateToken(scenario);
            }

            // if we don't have a token, we must update
            if (token is null)
            {
                result = TokenState.NotFound;
                return result;
            }

            // check token version
            if (token.Version != LastUpdateToken.CurrentVersion)
            {
                extraContext.AddRange(
                [
                    new KVP("CurrentVersion", LastUpdateToken.CurrentVersion),
                    new KVP("TokenVersion", token.Version)
                ]);
                result = TokenState.MismatchedVersion;
                return result;
            }

            // if update url changed locations
            if (!scenario.LastUpdateUri.ToString().EqualsIgnoreCase(token.LastUpdateUri))
            {
                result = TokenState.UriChanged;
                return result;
            }

            DateTimeOffset? lastUpdateTime = await GetLastUpdateTime(scenario).ConfigureAwait(false);

            // if we fail to get a time from the last update url, we will also require an update
            if (lastUpdateTime is null)
            {
                result = TokenState.FailedToGetLastUpdateTime;
                return result;
            }

            // if our token is old, we need to update
            if (token.InstallTime < lastUpdateTime)
            {
                extraContext.AddRange(
                [
                    new KVP("InstallTime", token.InstallTime.ToString(CultureInfo.InvariantCulture)),
                    new KVP("LastUpdateTime", lastUpdateTime.ToString())
                ]);
                result = TokenState.Stale;
                return result;
            }

            // check if the token is old or corrupt. Certs should be installed
            if (0 == (token.CertNameThumbprints?.Count ?? 0))
            {
                result = TokenState.ThumbprintsEmptyOrNull;
                return result;
            }

            // if the certs are not installed locally
            List<string> missingCerts = ValidateInstalled(token);
            if (missingCerts.Count > 0)
            {
                extraContext.Add(
                    new KVP("MissingThumbprints", JsonConvert.SerializeObject(missingCerts))
                );
                extraMetrics.Add(
                    new MVP("MissingCertCount", missingCerts.Count)
                );

                result = TokenState.CertificatesMissingFromStore;
            }

            return result;
        }
        finally
        {
            string message = result == TokenState.Fresh ?
                "Token is Fresh" :
                "Token was not valid";

            extraContext.Add(
                new KVP(nameof(TokenState), result.ToString())
            );

            // emit the message
            TelemetryContext.Info(message, context: extraContext, metrics: extraMetrics);
        }
    }

    /// <inheritdoc/>
    public Uri? GetLastUsedKeyVault(Scenario scenario)
    {
        ArgumentNullException.ThrowIfNull(scenario, nameof(scenario));

        // start telemetry
        using var w = TelemetryContext.WatchMethod();

        LastUpdateToken? token = GetLastUpdateToken(scenario);

        if (token is null)
        {
            TelemetryContext.Info("No token for scenario, can't get last used key vault.", [
                new KVP(nameof(Scenario.Name), scenario.Name)
            ]);

            return null;
        }

        // ensure the URI is valid
        Uri? lastUpdateUri = Uri.IsWellFormedUriString(token.LastUsedUri, UriKind.Absolute) ? new Uri(token.LastUsedUri) : null;

        string telemetryMessage = lastUpdateUri is null
            ? "Token didn't have a valid last key vault uri to use."
            : "Token has a last update uri";

        TelemetryContext.Info(telemetryMessage, [
            new KVP(nameof(Scenario.Name), scenario.Name),
            new KVP(nameof(LastUpdateToken.LastUsedUri), token.LastUsedUri ?? "<NULL>")
        ]);

        return lastUpdateUri;
    }

    /// <inheritdoc/>
    public void SetToken(Scenario scenario, DateTimeOffset installTime, string source, Dictionary<string, X509Certificate2> certificatesInstalled)
    {
        ArgumentNullException.ThrowIfNull(scenario, nameof(scenario));
        ArgumentNullException.ThrowIfNullOrEmpty(source, nameof(source));

        LastUpdateToken token = new()
        {
            Version = LastUpdateToken.CurrentVersion,
            InstallTime = installTime,
            LastUsedUri = source,
            SetName = scenario.SetName,
            SetType = scenario.SetCertificateType,
            LastUpdateUri = scenario.LastUpdateUri?.ToString(),
            StoreName = scenario.StoreName,
            StoreLocation = scenario.StoreLocation ?? CertificateLoader.LeafStoreLocation,
            CertNameThumbprints = certificatesInstalled
                .ToDictionary(kvp => kvp.Key, kvp => kvp.Value.Thumbprint)
                ?? []
        };

        string tokenPath = CreateTokenFileName(scenario);
        string tokenContents = JsonConvert.SerializeObject(token);

        try
        {
            RetryFileHelper.WriteAllText(tokenPath, tokenContents, TelemetryContext.Warning);
        }
#pragma warning disable CA1031 // Do not catch general exception types
        catch (Exception e)
        {
            TelemetryContext.Failed("Failed to write token file", e,
            [
                new KVP("TokenPath", tokenPath)
            ]);
        }
#pragma warning restore CA1031 // Do not catch general exception types
    }

    /// <inheritdoc/>
    public void RefreshTokenFileTime(Scenario scenario, DateTimeOffset refreshTime)
    {
        ArgumentNullException.ThrowIfNull(scenario, nameof(scenario));

        string tokenPath = CreateTokenFileName(scenario);
        try
        {
            RetryFileHelper.UpdateFileWriteTime(tokenPath, refreshTime, TelemetryContext.Warning);
        }
#pragma warning disable CA1031 // Do not catch general exception types
        catch (Exception e)
        {
            TelemetryContext.Failed("Failed to update last write time of token file", e,
            [
                new KVP("TokenPath", tokenPath)
            ]);
        }
#pragma warning restore CA1031 // Do not catch general exception types
    }

    /// <inheritdoc/>
    public void RemoveToken(Scenario scenario)
    {
        ArgumentNullException.ThrowIfNull(scenario, nameof(scenario));

        string tokenPath = CreateTokenFileName(scenario);
        try
        {
            RetryFileHelper.DeleteFile(tokenPath, TelemetryContext.Warning);
        }
#pragma warning disable CA1031 // Do not catch general exception types
        catch (Exception e)
        {
            TelemetryContext.Failed("Failed to delete token file", e,
            [
                new KVP("TokenPath", tokenPath)
            ]);
        }
#pragma warning restore CA1031 // Do not catch general exception types
    }

    /// <inheritdoc/>
    public Dictionary<string, string>? GetTestCertificateThumbprints(Scenario scenario)
    {
        ArgumentNullException.ThrowIfNull(scenario, nameof(scenario));

        LastUpdateToken? token = GetLastUpdateToken(scenario);

        return token?.CertNameThumbprints;
    }

    /// <summary>
    /// Composes the token file name.
    /// </summary>
    /// <param name="scenario">The install scenario.</param>
    /// <returns>The token name based on the token file for the install scenario.</returns>
    internal static string CreateTokenFileName(Scenario scenario) =>
        LongPath.Combine(TokenFolderPath, $"{scenario.Name}-{scenario.SetCertificateType}.token");

    /// <summary>
    /// Gets the datetime from the token for the specified install scenario.
    /// </summary>
    /// <param name="scenario">The install scenario.</param>
    /// <returns>The datetime from the token or null if there is no valid token.</returns>
    private LastUpdateToken? GetLastUpdateToken(Scenario scenario)
    {
        string tokenPath = CreateTokenFileName(scenario);
        if (RetryFileHelper.FileExists(tokenPath))
        {
            string tokenText = "Failed to Read";
            try
            {
                tokenText = RetryFileHelper.ReadAllText(tokenPath, TelemetryContext.Warning);
                return JsonConvert.DeserializeObject<LastUpdateToken>(tokenText);
            }
#pragma warning disable CA1031 // Do not catch general exception types
            catch (Exception e)
            {
                // clear path if it fails to parse
                TelemetryContext.Warning("Token text was invalid, clearing file", e,
                [
                    new KVP("Text", tokenText)
                ]);
                RemoveToken(scenario);
            }
#pragma warning restore CA1031 // Do not catch general exception types
        }

        return null;
    }

    internal List<string> ValidateInstalled(LastUpdateToken token)
    {
        List<string> missingThumbprints = [];

        IX509Wrapper wrapper = CertFactory.CreateX509Wrapper(TelemetryContext);

        X509Certificate2Collection leafCertificates = wrapper.GetStoreCertificates(token.StoreName, token.StoreLocation);
        X509Certificate2Collection intermediateCertificates = wrapper.GetStoreCertificates(CertificateLoader.IntermediateStorePair.StoreName, CertificateLoader.IntermediateStorePair.StoreLocation);
        X509Certificate2Collection rootCertificates = wrapper.GetStoreCertificates(CertificateLoader.RootStorePair.StoreName, CertificateLoader.RootStorePair.StoreLocation);

        X509Certificate2Collection allCertificates =
        [
            .. leafCertificates ?? [],
            .. intermediateCertificates ?? [],
            .. rootCertificates ?? [],
        ];

        DateTime currentTime = DateTime.Now;

        foreach (var kvp in token.CertNameThumbprints ?? [])
        {
            List<X509Certificate2> certsWithThumbprint = allCertificates
                .Find(X509FindType.FindByThumbprint, kvp.Value, validOnly: false) // valid means valid root, not valid time window
                .Cast<X509Certificate2>()
                .Where(cer => cer.NotBefore <= currentTime && currentTime <= cer.NotAfter) // check time window here
                .ToList();

            if (certsWithThumbprint.Count == 0)
            {
                missingThumbprints.Add(kvp.Value);
            }
        }

        return missingThumbprints;
    }

    /// <summary>
    /// Gets the datetime from last update uri.
    /// </summary>
    /// <param name="scenario">The install scenario.</param>
    /// <returns>The datetime from last update uri or null if there was a failure for any reason.</returns>
    internal async Task<DateTimeOffset?> GetLastUpdateTime(Scenario scenario)
    {
        // don't look if we don't have a value
        if (scenario.LastUpdateUri is null)
        {
            return null;
        }

        HttpResponseMessage? response = null;
        try
        {
            using IHttpClient client = ClientBuilder.Create();
            using CancellationTokenSource cancellationSource = new(TimeSpan.FromSeconds(30));
            response = await client.GetAsync(scenario.LastUpdateUri, cancellationSource.Token).ConfigureAwait(false);

            response.EnsureSuccessStatusCode();

            string tokenContent = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            return DateTimeOffset.Parse(tokenContent, CultureInfo.InvariantCulture);
        }
#pragma warning disable CA1031 // Do not catch general exception types
        catch (Exception e)
        {
            TelemetryContext.Warning($"Unable to retrieve token from {nameof(scenario.LastUpdateUri)}",
            [
                new KVP("ExceptionMessage", e.Message),
                new KVP(nameof(HttpStatusCode), response?.StatusCode.ToString())
            ]);

            return null;
        }
#pragma warning restore CA1031 // Do not catch general exception types
    }
}