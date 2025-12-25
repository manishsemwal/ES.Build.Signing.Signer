// <copyright file="PolicyConfiguration.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Data.DataModels;
using System.Xml.Serialization;

/// <summary>
/// Class used to represent ESRP policy data for a given root, architecture, and signing level.
/// </summary>
[Serializable()]
public class PolicyConfiguration
{
    /// <summary>
    /// Gets the certificate root for the policy.
    /// </summary>
    [XmlAttribute]
    public string? Root { get; set;  }

    /// <summary>
    /// Gets the architecture for the policy.
    /// </summary>
    [XmlAttribute]
    public string? Arch { get; set; }

    /// <summary>
    /// Production policy data.
    /// </summary>
    [XmlElement]
    public EsrpOperationSet? Production { get; set; }

    /// <summary>
    /// Preproduction policy data.
    /// </summary>
    [XmlElement]
    public EsrpOperationSet? Preproduction { get; set; }

    /// <summary>
    /// Flight policy data.
    /// </summary>
    [XmlElement]
    public EsrpOperationSet? Flight { get; set; }

    /// <summary>
    /// Test policy data.
    /// </summary>
    [XmlElement]
    public EsrpOperationSet? Test { get; set; }

    public override int GetHashCode()
    {
        int result = 3050;

        if (Root is not null)
        {
            result ^= Root.GetHashCode();
        }

        if (Arch is not null)
        {
            result ^= Arch.GetHashCode();
        }

        if (Test is not null)
        {
            result ^= Test.GetHashCode();
        }

        if (Flight is not null)
        {
            result ^= Flight.GetHashCode();
        }

        if (Preproduction is not null)
        {
            result ^= Preproduction.GetHashCode();
        }

        if (Production is not null)
        {
            result ^= Production.GetHashCode();
        }

        return result;
    }
}