// <copyright file="TelemetrySummary.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

// Ignore Spelling: kvp Upsert

namespace ES.Build.Signing.Library.Telmetry;

using System.Collections.Concurrent;
using TDK;

/// <summary>
/// A summary to be emitted at the end of an <see cref="ITelemetryContext"/>'s lifetime
/// </summary>
internal sealed class TelemetrySummary : ISummary
{
    /// <summary>
    /// Whether the operation was successful
    /// </summary>
    public bool IsSuccess => ExitCode == OptionsParser.ExitCode_Success;

    /// <summary>
    /// Gets the key value pair data collection to add to summary event
    /// </summary>
    internal static ConcurrentDictionary<string, string?> KVPCollection { get; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Gets the metric value pair data collection to add to summary event
    /// </summary>
    internal static ConcurrentDictionary<string, double> MVPCollection { get; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Clears the KVP and MVP collections
    /// </summary>
    public static void ClearCollections()
    {
        KVPCollection.Clear();
        MVPCollection.Clear();
    }

    /// <summary>
    /// Update the KVPCollection with [key value pair]
    /// </summary>
    /// <param name="kvp">The key value pair</param>
    public static void UpsertKVP(KVP kvp)
    {
        if (KVPCollection.TryAdd(kvp.Key, kvp.Value) is false)
        {
            KVPCollection[kvp.Key] = kvp.Value;
        }
    }

    /// <summary>
    /// Update the KVPCollection with [key value pair]. The value is appended to the existing key separated by newline.
    /// </summary>
    /// <param name="kvp">The key value pair</param>
    public static void UpsertKVPWithAppend(KVP kvp)
    {
        if (KVPCollection.TryAdd(kvp.Key, kvp.Value) is false)
        {
            KVPCollection[kvp.Key] = $"{KVPCollection[kvp.Key]}{Environment.NewLine}{kvp.Value}";
        }
    }

    /// <summary>
    /// Update the MVPCollection with [metric value pair]
    /// </summary>
    /// <param name="mvp">The metric value pair</param>
    public static void UpsertMVP(MVP mvp)
    {
        if (MVPCollection.TryAdd(mvp.Key, mvp.Value) is false)
        {
            MVPCollection[mvp.Key] = mvp.Value;
        }
    }

    /// <summary>
    /// Initializes a new instance of a <see cref="Summary"/> object
    /// </summary>
    /// <param name="exitCode">The exit code</param>
    public TelemetrySummary(int exitCode)
    {
        ExitCode = exitCode;
    }

    /// <summary>
    /// Gets an enumerator of context data for this operation
    /// </summary>
    /// <returns>An enumerable set of context data</returns>
    public IEnumerable<KVP> ToContext()
    {
        UpsertKVP(new KVP(nameof(ExitCode), ExitCode.ToString()));
        return KVPCollection;
    }

    /// <summary>
    /// Gets an enumerator of metrics for this operation
    /// </summary>
    /// <returns>An enumerable set of metrics</returns>
    public IEnumerable<MVP> ToMetrics()
    {
        return MVPCollection;
    }

    /// <summary>
    /// The exit code
    /// </summary>
    private int ExitCode { get; set; }
}