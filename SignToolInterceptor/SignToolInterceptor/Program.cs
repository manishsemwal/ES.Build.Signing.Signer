// <copyright file="Program.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

using ES.Build.Signing.Data.DataModels;
using ES.Build.Signing.SignToolInterceptor;
using ES.Build.Signing.SignToolInterceptor.Telemetry;
using TDK.Loggers;

// setup telemetry
using ITelemetryContext telemetry = TelemetryFactory.CreateTelemetryContext(
    new SignToolInterceptorWorkflow(Guid.NewGuid()),
    new SignToolInterceptorService(),
    [
        ApplicationInsightsLogger.BuildConstructor(
            new Microsoft.ApplicationInsights.Extensibility.TelemetryConfiguration()
            {
                ConnectionString = "InstrumentationKey=806635a2-8d47-4a8a-ae94-10ba1fe99ade;IngestionEndpoint=https://westus3-1.in.applicationinsights.azure.com/;ApplicationId=5d714a02-52e9-4658-a86d-58ff0059a848"
            },
            EventTypes.All
        )
    ]
);

// watch main
using ITelemetryWatcher watcher = telemetry.WatchOperation("Main", [
    new KVP(nameof(args), string.Join(" ", args))
]);

int returnCode = -1999;
string toolCalled = "NoToolCalled";

try
{
    ArgsHelper argsHelper = new();
    bool invokeSigner = argsHelper.ShouldInvokeSigner(args);
    if (invokeSigner)
    {
        Scenario scenario = argsHelper.GetBestScenarioFromSignToolArgs(args);
        if (scenario is null)
        {
            telemetry.Warning("No scenario found");
            invokeSigner = false;
        }
        else
        {
            toolCalled = "Signer";
            telemetry.Info("Invoking Tool", [new KVP("ToolCalled", toolCalled)]);

            string[] signerArgs = argsHelper.GetSignerArgs(scenario, args);
            returnCode = ProcessWrapper.CallTLTProcess("SIGNER_CMD", signerArgs, telemetry);
        }

        // something failed, so for now we will fallback to the original call
        if (returnCode is not 0)
        {
            telemetry.Warning("Signer failed, falling back", [
                new KVP("ExitCode", returnCode.ToString())
            ]);
            invokeSigner = false;
        }
    }

    // might fall through here
    if (invokeSigner is false)
    {
        toolCalled = "SignTool";
        telemetry.Info("Invoking Tool", [new KVP("ToolCalled", toolCalled)]);

        returnCode = ProcessWrapper.CallTLTProcess("SIGNTOOL_EXE", args, telemetry);
    }

    // emit normal flow summary event
    telemetry.Summary(new SignToolInterceptorSummary(returnCode, string.Join(" ", args), toolCalled));

    return returnCode;
}
catch (Exception e)
{
    // in the extreme failure case, we capture the exception and emit a bad summary event
    telemetry.Failed(e);
    telemetry.Summary(new SignToolInterceptorSummary(e.HResult, string.Join(" ", args), toolCalled));

    // throw out the exception to explode the tool
    throw;
}