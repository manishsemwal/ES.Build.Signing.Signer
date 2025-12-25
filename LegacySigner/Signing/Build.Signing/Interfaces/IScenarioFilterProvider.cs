// ----------------------------------------------------------------------------------------
// <copyright file="IScenarioFilterProvider.cs" company="Microsoft">
//      Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Signing
{
    using System.Collections.Generic;

    /// <summary>
    /// An interface defining the scenario filter provider.
    /// </summary>
    public interface IScenarioFilterProvider
    {
        /// <summary>
        /// Gets the scenarios.
        /// </summary>
        /// <param name="architecture">The name of the architecture to match</param>
        /// <returns>The filtered list of scenarios.</returns>
        /// <remarks>If null or empty, that means there were no applicable filters.</remarks>
        IEnumerable<Scenario> GetScenarios(string architecture);
    }
}
