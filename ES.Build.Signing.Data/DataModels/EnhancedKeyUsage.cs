// <copyright file="EnhancedKeyUsage.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Data.DataModels;

/// <summary>
/// Class used to serialize EKU data
/// </summary>
[Serializable()]
public sealed class EnhancedKeyUsage
{
    /// <summary>
    /// Get or sets the EKU type which is a friendly name for the EKU value
    /// </summary>
    public string? Type { get; set; }

    /// <summary>
    /// Gets or sets the EKU value which is the OID for the EKU. These have functional meaning.
    /// </summary>
    /// <remarks>http://www.oid-info.com/</remarks>
    /// <example>1.3.6.1.5.5.7.3.3; that is iso(1) identified-organization(3) dod(6) internet(1) security(5) mechanisms(5) pkix(7) kp(3) id-kp-codeSigning(3)</example>
    public string? Value { get; set; }

    /// <summary>
    /// Determines whether the specified <see cref="System.Object" />, is equal to this instance.
    /// </summary>
    /// <param name="obj">The <see cref="System.Object" /> to compare with this instance.</param>
    /// <returns>
    ///   <c>true</c> if the specified <see cref="System.Object" /> is equal to this instance; otherwise, <c>false</c>.
    /// </returns>
    public override bool Equals(object? obj)
    {
        if (obj is null)
        {
            return this is null;
        }

        string toCompare = string.Empty;
        if (obj is EnhancedKeyUsage objToCompare)
        {
            toCompare = $"{objToCompare.Type}{objToCompare.Value}";
        }

        return $"{Type}{Value}".EqualsIgnoreCase(toCompare);
    }

    /// <summary>
    /// Returns a hash code for this instance.
    /// </summary>
    /// <returns>
    /// A hash code for this instance, suitable for use in hashing algorithms and data structures like a hash table.
    /// </returns>
    public override int GetHashCode()
    {
        int result = 5;

        if (Type is not null)
        {
            result ^= Type.GetHashCode();
        }

        if (Value is not null)
        {
            result ^= Value.GetHashCode();
        }

        return result;
    }
}