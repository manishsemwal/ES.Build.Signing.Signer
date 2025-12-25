// <copyright file="TelemetryContext.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Library.Telmetry;

using ES.Build.Signing.Library.Telemetry;
using Microsoft.ApplicationInsights.Extensibility;
using TDK;

/// <summary>
/// A context for providing Application Insights telemetry via TDK
/// </summary>
internal static class TelemetryContext
{
    /// <summary>
    /// Gets the telemetry context
    /// </summary>
    public static ITelemetryContext Telemetry => LazyTelemetry.Value;

    /// <summary>
    /// Gets or sets the Instrumentation Key.
    /// This is the Applications Insights key that your events will be logged to.
    /// Set this to override the default. Empty will swallow the telemetry which is useful if you are running unit tests.
    /// </summary>
    public static string InstrumentationKey { get; set; } = "c58f1702-a22b-48a5-bd6f-66044b43821a";

    /// <summary>
    /// Initializes the telemetry context
    /// </summary>
    private static readonly Lazy<ITelemetryContext> LazyTelemetry = new(() =>
    {
        TelemetryConfiguration configuration = new()
        {
            // By forcing to westus, this will eliminate a hop thru central US.
            ConnectionString = $"InstrumentationKey={InstrumentationKey};IngestionEndpoint=https://westus3-1.in.applicationinsights.azure.com/"
        };

        if (!string.IsNullOrWhiteSpace(Variables.SyntheticSource))
        {
            configuration.TelemetryProcessorChainBuilder.Use(parent => new SyntheticTelemetryFilter(parent));
        }

        return TelemetryFactory.CreateTelemetryContext(
            workflow: new TelemetryWorkflow(Variables.SessionGuid),
            service: new TelemetryService(),
            loggerConstructors:
            [
                DelayedApplicationInsightsLogger.BuildConstructor(configuration, EventTypes.All),
            ]);
    });
}