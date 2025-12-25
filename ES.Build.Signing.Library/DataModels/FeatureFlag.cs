// <copyright file="FeatureFlag.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Library;

/// <summary>
/// Represents the set of ES.Build.Signing.SigningFeature enabled for this instance of signer
/// </summary>
public class FeatureFlag
{
    /// <summary>
    /// Gets HashSet<ES.Build.Signing.SigningFeature> specifying enabled features
    /// </summary>
    public HashSet<SigningFeature> SigningFeature { get; }

    /// <summary>
    /// Gets string[] specifying enabled features
    /// </summary>
    public string[] OriginalSigningFeature { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="FeatureFlag"/> class
    /// </summary>
    /// <param name="inputFeatures"></param>
    public FeatureFlag(string[] inputFeatures)
    {
        OriginalSigningFeature = inputFeatures;
        SigningFeature = inputFeatures
            .Where(feature => Enum.TryParse<SigningFeature>(feature, out var _))
            .Select(feature => (SigningFeature)Enum.Parse(typeof(SigningFeature), feature))
            .ToHashSet();
    }

    /// <summary>
    /// Determines if feature flag <feature> is set
    /// </summary>
    /// <param name="feature"></param>
    /// <returns></returns>
    public bool HasFeature(SigningFeature feature)
    {
        return SigningFeature.Contains(feature);
    }
}
