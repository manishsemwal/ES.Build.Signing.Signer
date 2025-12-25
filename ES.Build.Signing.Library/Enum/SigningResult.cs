// <copyright file="SigningResult.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Library;

public enum SigningResult
{
    /// <summary>
    /// Unknown result
    /// </summary>
    Unknown,

    /// <summary>
    /// Passed AllowList checks
    /// </summary>
    AllowListOk,

    /// <summary>
    /// signing succeeded
    /// </summary>
    Success,

    /// <summary>
    /// Failure of any type
    /// </summary>
    Failure,

    /// <summary>
    /// Missing PRS ID specific failure
    /// </summary>
    MissingPRSID,
}