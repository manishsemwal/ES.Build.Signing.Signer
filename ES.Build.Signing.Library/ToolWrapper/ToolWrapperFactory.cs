// <copyright file="ToolWrapperFactory.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Library;
public class ToolWrapperFactory : IToolWrapperFactory
{
    /// <summary>
    /// Provides the signing tool for the scenario
    /// </summary>
    /// <param name="scenarioHandle"></param>
    /// <returns></returns>
    /// <exception cref="SignerException"></exception>
    public IToolWrapper GetSigningTool(ScenarioHandle scenarioHandle, ISigningTelemetry signingTelemetry)
    {
        string toolName = scenarioHandle.Scenario?.SigningTool?.ToUpperInvariant() ?? "SIGNTOOL";
        IToolWrapper? signingTool = toolName switch
        {
            "VSIXSIGNTOOL" => new VsixToolWrapper(signingTelemetry, new SignCertificateFileAndStoreWrapper()),
            "NUGET" => new NugetToolWrapper(signingTelemetry, new SignCertificateFileAndStoreWrapper()),
            "SIGNTOOL" => new SignToolWrapper(scenarioHandle, signingTelemetry),
            "COSESIGNTOOL" => new CoseToolWrapper(signingTelemetry),
            "COSESIGNTOOLEMBED" => new CoseEmbedToolWrapper(signingTelemetry),
            _ => throw new SignerException($"Signing tool {toolName} not recognized for scenario {scenarioHandle.Scenario?.Name}"),
        };
        return signingTool;
    }
}