// <copyright file="TestCertificateDetails.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Data.DataModels;

/// <summary>
/// A class representing test certificate details.
/// </summary>
public sealed class TestCertificateDetails
{
    /// <summary>
    /// Gets or sets if the certificate generates p7 files
    /// </summary>
    public bool GenerateP7 { get; set; }

    /// <summary>
    /// Gets or sets the p7 OID used to identify the signed content
    /// </summary>
    public string? P7co { get; set; }

    /// <summary>
    /// Gets or sets the P7 content embedding
    /// </summary>
    public P7ContentEmbedding? P7ce { get; set; }

    /// <summary>
    /// Gets the name of the provider.
    /// </summary>
    /// <remarks>TODO: Check if this can have a different value.</remarks>
    public string ProviderName { get; } = "Microsoft Enhanced Cryptographic Provider v1.0";

    /// <summary>
    /// Gets the type of the provider.
    /// </summary>
    /// <remarks>TODO: Check if this can have a different value.</remarks>
    public int ProviderType { get; } = 1;

    /// <summary>
    /// Gets or sets the method by which the test certificate will be updated
    /// </summary>
    public UpdateMethod UpdateMethod { get; set; }

    /// <summary>
    /// Determines whether the specified <see cref="System.Object" />, is equal to this instance.
    /// </summary>
    /// <param name="obj">The <see cref="System.Object" /> to compare with this instance.</param>
    /// <returns>
    ///   <c>true</c> if the specified <see cref="System.Object" /> is equal to this instance; otherwise, <c>false</c>.
    /// </returns>
    public override bool Equals(object? obj)
    {
        return obj is TestCertificateDetails objToCompare &&
               GenerateP7 == objToCompare.GenerateP7 &&
               P7co.EqualsIgnoreCase(objToCompare.P7co) &&
               P7ce == objToCompare.P7ce &&
               ProviderName.EqualsIgnoreCase(objToCompare.ProviderName) &&
               ProviderType == objToCompare.ProviderType &&
               UpdateMethod == objToCompare.UpdateMethod;
    }

    /// <summary>
    /// Returns a hash code for this instance.
    /// </summary>
    /// <returns>
    /// A hash code for this instance, suitable for use in hashing algorithms and data structures like a hash table.
    /// </returns>
    public override int GetHashCode()
    {
        return HashCode.Combine(GenerateP7, P7co, P7ce, ProviderName, ProviderType, UpdateMethod);
    }
}