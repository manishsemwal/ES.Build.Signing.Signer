// <copyright file="EsrpOperationSet.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>


namespace ES.Build.Signing.Data.DataModels;
using System.Xml.Serialization;
using static System.Net.Mime.MediaTypeNames;
using static System.Runtime.CompilerServices.RuntimeHelpers;

/// <summary>
/// Class used to represent a set of operations for a given ESRP request.
/// </summary>
[Serializable()]
public class EsrpOperationSet
{
    /// <summary>
    /// The COPS identifier used to describe the operation set.
    /// Needed when Variables.SigningEsrpCopsOverrideFiles or
    /// Variables.SigningEsrpCopsOverrideListFilePath are used to override the
    /// default settings specified in Scenarios.xml
    /// </summary>
    [XmlAttribute]
    public string? COPS { get; set; }

    /// <summary>
    /// List of ESRP operations
    /// </summary>
    [XmlElement(ElementName = "Operation")]
    public List<EsrpOperationData>? Operations { get; set; }

    public override int GetHashCode()
    {
        int result = 3051;

        if (COPS is not null)
        {
            result ^= COPS.GetHashCode();
        }

        if (Operations != null)
        {
            HashCode hash = new();
            foreach (var operation in Operations)
            {
                hash.Add(operation);
            }
            result ^= hash.ToHashCode();
        }

        return result;
    }
}
