// ----------------------------------------------------------------------------------------
// <copyright file="IScenarioProvider.cs" company="Microsoft">
//      Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Signing
{
    using System.Collections.Generic;

    /// <summary>
    /// An interface defining a scenario provider.
    /// </summary>
    public interface IScenarioProvider
    {
        /// <summary>
        /// Gets the scenario matching the scenario description.
        /// </summary>
        /// <param name="scenarioDescription">The scenario description.</param>
        /// <returns>The scenario matching the description.</returns>
        Scenario GetScenario(ScenarioDescription scenarioDescription);

        /// <summary>
        /// Gets the scenarios.
        /// </summary>
        /// <returns>An enumerable of scenarios.</returns>
        IEnumerable<Scenario> GetScenarios();
    }
}
