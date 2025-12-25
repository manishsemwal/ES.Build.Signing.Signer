// <copyright file="CollectionExtensions.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Extensions;

/// <summary>
/// Extension methods for manipulating collections
/// </summary>
public static class CollectionExtensions
{
    /// <summary>
    /// Determines whether [contains ignore case] [the specified contains value].
    /// </summary>
    /// <param name="value">The value.</param>
    /// <param name="containsValue">The contains value.</param>
    /// <returns><c>true</c> if [contains ignore case] [the specified contains value]; otherwise, <c>false</c>.</returns>
    public static bool ContainsIgnoreCase(this IEnumerable<string>? value, string containsValue)
    {
        return value is not null && value.Any(f => f.EqualsIgnoreCase(containsValue));
    }

    /// <summary>
    /// For each loop with null check
    /// </summary>
    /// <typeparam name="T">The type</typeparam>
    /// <param name="collection">The collection.</param>
    /// <param name="action">The action.</param>
    public static void ForEach<T>(this IEnumerable<T>? collection, Action<T> action)
    {
        if (collection is null)
        {
            return;
        }

        if (collection is List<T> list)
        {
            list.ForEach(action);
        }
        else if (collection is T[] array)
        {
            foreach (T item in array)
            {
                action(item);
            }
        }
        else
        {
            foreach (T item in collection)
            {
                action(item);
            }
        }
    }

    /// <summary>
    /// Determines whether [is null or empty].
    /// </summary>
    /// <param name="values">The values.</param>
    /// <returns><c>true</c> if [is null or empty] [the specified values]; otherwise, <c>false</c>.</returns>
    public static bool IsNullOrEmpty<T>(this List<T>? values)
    {
        return values is null || values.Count is 0;
    }

    /// <summary>
    /// Determines whether [is null or empty].
    /// </summary>
    /// <param name="values">The values.</param>
    /// <returns><c>true</c> if [is null or empty] [the specified values]; otherwise, <c>false</c>.</returns>
    public static bool IsNullOrEmpty<K, V>(this Dictionary<K, V>? values) where K : notnull
    {
        return values is null || values.Count is 0;
    }

    /// <summary>
    /// Determines whether [is null or empty].
    /// </summary>
    /// <param name="values">The values.</param>
    /// <returns><c>true</c> if [is null or empty] [the specified values]; otherwise, <c>false</c>.</returns>
    public static bool IsNullOrEmpty(this string[]? values)
    {
        return values is null || values.Length is 0;
    }

    /// <summary>
    /// Checks whether the current IEnumerable is null or empty
    /// </summary>
    /// <typeparam name="T">The type of items in the collection</typeparam>
    /// <param name="collection">The IEnumerable to check</param>
    /// <returns>true if null or empty</returns>
    public static bool IsNullOrEmpty<T>(this IEnumerable<T>? collection)
    {
        return collection == null || !collection.Any();
    }
}