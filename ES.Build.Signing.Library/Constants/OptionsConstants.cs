// <copyright file="OptionsConstants.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Library;

/// <summary>
/// Constants related to options and its attributes.
/// </summary>
public static class OptionsConstants
{
    /// <summary>
    /// Prefix for options alias.
    /// </summary>
    public const string OptionAliasPrefix = "Signing.TarValon";

    /// <summary>
    /// The files command line option.
    /// </summary>
    public const string FilesOption = "f";

    /// <summary>
    /// The input file command line option.
    /// </summary>
    public const string InputFileOption = "i";

    /// <summary>
    /// The scenario command line option.
    /// </summary>
    public const string ScenarioOption = "s";

    /// <summary>
    /// The signing type command line option.
    /// </summary>
    public const string SigningTypeOption = "type";

    /// <summary>
    /// Value to know if we should delay log this option property.
    /// </summary>
    public const string SummaryEvent = "DelayLog";

    /// <summary>
    /// The OEM scenario command line option.
    /// </summary>
    public const string OemScenario = "phone";

    /// <summary>
    /// Constant for CacheEnabled option alias.
    /// </summary>
    public const string CacheEnabled = $"{OptionAliasPrefix}.cache.enabled";

    /// <summary>
    /// Constant for "signing.policy.file" build config key.
    /// </summary>
    public const string SigningPolicyFileOption = "signing.policy.file";

    /// <summary>
    /// Constant for "signing.prss.esrpclientauthjson" build config key.
    /// </summary>
    public const string SigningPrssEsrpClientAuthJson = "signing.prss.esrpclientauthjson";

    /// <summary>
    /// Tool symbolic name for TheWays directory.
    /// </summary>
    public const string TheWaysDirToolSymbolicName = "THEWAYSDIR";

    /// <summary>
    /// Options that may be passed in and are no longer used.
    /// </summary>
    public static readonly HashSet<string> UnknownArgumentsToIgnore = new(StringComparer.OrdinalIgnoreCase)
    {
        "/signing.akvcertificates",
        "/signing.config.optionalcertificates",
        "/signing.policy.akvcertinstall.authcertstorelocation",
        "/signing.policy.akvcertinstall.authcertstorename",
        "/signing.policy.akvcertinstall.authcertsubjectname",
        "/signing.policy.akvcertinstall.azuretenantname",
        "/signing.policy.akvcertinstall.clientid",
        "/signing.policy.akvcertinstall.overriderequestconfigauthsettings",
        "/signing.policy.akvcertinstall.updatecertinfosinplace",
        "/signing.policy.akvconfiguration",
        "/signing.policy.akvnoninteractive",
        "/signing.policy.embedbinaryid",
        "/signing.policy.packagesprssigned",
        "/signing.policy.testcert.ekulookup",
        "/signing.policy.type",
        "/signing.prssimulation.maxmilliseconds",
        "/signing.prssimulation.minmilliseconds",
        "/signing.prssubmit.initjobparallelism",
        "/signing.prssubmit.submitjobparallelism",
        "/signing.samplepercent",
        "/signing.validation.mg",
        "/signingmethod",
    };
}