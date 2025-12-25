// <copyright file="StringExtensions.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Extensions;

/// <summary>
/// Extension methods for manipulating strings
/// </summary>
public static class StringExtensions
{
    /// <summary>
    /// Determines if a sequence contains the specified value while ignoring case
    /// </summary>
    /// <param name="value">The value.</param>
    /// <param name="containsValue">The contains value.</param>
    /// <returns><c>true</c> if [contains ignore case] [the specified contains value]; otherwise, <c>false</c>.</returns>
    public static bool ContainsIgnoreCase(this string value, string containsValue)
    {
        return !string.IsNullOrWhiteSpace(value) &&
            !string.IsNullOrWhiteSpace(containsValue) &&
            value.IndexOf(containsValue, StringComparison.OrdinalIgnoreCase) != -1;
    }

    /// <summary>
    /// Tests for string equality after first verifying that neither is null.
    /// </summary>
    /// <param name="s">The string to compare to.</param>
    /// <returns>True if the current string equals the other string and neither is null; False otherwise.</returns>
    public static bool DefinedAndEqual(this string self, string? s)
    {
        return self is not null &&
            s is not null &&
            self.EqualsIgnoreCase(s);
    }

    /// <summary>
    /// Tests if two strings match while ignoring case
    /// </summary>
    /// <param name="value1">The string to compare</param>
    /// <param name="value2">The string to compare to</param>
    /// <returns>true if the strings are equal</returns>
    public static bool EqualsIgnoreCase(this string? value1, string? value2)
    {
        return value1 is null ?
            value1 == value2 :
            value1.Equals(value2, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Checks if the first line contains [containsValue] case insensitive.
    /// </summary>
    /// <param name="value">The string to read and compare the first line</param>
    /// <param name="containsValue">The value to look for in the first line</param>
    /// <returns>true if the first line contains the value; otherwise false</returns>
    public static bool FirstLineContainsIgnoreCase(this string value, string containsValue)
    {
        bool result = false;

        if (!string.IsNullOrWhiteSpace(value))
        {
            using StringReader? reader = new(value);
            string? firstLine = reader.ReadLine();
            if (firstLine!.ContainsIgnoreCase(containsValue))
            {
                result = true;
            }
        }

        return result;
    }

    /// <summary>
    /// Returns a new string in which all occurrences of a specified [oldValue] in the current string are replaced with [newValue] while ignoring case
    /// </summary>
    /// <param name="input">The input.</param>
    /// <param name="oldValue">The old value.</param>
    /// <param name="newValue">The new value.</param>
    /// <returns>The new string after replacement</returns>
    public static string ReplaceIgnoreCase(this string input, string oldValue, string newValue)
    {
        // Regex below is slow, so use index of to compare first
        if (string.IsNullOrWhiteSpace(input) ||
            string.IsNullOrWhiteSpace(oldValue) ||
            newValue == null)
        {
            return input;
        }

        return input.Replace(oldValue, newValue, StringComparison.OrdinalIgnoreCase);
    }
}