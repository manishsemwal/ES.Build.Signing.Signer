// <copyright file="RegexGenerators.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Utilities;

using System.Text.RegularExpressions;

/// <summary>
/// Contains all source-generated regex patterns used throughout the signing codebase.
/// </summary>
public static partial class RegexGenerators
{
    /// <summary>
    /// Name of the group in <see cref="ConfigMatcher"/> that captures build config key from the format: key=value
    /// </summary>
    public const string ConfigMatcherCaptureGroupConfigKey = "key";

    /// <summary>
    /// Name of the group in <see cref="ConfigMatcher"/> that captures build config value corresponding to <see cref="ConfigMatcherCaptureGroupConfigKey"/>.
    /// </summary>
    public const string ConfigMatcherCaptureGroupConfigValue = "value";

    /// <summary>
    /// Regular expression that matches on entries in the build config file.
    /// Reusing the regular expression from the Perl MS::BuildConfig as it has been proven stable.
    /// </summary>
    [GeneratedRegex(@$"^(?<{ConfigMatcherCaptureGroupConfigKey}>[a-z0-9A-Z\._\-]+)\s*=\s*(?<{ConfigMatcherCaptureGroupConfigValue}>.*?)\s*$")]
    public static partial Regex ConfigMatcher();

    /// <summary>
    /// A regex to find environment like variable definitions in a string so they are replaceable
    /// Examples %temp% and $(temp)
    /// </summary>
    [GeneratedRegex(@"(%[^%]+%)|(\$\(([^\)]+)\))", RegexOptions.IgnoreCase)]
    public static partial Regex PathEnvMatcher();

    /// <summary>
    /// Regex for EsrpClientLogsParser EndOfErrorString: matches date pattern YYYY-MM-DD.
    /// </summary>
    [GeneratedRegex(@"^\d{4}-\d{2}-\d{2}")]
    public static partial Regex ErrorEndDateMatcher();

    /// <summary>
    /// Regex thumbprint XML element.
    /// </summary>
    [GeneratedRegex(@"<Thumbprint>(\w+)<\/Thumbprint>", RegexOptions.IgnoreCase)]
    public static partial Regex ThumbprintMatcher();
}