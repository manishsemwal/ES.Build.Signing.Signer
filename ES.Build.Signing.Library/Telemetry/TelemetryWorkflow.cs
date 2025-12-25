// <copyright file="TelemetryWorkflow.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

// Ignore Spelling: Workflow

namespace ES.Build.Signing.Library.Telmetry;

using TDK;
using TDK.Loggers.Workflows;

/// <summary>
/// Class used for the telemetry workflow
/// </summary>
public sealed class TelemetryWorkflow : BuildToolsWorkflowBase
{
    /// <summary>
    /// Gets the builds branch
    /// </summary>
    public string? Branch { get; }

    /// <summary>
    /// Gets the directory being built in source
    /// </summary>
    public string? BuildDirectory { get; }

    /// <summary>
    /// Gets the builds arch flavor
    /// </summary>
    /// <example>x86fre</example>
    public string? BuildArchFlavor { get; }

    /// <summary>
    /// Gets the builds GUID
    /// </summary>
    public string? BuildGuid { get; }

    /// <summary>
    /// Gets the prime build id.
    /// </summary>
    public string? PrimeBuildId { get; }

    /// <summary>
    /// Gets the builds revision
    /// </summary>
    public string? BuildRevision { get; }

    /// <summary>
    /// Gets the value whether this is the root workflow
    /// </summary>
    public override bool IsRoot { get; } = true;

    /// <summary>
    /// Gets the related activity id
    /// </summary>
    public string? RelatedActivityId { get; }

    /// <summary>
    /// Gets the telemetry guid
    /// </summary>
    public override Guid TelemetryGuid { get; }

    /// <summary>
    /// Gets the workflow id
    /// </summary>
    public override string WorkflowId => TelemetryGuid.ToString();

    /// <summary>
    /// Gets the workflow pattern
    /// </summary>
    public override string WorkflowPattern { get; } = "ActivityId";

    /// <summary>
    /// Initializes a new instance of the <see cref="TelemetryWorkflow"/> class
    /// </summary>
    /// <param name="activityId">The activity ID</param>
    public TelemetryWorkflow(Guid activityId)
    {
        Branch = Variables.Branch;
        BuildArchFlavor = $"{Variables._BuildArch}{Variables._BuildType}";
        BuildRevision = Variables.WBABuildBranch?.Split("/").LastOrDefault();
        /// Environment variable name for the related activity id
        /// See these links for more details
        /// https://osgwiki.com/wiki/Engineering_System_Activity_Tracing#Conventions
        /// https://osgwiki.com/wiki/How_ES_Telemetry_Events_are_Correlated
        RelatedActivityId = Variables.MSEngSysActivityId?.Trim("{}".ToCharArray());
        TelemetryGuid = activityId;
        BuildGuid = Variables.WBABuildGuid?.Trim("{}".ToCharArray());
        PrimeBuildId = Variables.PrimeBuildId;

        IEnumerable<KeyValuePair<string, string>> Properties =
        [
            new KVP(nameof(Branch), Branch ?? string.Empty),
            new KVP(nameof(BuildArchFlavor), BuildArchFlavor ?? string.Empty),
            new KVP(nameof(BuildRevision), BuildRevision ?? string.Empty),
            new KVP(nameof(RelatedActivityId), RelatedActivityId ?? string.Empty),
            new KVP(nameof(BuildGuid), BuildGuid ?? string.Empty),
            new KVP(nameof(PrimeBuildId), PrimeBuildId ?? string.Empty),
        ];

        this.AddCustomProperties(Properties);
    }

    /// <summary>
    /// Get the workflow
    /// </summary>
    /// <returns>The TelemetryWorkflow</returns>
    public override IWorkflow GetParent()
    {
        return this;
    }
}