// ----------------------------------------------------------------------------------------
// <copyright file="IScenarioHandleFactory.cs" company="Microsoft">
//      Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Signing
{
    /// <summary>
    /// An interface defining a Scenario Handle Factory.
    /// </summary>
    public interface IScenarioHandleFactory
    {
        /// <summary>
        /// Creates a scenario handle based off the scenario description.
        /// </summary>
        /// <param name="scenarioDescription">The scenario description.</param>
        /// <returns>A scenario handle based off the scenario description.</returns>
        ScenarioHandle Create(ScenarioDescription scenarioDescription);
    }
}
