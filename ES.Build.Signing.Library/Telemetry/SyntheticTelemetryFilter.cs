// <copyright file="SyntheticTelemetryFilter.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Library.Telemetry;

using Microsoft.ApplicationInsights.Channel;
using Microsoft.ApplicationInsights.Extensibility;

/// <summary>
/// Class used to process synthetic telemetry messages
/// </summary>
public class SyntheticTelemetryFilter : ITelemetryProcessor
{
    /// <summary>
    /// Gets or sets the next processor
    /// </summary>
    private ITelemetryProcessor Next { get; set; }

    /// <summary>
    /// Initializes an instance of <see cref="SyntheticTelemetryFilter"/>
    /// </summary>
    /// <param name="next">The next processor</param>
    public SyntheticTelemetryFilter(ITelemetryProcessor next)
    {
        Next = next;
    }

    /// <summary>
    /// Process the telemetry item
    /// </summary>
    /// <param name="item">The telemetry item</param>
    public void Process(ITelemetry item)
    {
        if (!string.IsNullOrWhiteSpace(Variables.SyntheticSource))
        {
            item.Context.Operation.SyntheticSource = Variables.SyntheticSource;
        }

        Next?.Process(item);
    }
}