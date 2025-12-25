// <copyright file="EsrpOperationData.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Data.DataModels;
/// <summary>
/// Represents data for a single ESRP operation.
/// </summary>
[Serializable]
public class EsrpOperationData
{
    /// <summary>
    /// Gets or sets the certificate template name. Used for dynamic sign operations.
    /// </summary>
    [XmlAttribute]
    public string? Template { get; set; }

    /// <summary>
    /// Gets or sets the certificate subject. Used for dynamic sign operations.
    /// </summary>
    [XmlAttribute]
    public string? Subject { get; set; }

    /// <summary>
    /// Whether or not a timestamp should be added to the signature.
    /// </summary>
    [XmlAttribute]
    public bool TimeStamp { get; set; } = false;

    /// <summary>
    /// The ESRP keycode corresponding to a particular leaf/end-entity signer.
    /// </summary>
    [XmlAttribute]
    public required string KeyCode { get; set; }

    /// <summary>
    /// The kind of signing operation that should be requested.
    /// </summary>
    [XmlAttribute]
    public required string OperationCode { get; set; }

    /// <summary>
    /// List of parameters that can be included in the "Parameters" object of the operation.
    /// </summary>
    [XmlElement(ElementName = "AdditionalParameter")]
    public List<Param>? Parameters { get; set; }

    public override int GetHashCode()
    {
        int result = 3049;

        if (Template is not null)
        {
            result ^= Template.GetHashCode();
        }

        if (Subject is not null)
        {
            result ^= Subject.GetHashCode();
        }

        result ^= TimeStamp.GetHashCode();
        result ^= KeyCode.GetHashCode();
        result ^= OperationCode.GetHashCode();

        Parameters?.ForEach(p => result ^= p.GetHashCode());

        return result;
    }
}

/// <summary>
/// Represents a key-value pair that can be serialized to XML.
/// </summary>
/// <remarks>This class is primarily used for scenarios where key-value pairs need to be represented in a
/// structured format, such as configuration settings or metadata.</remarks>
[Serializable]
public class Param
{
    /// <summary>
    /// Gets or sets the unique key associated with this instance.
    /// </summary>
    [XmlAttribute]
    public required string Key { get; set; }

    /// <summary>
    /// Gets or sets the value represented by this instance.
    /// </summary>
    [XmlAttribute]
    public required string Value { get; set; }

    public override int GetHashCode()
        => Key.GetHashCode() ^ Value.GetHashCode();
}