// ----------------------------------------------------------------------------------------
// <copyright file="BranchScenarioFilterProvider.cs" company="Microsoft">
//      Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Signing.Razzle
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel.Composition;
    //using System.IO; Use Long versions of Path, Directory, and File
    using System.Linq;
    using System.Runtime.Serialization;
    using Microsoft.Build.Signing.Razzle.Properties;
    using Microsoft.Internal.Windows.Tools.Build.Utilities;

    /// <summary>
    /// A provider class for scenario filters, where branch name is the key.
    /// </summary>
    public sealed class BranchScenarioFilterProvider : IScenarioFilterProvider
    {
        /// <summary>
        /// The branch variable to get the key value from.
        /// </summary>
        private const string BranchVariable = "_BuildBranch";

        /// <summary>
        /// Initializes a new instance of the <see cref="BranchScenarioFilterProvider"/> class.
        /// </summary>
        public BranchScenarioFilterProvider(IBuildConfigProvider buildConfig)
        {
            var scenarioFiltersFilePath = Environment.ExpandEnvironmentVariables(buildConfig.GetConfig("signing.policy.scenariofilter"));
            if (!LongFile.Exists(scenarioFiltersFilePath))
            {
                throw new System.IO.FileNotFoundException(FormattableString.Invariant($"Scenario Filters xml file '{scenarioFiltersFilePath}' not found"), scenarioFiltersFilePath);
            }
            ScenarioFiltersFilePath = scenarioFiltersFilePath;
        }

        /// <summary>
        /// Gets the scenario filters file path.
        /// </summary>
        public string ScenarioFiltersFilePath { get; private set; }

        /// <summary>
        /// Gets the scenarios without architecture filtering.
        /// This is a private method used by the architecture-specific version of GetScenarios()
        /// </summary>
        /// <returns>
        /// The filtered list of scenarios.
        /// </returns>
        /// <remarks>If null or empty, that means there were no applicable filters.</remarks>
        private IEnumerable<Scenario> GetScenarios()
        {
            IEnumerable<Scenario> scenarios = null;
            string key = Environment.GetEnvironmentVariable(BranchScenarioFilterProvider.BranchVariable);

            // No need to error out if key is null or whitespace, just return no scenarios.
            if (!string.IsNullOrWhiteSpace(key))
            {
                IEnumerable<ScenarioFilter> scenarioFilters = this.GetScenarioFilters();
                if (scenarioFilters != null && scenarioFilters.Any())
                {
                    ScenarioFilter scenarioFilter = scenarioFilters.GetBestMatch(key);
                    if (scenarioFilter != null)
                    {
                        scenarios = scenarioFilter.Scenarios;
                    }
                }
            }

            return scenarios;
        }

        /// <summary>
        /// Gets the scenarios filtered by architecture.
        /// </summary>
        /// <param name="architecture">The name of the architecture to match, or null or empty to match any architecture</param>
        /// <returns>The filtered list of scenarios.</returns>
        /// <remarks>If null or empty, that means there were no applicable filters.</remarks>
        public IEnumerable<Scenario> GetScenarios(string architecture)
        {
            // Get the set of scenarios filtered by branch
            IEnumerable<Scenario> branchScenarios = this.GetScenarios();

            // Return a null response straight through
            if (branchScenarios == null)
            {
                return branchScenarios;
            }
            // If caller didn't pass an architecture, return everything we have
            else if (String.IsNullOrWhiteSpace(architecture))
            {
                return branchScenarios;
            }
            else
            {
                // Go for an architecture match
                IEnumerable<Scenario> archMatchingScenarios = branchScenarios.Where(scen =>
                {
                    if (scen.ArchitectureCertificateInfos == null ||
                        !scen.ArchitectureCertificateInfos.Any())
                    {
                        // This scenario has no architectural limitations -- assumed to be 'any'
                        return true;
                    }
                    else if (scen.ArchitectureCertificateInfos.ContainsKey("any"))
                    {
                        // This scenario is explicitly marked as any
                        return true;
                    }
                    else if (scen.ArchitectureCertificateInfos.ContainsKey(architecture))
                    {
                        // This scenario is marked for our requested architecture
                        return true;
                    }
                    else
                    {
                        return false;
                    }
                });

                return archMatchingScenarios;
            }
        }

        /// <summary>
        /// Gets the scenario filters.
        /// </summary>
        /// <returns>An enumerable of scenario filters.</returns>
        private IEnumerable<ScenarioFilter> GetScenarioFilters()
        {
            IEnumerable<ScenarioFilter> scenarioFilters = null;

            // If the file does not exist, then no filters apply.
            if (LongFile.Exists(this.ScenarioFiltersFilePath))
            {
                using (System.IO.FileStream fileStream = LongFile.OpenRead(this.ScenarioFiltersFilePath))
                {
                    DataContractSerializer serializer = new DataContractSerializer(typeof(IEnumerable<ScenarioFilter>));
                    scenarioFilters = (IEnumerable<ScenarioFilter>)serializer.ReadObject(fileStream);
                }
            }

            return scenarioFilters;
        }
    }
}
