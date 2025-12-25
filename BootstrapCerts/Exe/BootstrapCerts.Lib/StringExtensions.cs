// ---------------------------------------------------------------------------
// <copyright file="StringExtensions.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ---------------------------------------------------------------------------

namespace Microsoft.Internal.Windows.Build.Signing.CertInstallation;

/// <summary>
/// A set of extensions for string and string[] types.
/// </summary>
public static class StringExtensions
{
    /// <summary>
    /// Joins an array of items into a string, delimited with commas, and an "and" before the last item.
    /// For example: "string1, string2, and string3".
    /// </summary>
    /// <param name="items">The items to join.</param>
    /// <returns>The combined string.</returns>
    public static string ToListString(this string[] items)
    {
        if (items.Length == 1)
        {
            return $"{items.First()}";
        }

        StringBuilder sb = new(items.First());
        for (int i = 1; i < items.Length - 1; i++)
        {
            sb.Append($", {items[i]}");
        }
        sb.Append($" and {items.Last()}");

        return sb.ToString();
    }

    /// <summary>
    /// Compares two strings for equality in an ordinal, case-insensitive way.
    /// </summary>
    /// <param name="self">The string doing the comparing.</param>
    /// <param name="other">The string getting compared.</param>
    /// <returns>True if equal, false otherwise.</returns>
    public static bool EqualsIgnoreCase(this string self, string other) => self.Equals(other, StringComparison.OrdinalIgnoreCase);
}