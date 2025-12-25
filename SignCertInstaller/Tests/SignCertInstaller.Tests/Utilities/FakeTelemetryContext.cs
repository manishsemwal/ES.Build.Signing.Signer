// <copyright file="FakeTelemetryContext.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.SignCertInstaller.Tests.Utilities;

using System;
using TDK;
using TDK.Implemented;
using TDK.Tests.Fake;

internal static class FakeTelemetryContext
{
    public static FakeTelemetryLogger CreateLogger()
    {
        return (FakeTelemetryLogger)FakeTelemetryLogger.BuildConstructor(EventTypes.All)(
            new SimpleWorkflow(Guid.NewGuid()), new SimpleService("Test")
        );
    }

    public static ITelemetryContext CreateContext(FakeTelemetryLogger logger)
    {
        return TelemetryFactory.CreateTelemetryContext(new SimpleWorkflow(Guid.NewGuid()), new SimpleService("Test"),
        [
            (IWorkflow workflow, IService service) => logger
        ]);
    }
}
