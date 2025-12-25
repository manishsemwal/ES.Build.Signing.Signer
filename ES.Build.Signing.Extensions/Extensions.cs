// <copyright file="Extensions.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Extensions;

using System.Text;

/// <summary>
/// Extension methods.
/// </summary>
public static class Extensions
{
    /// <summary>
    /// Converts an array of bytes into a String.
    /// This is a replacement for BitConverter.ToString() as it does not add the dashes in the string
    /// </summary>
    /// <param name="value">The value to convert</param>
    /// <returns>The string representation of the [value]</returns>
    public static string ToStringWithoutDashes(this byte[] value)
    {
        ArgumentNullException.ThrowIfNull(value);

        if (value.Length <= 0)
        {
            return string.Empty;
        }

        int index = 0;
        StringBuilder builder = new(value.Length * 2);
        for (int i = 0; i < value.Length * 3; i += 3)
        {
            byte b = value[index++];
            builder.Append((b / 16).HexValue());
            builder.Append((b % 16).HexValue());
        }

        return builder.ToString();
    }

    /// <summary>
    /// Gets the hex value for an int
    /// </summary>
    /// <param name="value">value to convert</param>
    /// <returns>hex value for the passed in [value]</returns>
    public static char HexValue(this int value)
    {
        return value < 10 ? (char)(value + '0') : (char)(value - 10 + 'A');
    }
}
