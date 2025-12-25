// <copyright file="ScenarioReturnResult.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.SignCertInstaller.Library.Types;

using System;

/// <summary>
/// Provides a return result with an install type based on the scenario
/// </summary>
public class ScenarioReturnResult : ReturnResult
{
    /// <summary>
    /// Gets or sets the scenario install type name
    /// </summary>
    public string InstallType { get; set; }

    /// <summary>
    /// Creates a new instance of the <see cref="ScenarioReturnResult"/> class from a collection of ReturnResults
    /// </summary>
    /// <param name="installType">The install type</param>
    /// <param name="returnResults">The collection of return results to merge into this result</param>
    public ScenarioReturnResult(string installType, params ReturnResult[] returnResults)
        : base(returnResults)
    {
        ArgumentNullException.ThrowIfNullOrWhiteSpace(installType, nameof(installType));
        InstallType = installType;
    }

    /// <summary>
    /// Creates a new instance of the <see cref="ScenarioReturnResult"/> class with a simple return code
    /// </summary>
    /// <param name="installType">The install type</param>
    /// <param name="returnCode">The return code</param>
    public ScenarioReturnResult(string installType, ReturnCode returnCode)
        : base(returnCode)
    {
        ArgumentNullException.ThrowIfNullOrWhiteSpace(installType, nameof(installType));
        InstallType = installType;
    }
}
