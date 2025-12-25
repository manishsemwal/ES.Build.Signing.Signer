// <copyright file="SignToolInterceptorWorkflow.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.SignToolInterceptor.Telemetry
{
    internal sealed class SignToolInterceptorWorkflow : IWorkflow
    {
        /// <summary>
        /// Environment variable name for the build architecture (ex: x86, amd64)
        /// </summary>
        public const string BuildArchEnv = "_BuildArch";

        /// <summary>
        /// Environment variable name for the build type (ex: fre, chk)
        /// </summary>
        public const string BuildTypeEnv = "_BuildType";

        /// <summary>
        /// Environment variable names for the building branch (ex: rs_es)
        /// Local users will show instead "GitEnlistment"
        /// </summary>
        public static readonly string[] BuildBranchEnvs =
        [
            "_BuildBranch",
            "_BuildOfficialBranch",
            "WBA_BRANCH"
        ];

        /// <summary>
        /// Environment variable name for the git building branch (ex: building/rs_es/210105-1250)
        /// </summary>
        public const string BuildingBranchEnv = "WBA_BUILDBRANCH";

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

        public Guid TelemetryGuid { get; }
        public bool IsRoot { get; } = true;
        public string WorkflowId => TelemetryGuid.ToString();
        public string WorkflowPattern { get; } = "ActivityId";

        public string Branch { get; }
        public string? BuildGuid { get; }
        public string? Revision { get; }
        public string? Flavor { get; }
        public string? PlatformGuid { get; }
        public string? RelatedActivityId { get; }
        public string? UserName { get; }
        public string? UserDomain { get; }

        private KVP[] Properties { get; }

        public SignToolInterceptorWorkflow(Guid activityId)
        {
            TelemetryGuid = activityId;

            Branch = BuildBranchEnvs
                .Select(env => Environment.GetEnvironmentVariable(env))
                .Where(branch => false == string.IsNullOrWhiteSpace(branch) && branch != "GitEnlistment")
                .Select(branch => branch?.StartsWith("official/", StringComparison.InvariantCultureIgnoreCase) is true ? branch.Substring("official/".Length) : branch)
                .FirstOrDefault() ?? "Unknown";

            BuildGuid = Environment.GetEnvironmentVariable(WbaBuildGuidEnv);
            Revision = Environment.GetEnvironmentVariable(BuildingBranchEnv)?.Split("/").Last();
            Flavor = FormattableString.Invariant($"{Environment.GetEnvironmentVariable(BuildArchEnv)}{Environment.GetEnvironmentVariable(BuildTypeEnv)}");
            PlatformGuid = Environment.GetEnvironmentVariable(WbaBuildPlatformGuidEnv);
            RelatedActivityId = Environment.GetEnvironmentVariable(RelatedActivityIdEnv)?.Trim("{}".ToCharArray());
            UserName = Environment.GetEnvironmentVariable(UserNameEnv);
            UserDomain = Environment.GetEnvironmentVariable(UserDomainEnv);

            Properties =
            [
                new KVP(nameof(Branch), Branch),
                new KVP(nameof(BuildGuid), BuildGuid),
                new KVP(nameof(Revision), Revision),
                new KVP(nameof(Flavor), Flavor),
                new KVP(nameof(PlatformGuid), PlatformGuid),
                new KVP(nameof(RelatedActivityId), RelatedActivityId),
                new KVP(nameof(UserName), UserName),
                new KVP(nameof(UserDomain), UserDomain)
            ];
        }

        public IWorkflow GetParent()
        {
            return this;
        }

        public IEnumerable<KVP> GetProperties() => Properties;
    }
}