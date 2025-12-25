// <copyright file="SignCertInstallerSummary.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.SignCertInstaller.Telemetry;

using System;
using System.Collections.Generic;
using System.Globalization;
using ES.Build.Signing.SignCertInstaller.Extensions;
using TDK;

internal sealed class SignCertInstallerSummary : ISummary
{
    public bool IsSuccess => ReturnCode.IsSuccess();

    public ReturnCode ReturnCode { get; }

    public string CommandLine { get; }

    public SignCertInstallerSummary(ReturnCode returnCode, string commandLine) =>
        (ReturnCode, CommandLine) = 
        (returnCode, commandLine);

    public IEnumerable<KVP> ToContext()
    {
        List<KVP> context = GetSystemInformation();
        context.Add(new KVP(nameof(ReturnCode), ReturnCode.ToString()));
        context.Add(new KVP(nameof(CommandLine), CommandLine));

        return context;
    }

    public IEnumerable<MVP> ToMetrics()
    {
        return [new MVP(FormattableString.Invariant($"{nameof(ReturnCode)} {ReturnCode}"), 1.0)];
    }

    private List<KVP> GetSystemInformation()
    {
        List<KVP> systemInfo =
        [
            new KVP("OSVersion", Environment.OSVersion.VersionString),
            new KVP("OSPlatform", Environment.OSVersion.Platform.ToString()),
            new KVP("ProcessId", Environment.ProcessId.ToString(CultureInfo.InvariantCulture)),
            new KVP("IsPrivilegedProcess", Environment.IsPrivilegedProcess.ToString(CultureInfo.InvariantCulture)),
        ];

        return systemInfo;
    }
}
