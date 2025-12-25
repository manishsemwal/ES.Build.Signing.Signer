// <copyright file="Scenario.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Data.DataModels;

/// <summary>
/// A class representing a scenario.
/// </summary>
public sealed class Scenario
{
    /// <summary>
    /// Gets or sets the algorithm.
    /// </summary>
    public AlgorithmType? Algorithm { get; set; }

    /// <summary>
    /// Gets or sets which architecture specific certificates to use
    /// </summary>
    [XmlElement("ArchitectureCertificateInfo")]
    public List<ArchitectureCertificateInfo>? ArchitectureCertificateInfos { get; set; } = [];

    /// <summary>
    /// Instructs the Serializer not to serialize an empty collection
    /// ShouldSerialize[Property]
    /// </summary>
    /// <returns>true if SignedAttributes is not null or empty, otherwise false</returns>
    public bool ShouldSerializeSignedAttributes() => !SignedAttributes.IsNullOrEmpty();

    /// <summary>
    /// Gets an enumerable of default certificate information that belongs to the scenario.
    /// </summary>
    /// <remarks>This set of certificate information is used if there is not an architecture specific override.</remarks>
    [XmlElement("CertificateInfo")]
    public List<string> CertificateInfos { get; set; } = [];

    /// <summary>
    /// Gets or sets the type of the EKU scenario.
    /// </summary>
    public string? EkuType { get; set; }

    /// <summary>
    /// Gets or sets the hash.
    /// </summary>
    public HashType? Hash { get; set; }

    /// <summary>
    /// Gets or sets the name of the scenario.
    /// </summary>
    public string? Name { get; set; }

    /// <summary>
    /// Gets or sets the SignedAttributes to add to the signatures
    /// </summary>
    public List<string> SignedAttributes { get; set; } = [];

    /// <summary>
    /// Sets the default tool for applying test certificates. Default value is "Signtool".
    /// Flight and production certificates will be applied by EsrpClient regardless.
    /// </summary>
    public string SigningTool { get; set; } = "Signtool";

    /// <summary>
    /// Gets or sets the P7 information associated with the current scenario.
    /// </summary>
    public P7Info? P7Info { get; set; }

    /// <summary>
    /// Gets or sets the operations for each signing policy.
    /// </summary>
    [XmlArrayItem("SignPolicy")]
    public List<PolicyConfiguration>? SignPolicies { get; set; }

    /// <summary>
    /// Determines whether the specified <see cref="System.Object" />, is equal to this instance.
    /// </summary>
    /// <param name="obj">The <see cref="System.Object" /> to compare with this instance.</param>
    /// <returns>
    ///   <c>true</c> if the specified <see cref="System.Object" /> is equal to this instance; otherwise, <c>false</c>.
    /// </returns>
    /// <remarks>Name equality always takes precedence over trio equality.</remarks>
    public override bool Equals(object obj)
    {
        Scenario? scenario = obj as Scenario;
        bool areEqual = scenario is not null;

        if (areEqual)
        {
            if (!string.IsNullOrWhiteSpace(scenario.Name) && !string.IsNullOrWhiteSpace(Name))
            {
                areEqual = Name.EqualsIgnoreCase(scenario.Name);
            }
            else
            {
                areEqual = EkuType.EqualsIgnoreCase(scenario.EkuType) &&
                            Algorithm.Equals(scenario.Algorithm) &&
                            Hash.Equals(scenario.Hash);
            }
        }

        return areEqual;
    }

    /// <summary>
    /// Returns a hash code for this instance.
    /// </summary>
    /// <returns>
    /// A hash code for this instance, suitable for use in hashing algorithms and data structures like a hash table.
    /// </returns>
    /// <remarks>Name equality always takes precedence over trio equality.</remarks>
    public override int GetHashCode()
    {
        int result = 3049;

        if (Name is not null)
        {
            result ^= Name.GetHashCode();
        }

        if (EkuType is not null)
        {
            result ^= EkuType.GetHashCode();
        }

        result ^= Algorithm.GetHashCode();
        result ^= Hash.GetHashCode();

        return result;
    }
}