// <copyright file="ScenarioProvider.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Data;

using System.Runtime.Serialization;
using ES.Build.Signing.Data.DataModels;
using ES.Build.Signing.Data.Interfaces;

/// <summary>
/// A provider class for signing scenarios.
/// </summary>
public sealed class ScenarioProvider : IScenarioProvider
{
    /// <summary>
    /// Gets the scenarios file path.
    /// </summary>
    public string ScenariosFilePath { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="ScenarioProvider"/> class.
    /// </summary>
    /// <param name="scenariosFilePath">
    /// Optional. Specifies the file path or resource path to load scenarios from.
    /// In normal use, please use null, it will default to <see cref="ResourceConstants.ScenariosFilePath"/>
    /// </param>
    public ScenarioProvider(string? scenariosFilePath = null)
    {
        ScenariosFilePath = scenariosFilePath ?? ResourceConstants.ScenariosFilePath;
    }

    /// <summary>
    /// Gets the scenario matching the scenario description.
    /// </summary>
    /// <param name="scenarioDescription">The scenario description.</param>
    /// <returns>The scenario matching the scenario description.</returns>
    public Scenario GetScenario(ScenarioDescription scenarioDescription)
    {
        ArgumentNullException.ThrowIfNull(scenarioDescription);

        Scenario? scenario = string.IsNullOrWhiteSpace(scenarioDescription.ScenarioName) ? GetScenarioByOverrides(scenarioDescription) : GetScenarioByName(scenarioDescription);
        if (scenario is null)
        {
            throw new ArgumentException(
                    $"Unable to find scenario '{scenarioDescription}'",
                    scenarioDescription.ScenarioName ?? $"{scenarioDescription.EkuType} {scenarioDescription.AlgorithmType} {scenarioDescription.HashType} {scenarioDescription}");
        }

        return !ValidateScenario(scenario)
            ? throw new SerializationException("Scenario XML does not match the expected format, and is missing information. Please check that name, EKU, algorithm, hash, and certificate names are populated.")
            : scenario;
    }

    /// <summary>
    /// Validates the scenario.
    /// </summary>
    /// <param name="scenario">The scenario.</param>
    /// <returns>True if the scenario is valid, false otherwise.</returns>
    private static bool ValidateScenario(Scenario scenario)
    {
        return !string.IsNullOrWhiteSpace(scenario.Name) &&
               !string.IsNullOrWhiteSpace(scenario.EkuType) &&
               scenario.Algorithm.HasValue &&
               scenario.Hash.HasValue &&
               (scenario.CertificateInfos is not null && scenario.CertificateInfos.Count != 0 ||
               scenario.ArchitectureCertificateInfos is not null && scenario.ArchitectureCertificateInfos.Count != 0);
    }

    /// <summary>
    /// Gets the scenarios.
    /// </summary>
    /// <returns>An enumerable of scenarios.</returns>
    public Scenario[] GetScenarios()
    {
        if (!ResourceHelper.Exists(ScenariosFilePath) && !RetryFileHelper.FileExists(ScenariosFilePath))
        {
            throw new FileNotFoundException($"Unable to find {nameof(ScenariosFilePath)} '{ScenariosFilePath}'", ScenariosFilePath);
        }

        string xml = ResourceHelper.Exists(ScenariosFilePath)
            ? ResourceHelper.ReadAllText(ScenariosFilePath) ?? string.Empty
            : RetryFileHelper.ReadAllText(ScenariosFilePath);

        ArrayOfScenario? arrayOfScenarios = ArrayOfScenario.Deserialize(xml);
        return arrayOfScenarios?.Scenarios ?? [];
    }

    /// <summary>
    /// Gets the scenario by the override values.
    /// </summary>
    /// <param name="scenarioDescription">The scenario description.</param>
    /// <returns>The scenario.</returns>
    private Scenario? GetScenarioByOverrides(ScenarioDescription scenarioDescription)
    {
        Scenario scenario = new()
        {
            EkuType = scenarioDescription.EkuType,
            Algorithm = scenarioDescription.AlgorithmType,
            Hash = scenarioDescription.HashType
        };
        // When there is no match at all return null.
        Scenario? foundScenario = null;

        // When there is no specific architecture given or the architecture
        // given is any, return the first or default scenario found.
        if (string.IsNullOrWhiteSpace(scenarioDescription.Architecture)
            || scenarioDescription.Architecture.EqualsIgnoreCase(ArchitectureType.any.ToString()))
        {
            foundScenario = GetScenarios()?.FirstOrDefault(scen => scen.Equals(scenario));
        }
        else
        {
            // When there is a specific architecture given, find a match on architecture
            foundScenario = GetScenarios()?.FirstOrDefault(scen =>
                scen.Equals(scenario) &&
                (scen.ArchitectureCertificateInfos is not null &&
                scen.ArchitectureCertificateInfos.Exists(a => a.ArchitectureType.ToString().EqualsIgnoreCase(scenarioDescription.Architecture))));

            // When there is a specific architecture given, but no match was found,
            // find a match with just alg/eku/hashtype
            if (foundScenario is null)
            {
                foundScenario = GetScenarios().FirstOrDefault(scen => scen.Equals(scenario));
            }
        }

        return foundScenario;
    }

    /// <summary>
    /// Gets the scenario by name or combination of name and overrides.
    /// </summary>
    /// <param name="scenarioDescription">The scenario description.</param>
    /// <returns>The scenario.</returns>
    private Scenario? GetScenarioByName(ScenarioDescription scenarioDescription)
    {
        Scenario scenario = new()
        {
            Name = scenarioDescription.ScenarioName
        };

        IEnumerable<Scenario> scenarios = GetScenarios();
        return scenarios?.FirstOrDefault(s => s.Equals(scenario));
    }
}