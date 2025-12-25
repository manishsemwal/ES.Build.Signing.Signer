// <copyright file="IEnumerableExtensions.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.SignToolInterceptor.Extensions;

using System.Collections.Generic;

internal static class IEnumerableExtensions
{
    /// <summary>
    /// Gets the index of the item in the collection.
    /// </summary>
    /// <typeparam name="T">The object type.</typeparam>
    /// <param name="source">The source enumerable, can be null (will always return -1).</param>
    /// <param name="searchItem">The item to find</param>
    /// <param name="comparer">The comparer to use, if null, the default comparer will be used.</param>
    /// <returns>The item index or -1 if not found.</returns>
    public static int IndexOfItem<T>(this IEnumerable<T> source, T searchItem, IEqualityComparer<T> comparer = null)
    {
        int index = 0;
        comparer ??= EqualityComparer<T>.Default;
        foreach (T item in source ?? [])
        {
            if (comparer.Equals(item, searchItem))
            {
                return index;
            }

            index++;
        }

        return -1;
    }
}
