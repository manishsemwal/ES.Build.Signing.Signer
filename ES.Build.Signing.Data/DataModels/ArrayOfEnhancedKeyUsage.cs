// <copyright file="ArrayOfEnhancedKeyUsage.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Data.DataModels;

/// <summary>
/// Class used to serialize collection of EKU data
/// </summary>
[Serializable()]
public sealed class ArrayOfEnhancedKeyUsage
{
    /// <summary>
    /// Gets or sets the property on a certificate that provides functional details about the certificate, also known as EKU.
    /// This was known as access policies in RS5 or earlier
    /// </summary>
    [XmlElement("EnhancedKeyUsage")]
    public EnhancedKeyUsage[]? EnhancedKeyUsageCollection { get; set; }

    /// <summary>
    /// Deserialize the [ArrayOfEnhancedKeyUsage]
    /// </summary>
    /// <param name="xml">The xml content</param>
    /// <returns>The [ArrayOfEnhancedKeyUsage]; otherwise null if the xml could not be parsed</returns>
    public static ArrayOfEnhancedKeyUsage? Deserialize(string xml)
    {
        return XmlHelper.Deserialize<ArrayOfEnhancedKeyUsage>(xml);
    }
}