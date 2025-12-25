// <copyright file="BranchScenarioFilterProvider.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Library;

/// <summary>
/// A provider class for scenario filters, where branch name is the key.
/// </summary>
public sealed class BranchScenarioFilterProvider : IScenarioFilterProvider
{
    /// <summary>
    /// Initializes a new instance of the <see cref="BranchScenarioFilterProvider"/> class.
    /// </summary>
    public BranchScenarioFilterProvider()
    {
        ArgumentNullException.ThrowIfNull(Variables.SigningPolicyScenarioFilter);

        string scenarioFiltersFilePath = Variables.SigningPolicyScenarioFilter;
        if (!ResourceHelper.Exists(scenarioFiltersFilePath) && !RetryFileHelper.FileExists(scenarioFiltersFilePath))
        {
            throw new FileNotFoundException($"{nameof(BranchScenarioFilterProvider)} file not found '{nameof(scenarioFiltersFilePath)}'", scenarioFiltersFilePath);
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
    private List<Scenario>? GetScenarios()
    {
        List<Scenario>? scenarios = null;

        if (!string.IsNullOrWhiteSpace(Variables._BuildBranch))
        {
            ScenarioFilter[]? scenarioFilters = GetScenarioFilters();
            scenarioFilters.ForEach(scenarioFilter =>
            {
                scenarioFilter.Branches.ForEach(branch =>
                {
                    if (scenarioFilter?.Scenarios is not null && !string.IsNullOrWhiteSpace(branch))
                    {
                        bool branchMatch = false;

                        // If filter branch has a wildcard on the end of the branch name, do a contains search
                        if (branch.EndsWith('*') && Variables._BuildBranch.ContainsIgnoreCase(branch.TrimEnd('*')))
                        {
                            branchMatch = true;
                        }
                        // If filter branch is the same as build branch
                        else if (Variables._BuildBranch.EqualsIgnoreCase(branch))
                        {
                            branchMatch = true;
                        }

                        if (branchMatch)
                        {
                            scenarios ??= [];

                            scenarios.AddRange(scenarioFilter.Scenarios);
                        }
                    }
                });
            });
        }

        return scenarios;
    }

    /// <summary>
    /// Gets the scenarios filtered by architecture.
    /// </summary>
    /// <param name="architecture">The name of the architecture to match, or null or empty to match any architecture</param>
    /// <returns>The filtered list of scenarios.</returns>
    /// <remarks>If null or empty, that means there were no applicable filters.</remarks>
    public List<Scenario>? GetScenarios(string architecture)
    {
        if (!Enum.TryParse(architecture, out ArchitectureType architectureType))
        {
            architectureType = string.IsNullOrWhiteSpace(architecture)
                ? ArchitectureType.any
                : throw new ArgumentException($"Architecture 'architecture' is not an {nameof(ArchitectureType)}", nameof(architecture));
        }

        // Get the set of scenarios filtered by branch
        List<Scenario>? branchScenarios = GetScenarios();

        // Return a null response straight through
        if (branchScenarios is null)
        {
            return branchScenarios!;
        }
        // If caller didn't pass an architecture, return everything we have
        else if (string.IsNullOrWhiteSpace(architecture))
        {
            return branchScenarios;
        }
        else
        {
            // Go for an architecture match
            List<Scenario> archMatchingScenarios = branchScenarios.Where(scenario =>
            {
                // This scenario is marked for our requested architecture
                if (scenario?.ArchitectureCertificateInfos is not null && scenario.ArchitectureCertificateInfos.Exists(c => c.ArchitectureType == architectureType))
                {
                    return true;
                }

                // This scenario has no architectural limitations -- assumed to be 'any'
                // This scenario is explicitly marked as any
                return scenario?.ArchitectureCertificateInfos is null ||
                    scenario.ArchitectureCertificateInfos.Count is 0 ||
                    scenario.ArchitectureCertificateInfos.Exists(c => c.ArchitectureType is ArchitectureType.any);
            }).ToList();

            return archMatchingScenarios;
        }
    }

    /// <summary>
    /// Gets the scenario filters.
    /// </summary>
    /// <returns>Scenario filter collection or null if not found</returns>
    private ScenarioFilter[]? GetScenarioFilters()
    {
        ArrayOfScenarioFilter? arrayOfScenarioFilter = ArrayOfScenarioFilter.Deserialize(ScenarioFiltersFilePath);
        if (arrayOfScenarioFilter is not null)
        {
            return arrayOfScenarioFilter.ScenarioFilters;
        }

        return default;
    }
}