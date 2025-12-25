// <copyright file="SigningPolicyPRSID.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Data.DataModels;

/// <summary>
/// Class used for serialization of the singing policy PRSID data
/// </summary>
[Serializable()]
public sealed class SigningPolicyPRSID
{
    /// <summary>
    /// Gets or sets the production PRS ID otherwise known as cops ID
    /// </summary>
    public string Production { get; set; }

    /// <summary>
    /// Gets or sets the pre-production PRS ID otherwise known as cops ID
    /// </summary>
    public string Preproduction { get; set; }

    /// <summary>
    /// Gets or sets the flight PRS ID otherwise known as cops ID
    /// </summary>
    public string Flight { get; set; }

    /// <summary>
    /// Gets or sets the Test PRS ID otherwise known as cops ID
    /// </summary>
    public string Test { get; set; }
}