// <copyright file="AllowListFile.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Data.DataModels;

/// <summary>
/// A class representing the details of a certificate allow list file.
/// </summary>
public sealed class AllowListFile
{
    /// <summary>
    /// Gets the name of the file that is allow listed.
    /// </summary>
    public string? File { get; set; }

    /// <summary>
    /// Gets or sets the description of the file in the allow list.
    /// </summary>
    public string? Description { get; set; }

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
        if (obj is AllowListFile objToCompare)
        {
            toCompare = $"{objToCompare.File}{objToCompare.Description}";
        }

        return $"{File}{Description}".Equals(toCompare, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Returns a hash code for this instance.
    /// </summary>
    /// <returns>
    /// A hash code for this instance, suitable for use in hashing algorithms and data structures like a hash table.
    /// </returns>
    public override int GetHashCode()
    {
        int result = 3;

        if (File is not null)
        {
            result ^= File.GetHashCode();
        }

        if (Description is not null)
        {
            result ^= Description.GetHashCode();
        }

        return result;
    }
}