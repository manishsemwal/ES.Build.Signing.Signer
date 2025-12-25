// <copyright file="ReleaseCertificateDetails.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Data.DataModels;

/// <summary>
/// A class representing release certificate details.
/// </summary>
public sealed class ReleaseCertificateDetails
{
    /// <summary>
    /// Gets or sets the display name.
    /// </summary>
    public string DisplayName { get; set; } = "Microsoft Windows";

    /// <summary>
    /// Gets or sets the root.
    /// </summary>
    public string? Root { get; set; }

    /// <summary>
    /// Gets or sets the signers.
    /// </summary>
    public string[]? Signers { get; set; }

    /// <summary>
    /// Gets or sets the URL.
    /// </summary>
    public string Url { get; set; } = "http://www.microsoft.com/windows";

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
        if (obj is ReleaseCertificateDetails objToCompare)
        {
            toCompare = $"{objToCompare.DisplayName}{objToCompare.Root}{objToCompare.Url}";

            if (objToCompare.Signers is not null)
            {
                toCompare += string.Join(string.Empty, objToCompare.Signers);
            }
        }

        string current = $"{DisplayName}{Root}{Url}";
        if (Signers is not null)
        {
            current += string.Join(string.Empty, Signers);
        }

        return current.EqualsIgnoreCase(toCompare);
    }

    /// <summary>
    /// Returns a hash code for this instance.
    /// </summary>
    /// <returns>
    /// A hash code for this instance, suitable for use in hashing algorithms and data structures like a hash table.
    /// </returns>
    public override int GetHashCode()
    {
        int result = 17;

        if (DisplayName is not null)
        {
            result ^= DisplayName.GetHashCode();
        }

        if (Root is not null)
        {
            result ^= Root.GetHashCode();
        }

        if (Url is not null)
        {
            result ^= Url.GetHashCode();
        }

        if (Signers is not null)
        {
            result ^= string.Join(string.Empty, Signers).GetHashCode();
        }

        return result;
    }
}