// ---------------------------------------------------------------------------
// <copyright file="BootstrapCertsWorkflow.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ---------------------------------------------------------------------------

namespace Microsoft.Internal.Windows.Build.Signing.CertInstallation.Telemetry;

/// <summary>
/// Defines the telemetry workflow for BootStrapCerts.
/// </summary>
public class BootstrapCertsWorkflow : IWorkflow
{
    // These are the names of fields that will appear in Azure Data Explorer as CustomFields
    #region FieldNames
    /// <summary>
    /// Environment variable name for the build architecture (ex: x86, amd64)
    /// </summary>
    public const string BuildArchEnv = "_BuildArch";

    /// <summary>
    /// Environment variable name for the build type (ex: fre, chk)
    /// </summary>
    public const string BuildTypeEnv = "_BuildType";

    /// <summary>
    /// Environment variable name for the building branch (ex: rs_es)
    /// Local users will show instead "GitEnlistment"
    /// </summary>
    public const string BuildBranchEnv = "_BuildBranch";

    /// <summary>
    /// Environment variable name for the git building branch (ex: building/rs_es/210105-1250)
    /// </summary>
    public const string BuildingBranchEnv = "_WBA_BUILDBRANCH";

    /// <summary>
    /// Environment variable name for the user name (ex: wincbld)
    /// </summary>
    public const string UserNameEnv = "USERNAME";

    /// <summary>
    /// Environment variable name for the user domain (ex: ntdev)
    /// </summary>
    public const string UserDomainEnv = "USERDOMAIN";

    /// <summary>
    /// Environment variable name for the related activity id
    /// See these links for more details
    /// https://osgwiki.com/wiki/Engineering_System_Activity_Tracing#Conventions
    /// https://osgwiki.com/wiki/How_ES_Telemetry_Events_are_Correlated
    /// </summary>
    public const string RelatedActivityIdEnv = "_MS_ENGSYS_ACTIVITY_ID";

    /// <summary>
    /// Environment variable name for getting telemetry Build Guid (aka branch)
    /// </summary>
    public const string WbaBuildGuidEnv = "WBA_BUILDGUID";

    /// <summary>
    /// Environment variable name for getting telemetry Build Product Guid (aka flavor)
    /// </summary>
    public const string WbaBuildPlatformGuidEnv = "WBA_BUILDPLATFORMGUID";
    #endregion

    // These are values from the user/machine environment that correspond to the field names above.
    #region EnvironmentValues
    public static string? Branch => Environment.GetEnvironmentVariable(BuildBranchEnv);
    public static string? BuildGuid => Environment.GetEnvironmentVariable(WbaBuildGuidEnv);
    public static string? Revision => Environment.GetEnvironmentVariable(BuildingBranchEnv)?.Split("/").Last();
    public static string? Flavor => FormattableString.Invariant($"{Environment.GetEnvironmentVariable(BuildArchEnv)}{Environment.GetEnvironmentVariable(BuildTypeEnv)}");
    public static string? PlatformGuid => Environment.GetEnvironmentVariable(WbaBuildPlatformGuidEnv);
    public static string? RelatedActivityId => Environment.GetEnvironmentVariable(RelatedActivityIdEnv)?.Trim("{}".ToCharArray());
    public static string? UserName => Environment.GetEnvironmentVariable(UserNameEnv);
    public static string? UserDomain => Environment.GetEnvironmentVariable(UserDomainEnv);
    #endregion

    // These are the uninteresting standard properties required for the interface
    #region StandardImplementationProps
    ///<inheritdoc/>
    public Guid TelemetryGuid { get; }

    ///<inheritdoc/>
    public bool IsRoot { get; } = true;

    ///<inheritdoc/>
    public string WorkflowId => TelemetryGuid.ToString();

    ///<inheritdoc/>
    public string WorkflowPattern { get; } = "ActivityId";

    ///<inheritdoc/>
    public IWorkflow GetParent() => this;
    #endregion

    /// <summary>
    /// Holds arbitrary key value pairs from the caller.
    /// </summary>
    private readonly KVP[] CustomKVPs = [];

    /// <summary>
    /// Creates a workflow.
    /// </summary>
    public BootstrapCertsWorkflow()
    {
        TelemetryGuid = Guid.NewGuid();
    }

    /// <summary>
    /// Creates a workflow with additional key value pairs to emit.
    /// </summary>
    /// <param name="kvps"></param>
    public BootstrapCertsWorkflow(KVP[] kvps)
    {
        CustomKVPs = kvps;
        TelemetryGuid = Guid.NewGuid();
    }

    /// <summary>
    ///  This is where branch, username, etc. get emitted on all the telemetry calls. Empty or null values get omitted.
    /// </summary>
    /// <returns></returns>
    public IEnumerable<KVP> GetProperties()
    {
        yield return new KVP(nameof(Branch), Branch);
        yield return new KVP(nameof(BuildGuid), BuildGuid);
        yield return new KVP(nameof(Revision), Revision);
        yield return new KVP(nameof(Flavor), Flavor);
        yield return new KVP(nameof(PlatformGuid), PlatformGuid);
        yield return new KVP(nameof(RelatedActivityId), RelatedActivityId);
        yield return new KVP(nameof(UserName), UserName);
        yield return new KVP(nameof(UserDomain), UserDomain);
        foreach (var kvp in CustomKVPs)
        {
            yield return kvp;
        }
    }
}
