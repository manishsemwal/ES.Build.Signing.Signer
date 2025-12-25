// <copyright file="SignToolInterceptorSummary.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.SignToolInterceptor.Telemetry
{
    internal sealed class SignToolInterceptorSummary : ISummary
    {
        public bool IsSuccess => ExitCode == 0;

        public int ExitCode { get; }
        public string CommandLine { get; }
        public string ToolCalled { get; }
        public string MakeDir { get; }

        public SignToolInterceptorSummary(int exitCode, string commandLine, string toolCalled) =>
            (ExitCode, CommandLine, ToolCalled, MakeDir) = 
            (exitCode, commandLine, toolCalled, Environment.GetEnvironmentVariable("MAKEDIR") ?? "unknown");

        public IEnumerable<KVP> ToContext()
        {
            return [
                new KVP(nameof(ExitCode), ExitCode.ToString()),
                new KVP(nameof(CommandLine), CommandLine),
                new KVP(nameof(ToolCalled), ToolCalled),
                new KVP(nameof(MakeDir), MakeDir)
            ];
        }

        public IEnumerable<MVP> ToMetrics()
        {
            return [];
        }
    }
}
