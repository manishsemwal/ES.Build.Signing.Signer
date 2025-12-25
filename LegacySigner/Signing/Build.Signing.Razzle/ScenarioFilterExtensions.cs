// ----------------------------------------------------------------------------------------
// <copyright file="ScenarioFilterExtensions.cs" company="Microsoft">
//      Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Signing.Razzle
{
    using System;
    using System.Collections.Generic;
    using System.Linq;

    /// <summary>
    /// Extension methods to help with ScenarioFilter matching.
    /// </summary>
    public static class ScenarioFilterExtensions
    {
        /// <summary>
        /// Determines whether the scenario filter contains key.
        /// </summary>
        /// <param name="scenarioFilter">The scenario filter.</param>
        /// <param name="key">The key.</param>
        /// <returns>True if the filter contains a matching key, false otherwise.</returns>
        public static bool ContainsKey(this ScenarioFilter scenarioFilter, string key)
        {
            if (scenarioFilter == null)
            {
                throw new ArgumentNullException("scenarioFilter");
            }

            if (string.IsNullOrWhiteSpace(key))
            {
                throw new ArgumentException("Key is null or whitespace.", "key");
            }

            return scenarioFilter.Keys.Contains(key, StringComparer.OrdinalIgnoreCase) ||
                   scenarioFilter.Keys.Any(filterKey => filterKey.EndsWith("*", StringComparison.OrdinalIgnoreCase) && key.StartsWith(filterKey.TrimEnd('*'), StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// Gets the best match scenario filter.
        /// </summary>
        /// <param name="scenarioFilters">The scenario filters.</param>
        /// <param name="key">The key.</param>
        /// <returns>The filter that best matches the key.</returns>
        public static ScenarioFilter GetBestMatch(this IEnumerable<ScenarioFilter> scenarioFilters, string key)
        {
            if (scenarioFilters == null)
            {
                throw new ArgumentNullException("scenarioFilters");
            }

            if (string.IsNullOrWhiteSpace(key))
            {
                throw new ArgumentException("Key is null or whitespace.", "key");
            }

            ScenarioFilter scenarioFilter = null;
            if (scenarioFilters.Any())
            {
                // Always a prefer an exact match over a wild card match.
                scenarioFilter = scenarioFilters.SingleOrDefault(filter => filter.Keys.Contains(key, StringComparer.OrdinalIgnoreCase));
                if (scenarioFilter == null)
                {
                    // The longest wild card match is going to be the best wild card match.
                    string wildCardMatch = scenarioFilters.SelectMany(filter => filter.Keys.Where(filterKey => filterKey.EndsWith("*", StringComparison.OrdinalIgnoreCase) &&
                                                                                                               key.StartsWith(filterKey.TrimEnd('*'), StringComparison.OrdinalIgnoreCase)))
                                                                .Aggregate(string.Empty, (longest, current) => longest.Length > current.Length ? longest : current);

                    if (!string.IsNullOrWhiteSpace(wildCardMatch))
                    {
                        scenarioFilter = scenarioFilters.SingleOrDefault(filter => filter.Keys.Contains(wildCardMatch, StringComparer.OrdinalIgnoreCase));
                    }
                }
            }

            return scenarioFilter;
        }
    }
}
