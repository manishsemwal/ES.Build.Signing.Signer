// ---------------------------------------------------------------------------
// <copyright file="Constants.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ---------------------------------------------------------------------------

namespace Microsoft.Internal.Windows.Build.Signing.CertInstallation;

internal static class Constants
{
    /// <summary>
    /// The instrumentation key used by AppInsights to identify the app.
    /// </summary>
    public const string InstrumentationKey = "bfad39c3-cbb7-4972-af4e-a1005517003e";

    /// <summary>
    /// Connection string for BootstrapCerts Application Insights.
    /// </summary>
    public const string TelemetryConnectionString =
        $"InstrumentationKey={InstrumentationKey};IngestionEndpoint=https://westus2-2.in.applicationinsights.azure.com/;LiveEndpoint=https://westus2.livediagnostics.monitor.azure.com/";

    /// <summary>
    /// The official build's default config file name (not a full path)
    /// </summary>
    public const string BuildDefaultConfigFileName = "build-default.config";

    /// <summary>
    /// The domain name for the secure environment
    /// </summary>
    public const string SecureEnvironmentDomainName = "SSC";
}