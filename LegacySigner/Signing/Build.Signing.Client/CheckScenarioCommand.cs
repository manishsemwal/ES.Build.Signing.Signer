// ----------------------------------------------------------------------------------------
// <copyright file="CheckScenarioCommand.cs" company="Microsoft">
//      Copyright (c) Microsoft. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------

namespace Microsoft.Build.Signing.Client
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.Linq;
    using Autofac;
    using Microsoft.Build.Common.OsgTools;
    using Microsoft.Build.Signing;

    /// <summary>
    /// Command to checks if the specified signing scenario is enabled on this branch
    /// </summary>
    [Command(
        "check",
        BriefUsage = "check -s <Signing scenario>",
        BriefDescription = "Checks if the specified scenario is enabled on this branch",
        GeneralInformation = "Parses the signing scenarios file and then determines if the specified scenario is armed for signing on this branch.",
        AllowNoNameOptions = false)]
    // ReSharper disable once UnusedMember.Global - CommandLine system uses reflection to reach this class
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Performance", "CA1811:AvoidUncalledPrivateCode")]
    public sealed class ScenarioCheckCommand : Command
    {
        /// <summary>
        /// The signing scenario option.
        /// </summary>
        private const string SigningScenarioOption = "s";

        /// <summary>
        /// Gets or sets the signing scenario.
        /// </summary>
        [Option(ScenarioCheckCommand.SigningScenarioOption, OptionValueType.ValueRequired, Description = ScenarioCheckCommand.SigningScenarioOption + ": The signing scenario to check (e.g. cs-sha1-file)")]
        public string SigningScenario { get; set; }

        /// <summary>
        /// Subclasses implement this method for the run implementation.
        /// </summary>
        protected override void OnRun()
        {
            using (CommandTraceListener traceListener = new CommandTraceListener(this.Output, this.Error))
            {
                try
                {
                    Trace.Listeners.Add(traceListener);
                    bool scenarioEnabled = this.CheckScenario(this.SigningScenario);
                    this.Output.WriteLine("ScenarioEnabled={0}", scenarioEnabled ? "true" : "false");
                    this.ReturnCode = 0;
                }
                catch (Exception e)
                {
                    this.Error.WriteLine("Error during check: '{0}'.", e.Message);
                    Debug.WriteLine("Exception: {0}", e);
                    this.ReturnCode = 255;
                }
                finally
                {
                    Trace.Flush();
                    Trace.Listeners.Remove(traceListener);
                }
            }
        }

        /// <summary>
        /// Check to see if the passed signing scenario is enabled
        /// </summary>
        /// <param name="signingScenario"></param>
        /// <returns></returns>
        bool CheckScenario(string signingScenario)
        {
            bool scenarioEnabled = false;

            // Parse the signing scenario
            string[] scenarioComponents = signingScenario.Split('|', '-');
            if (scenarioComponents.Length != 3)
            {
                throw new ArgumentException("Signing scenario does not have expected format (<EkuType>-<Algorithm>-<HashType>)", nameof(signingScenario));
            }

            // Strong-name scenarios are always enabled.
            string ekuType = scenarioComponents[0];
            if (String.Equals(ekuType, Sn11Eku, StringComparison.OrdinalIgnoreCase) ||
                String.Equals(ekuType, Sn20Eku, StringComparison.OrdinalIgnoreCase))
            {
                this.Output.WriteLine("Signing scenario {0} is enabled because it is a strong-name signing scenario.", signingScenario);
                scenarioEnabled = true;
            }
            else
            {
                IContainer container = ClientBuilder.GetClientContainer().Build();

                // Convert the string to a ScenarioDescription
                ScenarioDescription description = new ScenarioDescription(ekuType,
                    (AlgorithmType)Enum.Parse(typeof(AlgorithmType), scenarioComponents[1], true),
                    (HashType)Enum.Parse(typeof(HashType), scenarioComponents[2], true));

                // Look up the scenario handle
                IScenarioHandleFactory scenarioHandleFactory = container.Resolve<IScenarioHandleFactory>();
                ScenarioHandle scenarioHandle = scenarioHandleFactory.Create(description);
                this.Output.WriteLine("Checking if signing scenario is enabled: {0} ({1})", signingScenario, scenarioHandle.Scenario.Name);

                // Query the filter set
                IScenarioFilterProvider scenarioFilterProvider = container.Resolve<IScenarioFilterProvider>();
                var filterScenarios = scenarioFilterProvider.GetScenarios(scenarioHandle.Architecture)?.ToList() ?? new List<Scenario>();

                if (!filterScenarios.Any())
                {
                    this.Output.WriteLine("Signing scenario {0} is enabled because there are no active filters.", signingScenario);
                    scenarioEnabled = true;
                }
                else if (filterScenarios.Contains(scenarioHandle.Scenario))
                {
                    this.Output.WriteLine("Signing scenario {0} is enabled in the active filter set.", signingScenario);
                    scenarioEnabled = true;
                }
                else
                {
                    this.Output.WriteLine("Signing scenario {0} is not enabled in the active filter set.", signingScenario);
                    scenarioEnabled = false;
                }
            }

            return scenarioEnabled;
        }

        const string Sn11Eku = "sn11";
        const string Sn20Eku = "sn20";
    }
}
