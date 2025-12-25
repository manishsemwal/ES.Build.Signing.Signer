// <copyright file="TestCommandForUnknownOptionsWithTelemetry.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Signer.Tests;

using System.ComponentModel;

/// <summary>
/// Test command class.
/// </summary>
[Description("Test command to test unknown options behavior with telemerty.")]
[SupportSpaceAsOptionValueSeparator]
public class TestCommandForUnknownOptionsWithTelemetry : TelemetryOptionsBase
{
    /// <summary>
    /// This is the method that gets called once arguments are fully parsed.
    /// </summary>
    /// <returns>The exit code for the command - zero is success.</returns>
    protected override int Run()
    {
        Initialize(nameof(TestCommandForUnknownOptionsWithTelemetry));
        return LogTelemetrySummary(nameof(TestCommandForUnknownOptionsWithTelemetry), exitCode: ExitCode_Success);
    }

    internal static int Test(string[] args, Action<TestCommandForUnknownOptionsWithTelemetry, string[]> check)
    {
        using var tc = new TestCommandForUnknownOptionsWithTelemetry();
        int result = tc.Run(args);
        check?.Invoke(tc, tc.UnknownOptions.ToArray());
        return result;
    }
}