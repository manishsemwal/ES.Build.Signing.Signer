// ---------------------------------------------------------------------------
// <copyright file="Startup.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ---------------------------------------------------------------------------

using Microsoft.Azure.Functions.Extensions.DependencyInjection;

[assembly: FunctionsStartup(typeof(Observer.RotateObserver.Startup))]

namespace Observer.RotateObserver;
using Azure.Identity;
using Microsoft.ApplicationInsights.Extensibility;
using Microsoft.Azure.Functions.Extensions.DependencyInjection;
using Microsoft.Extensions.Azure;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using TDK;
using TDK.Implemented;
using TDK.Loggers;

public class Startup : FunctionsStartup
{
    private static readonly TelemetryConfiguration telemetryConfiguration = new(Environment.GetEnvironmentVariable("APPINSIGHTS_INSTRUMENTATIONKEY")
        ?? throw new KeyNotFoundException("Environment variable 'APPINSIGHTS_INSTRUMENTATIONKEY' was not set."));
    private static readonly FlushContext flushContext = new();
    private static readonly string storageAccountName = Environment.GetEnvironmentVariable("STORAGE_ACCOUNT_NAME") ?? throw new KeyNotFoundException("Environment variable 'STORAGE_ACCOUNT_NAME' was not set.");

    public static Lazy<DefaultAzureCredential> AzureCredential { get; } = new(() =>
    {
        DefaultAzureCredential credential = new();
        return credential;
    }, isThreadSafe: false);

    public override void Configure(IFunctionsHostBuilder builder)
    {
        builder.Services.AddHttpClient();

        builder.Services.AddSingleton(TelemetryFactory.CreateTelemetryContext(
            new SimpleWorkflow(Guid.NewGuid()),
            new SimpleService("Observer.RotateObserver"),
            [ ApplicationInsightsLogger.BuildConstructor(telemetryConfiguration, EventTypes.All, useStaticFlush: true) ],
            flushContext
        ));

        builder.Services.AddAzureClients(cfg =>
        {
            cfg.AddServiceBusClient(Environment.GetEnvironmentVariable("ServiceBusConnectionString"));
            cfg.AddBlobServiceClient($"https://{storageAccountName}.blob.core.windows.net");
            cfg.UseCredential(AzureCredential.Value);
        });
    }
}
