// <copyright file="IToolWrapperFactory.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Library;

/// <summary>
/// An interface defining a ToolWrapper factory.
/// </summary>
public interface IToolWrapperFactory
{
    /// <summary>
    /// Provides the IToolWrapper for the given scenario
    /// </summary>
    /// <param name="scenarioHandle">The scenario handle.</param>
    /// <param name="signingTelemetry">The signing telemetry.</param>
    /// <returns>IToolWrapper</returns>
    IToolWrapper GetSigningTool(ScenarioHandle scenarioHandle, ISigningTelemetry signingTelemetry);
}