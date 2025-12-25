// ---------------------------------------------------------------------------
// <copyright file="Class1.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ---------------------------------------------------------------------------

using Microsoft.Azure.Functions.Extensions.DependencyInjection;

[assembly: FunctionsStartup(typeof(Observer.ObserverChainUpdater.Startup))]

namespace Observer.ObserverChainUpdater;
using Azure.Identity;
using Microsoft.ApplicationInsights.Extensibility;
using Microsoft.Azure.Functions.Extensions.DependencyInjection;
using Microsoft.Extensions.Azure;
using Microsoft.Extensions.DependencyInjection;
using System;
using TDK;
using TDK.Implemented;
using TDK.Loggers;

public class Startup : FunctionsStartup
{
    private static readonly TelemetryConfiguration telemetryConfiguration = new(Environment.GetEnvironmentVariable("APPINSIGHTS_INSTRUMENTATIONKEY"));
    private static readonly FlushContext flushContext = new();
    private static readonly Uri vaultUri = new("https://observer-kv1.vault.azure.net/");

    public static Lazy<DefaultAzureCredential> AzureCredential { get; } = new(() =>
    {
        string? localDev = Environment.GetEnvironmentVariable("Local_Dev");
        DefaultAzureCredential credential = new(includeInteractiveCredentials: localDev == "true");
        return credential;
    }, isThreadSafe: false);

    public override void Configure(IFunctionsHostBuilder builder)
    {
        builder.Services.AddTransient((sp) => TelemetryFactory.CreateTelemetryContext(
            new SimpleWorkflow(Guid.NewGuid()),
            new SimpleService("Observer.ObserverChainUpdater"),
                [ ApplicationInsightsLogger.BuildConstructor(telemetryConfiguration, EventTypes.All, useStaticFlush: true) ],
            flushContext
        ));

        builder.Services.AddAzureClients(cfg =>
        {
            cfg.AddServiceBusClient(Environment.GetEnvironmentVariable("ServiceBusConnectionString"));
            cfg.AddSecretClient(vaultUri: vaultUri);
            cfg.UseCredential(AzureCredential.Value);
        });
    }
}

