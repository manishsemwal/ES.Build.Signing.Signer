namespace Microsoft.Build.Signing.Razzle
{
    using System;

    public static class StringExtensions
    {
        /// <summary>
        /// Tests for string equality after first verifying that neither is null.
        /// </summary>
        /// <param name="s">The string to compare to.</param>
        /// <returns>True if the current string equals the other string and neither is null; False otherwise.</returns>
        public static bool DefinedAndEqual(this string self, string s) => self != null && s != null && self.EqualsIgnoreCase(s);

        /// <summary>
        /// Compares two strings for equality in an ordinal, case-insensitive way.
        /// </summary>
        /// <param name="self">The string doing the comparing.</param>
        /// <param name="other">The string getting compared.</param>
        /// <returns>True if equal, false otherwise.</returns>
        public static bool EqualsIgnoreCase(this string self, string other) => self.Equals(other, StringComparison.OrdinalIgnoreCase);
    }
}