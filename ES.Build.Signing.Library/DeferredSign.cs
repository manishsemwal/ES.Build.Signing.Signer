// <copyright file="DeferredSign.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Library;

using System.Text.RegularExpressions;
using Newtonsoft.Json;

/// <summary>
/// Filters files sent to release signing by the deferred signing logic
/// </summary>
public sealed class DeferredSign : IDeferredSign
{
    private readonly string SigningFilterOptionsFilePath;

    private Regex[] FileExclusionPatterns = [];
    private Regex[] FileInclusionPatterns = [];

    public DeferredSign(string? signingFilterOptionsFilePath)
    {
        if (string.IsNullOrWhiteSpace(signingFilterOptionsFilePath))
        {
            throw new ArgumentException("Invalid Deferred signing options file path.");
        }

        SigningFilterOptionsFilePath = Variables.ExpandVariables(signingFilterOptionsFilePath);
    }

    /// <summary>
    /// Filters the files sent to release signing based on the deferred signing configuration
    /// </summary>
    public List<SignInfo> FilterSignInfos(List<SignInfo> signInfos)
    {
        SetupDeferredSignFilterConfig();
        return FilterFileNames(signInfos);
    }

    /// <summary>
    /// Checks if deferred signing is enabled
    /// </summary>
    public bool IsEnabled()
    {
        string? envDelayedSign = Variables.WSDDelaySign;
        // Sign less is available if WSD_DELAYED_SIGN environment variable is true and configuration file exists
        return !string.IsNullOrWhiteSpace(envDelayedSign) && RetryFileHelper.FileExists(SigningFilterOptionsFilePath);
    }

    private List<SignInfo> FilterFileNames(List<SignInfo> files)
    {
        return files.Where(f =>
           // Filter out the file if it matches any exclusion filters ...
           !FileExclusionPatterns.Any(r => r.IsMatch(Path.GetFileName(f.FileName)))
           // ... unless it matches an inclusion filter.
           || FileInclusionPatterns.Any(r => r.IsMatch(Path.GetFileName(f.FileName)))
        ).ToList();
    }

    private void SetupDeferredSignFilterConfig()
    {
        try
        {
            string jsonString = RetryFileHelper.ReadAllText(SigningFilterOptionsFilePath, Log.InfoTelemetry);

            SigningFilterOptions? signingFilterOptions = JsonConvert.DeserializeObject<SigningFilterOptions>(jsonString);
            if (signingFilterOptions is not null)
            {
                if (signingFilterOptions.Exclusions is not null && signingFilterOptions.Exclusions.Count != 0)
                {
                    FileExclusionPatterns = signingFilterOptions.Exclusions.Select(e => new Regex(e, RegexOptions.IgnoreCase | RegexOptions.Singleline)).ToArray();
                }
                if (signingFilterOptions.Inclusions is not null && signingFilterOptions.Inclusions.Count != 0)
                {
                    FileInclusionPatterns = signingFilterOptions.Inclusions.Select(e => new Regex(e, RegexOptions.IgnoreCase | RegexOptions.Singleline)).ToArray();
                }
            }
        }
        catch (FileNotFoundException)
        {
            //proceed silently if file not found, this will ignore [Sign Less] filtering
        }
    }
}