// <copyright file="PrsId.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Data.DataModels;

/// <summary>
/// A class representing a PRS identifier.
/// </summary>
public sealed class PrsId
{
    /// <summary>
    /// Gets or sets the identifier.
    /// </summary>
    public string? Id { get; set; }

    /// <summary>
    /// Gets or sets the policy (e.g. production, preproduction etc.).
    /// </summary>
    public string? Policy { get; set; }

    /// <summary>
    /// Determines whether the specified <see cref="object" />, is equal to this instance.
    /// </summary>
    /// <param name="obj">The <see cref="object" /> to compare with this instance.</param>
    /// <returns>
    ///   <c>true</c> if the specified <see cref="object" /> is equal to this instance; otherwise, <c>false</c>.
    /// </returns>
    public override bool Equals(object? obj)
    {
        if (obj is null)
        {
            return this is null;
        }

        string toCompare = string.Empty;
        if (obj is PrsId objToCompare)
        {
            toCompare = $"{objToCompare.Id}{objToCompare.Policy}";
        }

        return $"{Id}{Policy}".EqualsIgnoreCase(toCompare);
    }

    /// <summary>
    /// Returns a hash code for this instance.
    /// </summary>
    /// <returns>
    /// A hash code for this instance, suitable for use in hashing algorithms and data structures like a hash table.
    /// </returns>
    public override int GetHashCode()
    {
        int result = 13;

        if (Id is not null)
        {
            result ^= Id.GetHashCode();
        }

        if (Policy is not null)
        {
            result ^= Policy.GetHashCode();
        }

        return result;
    }
}