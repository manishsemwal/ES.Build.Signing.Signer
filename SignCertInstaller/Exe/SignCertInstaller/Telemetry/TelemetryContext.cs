// <copyright file="TelemetryContext.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.SignCertInstaller.Telemetry;

using System;
using ES.Build.Signing.SignCertInstaller.Types;
using Microsoft.ApplicationInsights.Extensibility;
using TDK;
using TDK.Loggers;

internal static class TelemetryContext
{
    private static ITelemetryContext? Telemetry = null;

    /// <summary>
    /// Singleton telemetry instance.
    /// </summary>
    public static ITelemetryContext Instance
    {
        get
        {
            if (Telemetry is null)
            {
                AppSettings appSettings = AppSettings.Instance;

                List<Delegates.Construct> loggers = [];

                try
                {
#pragma warning disable CA2000 // Dispose objects before losing scope
                    TelemetryConfiguration configuration = new()
                    {
                        ConnectionString = appSettings.TelemetryConnectionString
                    };
#pragma warning restore CA2000 // Dispose objects before losing scope

                    loggers.Add(ApplicationInsightsLogger.BuildConstructor(configuration, EventTypes.All));
                }
                catch (ArgumentException)
                {
                    // something bad happened
                    Console.Error.WriteLine($"⚠️ Failed to parse {nameof(appSettings.TelemetryConnectionString)} argument, no telemetry will be emitted.");
                }

                if(loggers.Count is 0)
                {
                    loggers.Add(NullLogger.BuildConstructor());
                }

                Telemetry = TelemetryFactory.CreateTelemetryContext(
                    new SignCertInstallerWorkflow(Guid.NewGuid()),
                    new SignCertInstallerService(),
                    [.. loggers]);
            }

            return Telemetry;
        }
    }
}