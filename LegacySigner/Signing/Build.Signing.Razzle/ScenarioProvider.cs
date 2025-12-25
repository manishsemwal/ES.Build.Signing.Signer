// ----------------------------------------------------------------------------------------
// <copyright file="ScenarioProvider.cs" company="Microsoft">
//      Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Signing.Razzle
{
    using Microsoft.Internal.Windows.Tools.Build.Utilities;
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    //using System.IO; Use Long versions of Path, Directory, and File
    using System.Linq;
    using System.Runtime.Serialization;

    /// <summary>
    /// A provider class for scenarios.
    /// </summary>
    public sealed class ScenarioProvider : IScenarioProvider
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="ScenarioProvider"/> class.
        /// </summary>
        /// <param name="scenariosFilePath">The scenarios file path.</param>
        public ScenarioProvider(string scenariosFilePath)
        {
            if (string.IsNullOrWhiteSpace(scenariosFilePath))
            {
                throw new ArgumentException("Path is null or whitespace.", "scenariosFilePath");
            }

            ScenariosFilePath = Environment.ExpandEnvironmentVariables(scenariosFilePath);
        }

        /// <summary>
        /// Gets the scenarios file path.
        /// </summary>
        public string ScenariosFilePath { get; private set; }

        /// <summary>
        /// Gets the scenario matching the scenario description.
        /// </summary>
        /// <param name="scenarioDescription">The scenario description.</param>
        /// <returns>The scenario matching the scenario description.</returns>
        public Scenario GetScenario(ScenarioDescription scenarioDescription)
        {
            if (scenarioDescription == null)
            {
                throw new ArgumentNullException(nameof(scenarioDescription));
            }

            Scenario scenario = string.IsNullOrWhiteSpace(scenarioDescription.ScenarioName) ? GetScenarioByOverrides(scenarioDescription) : GetScenarioByName(scenarioDescription);
            if (scenario == null)
            {
                throw new ArgumentException(
                    string.Format(
                        CultureInfo.InvariantCulture,
                        "Unable to find scenario '{0}'.",
                        scenarioDescription.ScenarioName ?? string.Format(CultureInfo.InvariantCulture, "{0} {1} {2} {3}", scenarioDescription.EkuType, scenarioDescription.AlgorithmType, scenarioDescription.HashType, scenarioDescription.Architecture)),
                    "scenarioDescription");
            }

            if (!ValidateScenario(scenario))
            {
                throw new SerializationException("Scenario XML does not match the expected format, and is missing information. Please check that name, EKU, algorithm, hash, and certificate names are populated.");
            }

            return scenario;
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
                   ((scenario.CertificateInfos != null && scenario.CertificateInfos.Any()) ||
                        (scenario.ArchitectureCertificateInfos != null && scenario.ArchitectureCertificateInfos.Any()));
        }

        /// <summary>
        /// Gets the scenarios.
        /// </summary>
        /// <returns>An enumerable of scenarios.</returns>
        public IEnumerable<Scenario> GetScenarios()
        {
            if (!LongFile.Exists(ScenariosFilePath))
            {
                throw new System.IO.FileNotFoundException("Unable to find scenarios file.", ScenariosFilePath);
            }

            using (System.IO.FileStream fileStream = LongFile.OpenRead(ScenariosFilePath))
            {
                DataContractSerializer serializer = new DataContractSerializer(typeof(IEnumerable<Scenario>));
                return (IEnumerable<Scenario>)serializer.ReadObject(fileStream);
            }
        }

        /// <summary>
        /// Gets the scenario by the override values.
        /// </summary>
        /// <param name="scenarioDescription">The scenario description.</param>
        /// <returns>The scenario.</returns>
        private Scenario GetScenarioByOverrides(ScenarioDescription scenarioDescription)
        {
            Scenario scenario = new Scenario
                                {
                                    EkuType = scenarioDescription.EkuType,
                                    Algorithm = scenarioDescription.AlgorithmType,
                                    Hash = scenarioDescription.HashType
                                };
            // When there is no match at all return null.
            Scenario foundScenario = null;

            // When there is no specific architecture given or the architecture
            // given is any, return the first or default scenario found.
            if (   string.IsNullOrWhiteSpace(scenarioDescription.Architecture)
                || scenarioDescription.Architecture.EqualsIgnoreCase("any"))
            {
                foundScenario = GetScenarios().FirstOrDefault(scen => scen.Equals(scenario));
            }
            else
            {
                // When there is a specific architecture given, find a match on architecture
                foundScenario = GetScenarios().FirstOrDefault(scen => scen.Equals(scenario)
                                                                  && (scen.ArchitectureCertificateInfos != null && scen.ArchitectureCertificateInfos.Keys.Contains(scenarioDescription.Architecture.ToUpperInvariant())));

                // When there is a specific architecture given, but no match was found,
                // find a match with just alg/eku/hashtype
                if (foundScenario == null)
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
        private Scenario GetScenarioByName(ScenarioDescription scenarioDescription)
        {
            Scenario scenario = new Scenario
                                {
                                    Name = scenarioDescription.ScenarioName
                                };

            return GetScenarios().SingleOrDefault(scen => scen.Equals(scenario));
        }
    }
}
