// <copyright file="CopsDataParameters.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Data.DataModels;

/// <summary>
/// Class used for serialization of the cop parameters
/// </summary>
public sealed class CopsDataParameters
{
    /// <summary>
    /// Gets or sets the arguments to use in signtool to generate the file digest
    /// </summary>
    public string? FileDigest { get; set; }

    /// <summary>
    /// Gets or sets the classes of certificates
    /// </summary>
    public string? OpusName { get; set; }

    /// <summary>
    /// Gets or sets the namespace to the class of certificates
    /// </summary>
    public string? OpusInfo { get; set; }

    /// <summary>
    /// Gets or sets the page hash
    /// </summary>
    public string? PageHash { get; set; }

    /// <summary>
    /// Gets or sets whether to skip the source file hash
    /// </summary>
    public string? SkipDigestSignSourceFileHash { get; set; }

    /// <summary>
    /// Gets or sets whether to skip the destination file hash
    /// </summary>
    public string? SkipDigestSignDestinationFileHash { get; set; }

    /// <summary>
    /// Gets or sets whether to skip the temp file copy
    /// </summary>
    public string? SkipDigestSignTempFileCopy { get; set; }
}