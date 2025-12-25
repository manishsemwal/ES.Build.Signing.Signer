// <copyright file="ScenarioHandle.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

// Ignore Spelling: Prs Signinfo

namespace ES.Build.Signing.Data.DataModels;

/// <summary>
/// A class representing a scenario handle.
/// </summary>
public sealed class ScenarioHandle
{
    /// <summary>
    /// Gets or sets the architecture.
    /// </summary>
    public string? Architecture { get; set; }

    /// <summary>
    /// Gets or sets the hash value of BinaryId
    /// </summary>
    public string? BinaryId { get; set; }

    /// <summary>
    /// Gets or sets the certificate information.
    /// </summary>
    public List<CertificateInfo> CertificateInfos { get; set; } = [];

    /// <summary>
    /// Gets or sets the certificate root.
    /// </summary>
    public string? CertificateRoot { get; set; }

    /// <summary>
    /// Gets or sets the PrsId value for this scenario
    /// </summary>
    public PrsId? PrsId { get; set; }

    /// <summary>
    /// Gets or sets the collection of PRS operation data.
    /// Used in place of pre-configured COPs data when
    /// Variables.UseScenarioFileSignPolicies is set.
    /// </summary>
    public EsrpOperationSet? PrsOperationData { get; set; }

    /// <summary>
    /// Gets or sets the scenario.
    /// </summary>
    public Scenario? Scenario { get; set; }

    /// <summary>
    /// Gets or sets the signing type used
    /// </summary>
    public SigningType SigningType { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether or not we should test sign before real signing.
    /// </summary>
    public bool SkipTest { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether or not we should skip marker checks
    /// </summary>
    public bool SkipMarkerChecks { get; set; }

    /// <summary>
    /// Gets or sets the value indicating we should skip generation of .signinfo metadata files
    /// </summary>
    public bool SkipSigninfoGeneration { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether or not to time stamp files during signing.
    /// </summary>
    /// <value>
    ///   <c>true</c> if time stamp files; otherwise, <c>false</c>.
    /// </value>
    public bool TimeStamp { get; set; }
}