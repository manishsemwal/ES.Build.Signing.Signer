// <copyright file="CheckScenarioCommand.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Library;

using System.ComponentModel;

/// <summary>
/// Command line options to check if the specified signing scenario is enabled on this branch.
/// </summary>
[Description("Checks if the specified scenario is enabled on this branch")]
[VerbName("check")]
[SupportSpaceAsOptionValueSeparator]
public sealed class CheckScenarioCommand : TelemetryOptionsBase
{
    private const string Sn11Eku = "sn11";
    private const string Sn20Eku = "sn20";

    /// <summary>
    /// Gets or sets the signing scenario.
    /// </summary>
    /// <remarks>
    /// THIS IS A CRITICAL SUMMARY EVENT, DO NOT REMOVE CATEGORY
    /// </remarks>
    [Description("The signing scenario to check (e.g. cs-sha1-file)")]
    [Aliases(OptionsConstants.ScenarioOption)]
    [Category(OptionsConstants.SummaryEvent)]
    public string? SigningScenario { get; set; }

    /// <summary>
    /// This is the method that gets called once arguments are fully parsed.
    /// </summary>
    /// <returns>The exit code for the command - zero is success.</returns>
    protected override int Run()
    {
        LogVerboseInfoToStdOut = false;
        Initialize(nameof(CheckScenarioCommand));
        using ITelemetryWatcher w = WatchRun();

        int returnCode = ExitCode_Success;
        try
        {
            bool scenarioEnabled = CheckScenario(SigningScenario);
            Log.InfoCommandOutput($"ScenarioEnabled={scenarioEnabled}");
        }
        catch (Exception e)
        {
            Log.Error(ErrorCodes.UnhandledException, $"Unhandled exception when running command {nameof(CheckScenarioCommand)}");
            Log.Exception(ErrorCodes.UnhandledException, e);
            returnCode = (int)ErrorCodes.UnhandledException;
        }

        return LogTelemetrySummary(nameof(CheckScenarioCommand), exitCode: returnCode);
    }

    /// <summary>
    /// Check to see if the passed signing scenario is enabled
    /// </summary>
    /// <param name="signingScenario"></param>
    /// <returns></returns>
    private static bool CheckScenario(string? signingScenario)
    {
        ArgumentNullException.ThrowIfNull(signingScenario);

        // Parse the signing scenario
        string[] scenarioComponents = signingScenario.Split('|', '-');
        if (scenarioComponents.Length != 3)
        {
            throw new ArgumentException("Signing scenario does not have expected format (<EkuType>-<Algorithm>-<HashType>)", nameof(signingScenario));
        }

        // Strong-name scenarios are always enabled.
        string ekuType = scenarioComponents[0];
        bool scenarioEnabled;
        if (string.Equals(ekuType, Sn11Eku, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(ekuType, Sn20Eku, StringComparison.OrdinalIgnoreCase))
        {
            Log.Info($"Signing scenario {signingScenario} is enabled because it is a strong-name signing scenario.");
            scenarioEnabled = true;
        }
        else
        {
            // Convert the string to a ScenarioDescription
            ScenarioDescription description = new(ekuType,
                (AlgorithmType)Enum.Parse(typeof(AlgorithmType), scenarioComponents[1], true),
                (HashType)Enum.Parse(typeof(HashType), scenarioComponents[2], true));

            // Look up the scenario handle
            IScenarioHandleFactory scenarioHandleFactory = new ScenarioHandleFactory();
            ScenarioHandle scenarioHandle = scenarioHandleFactory.Create(description);
            Log.Info($"Checking if signing scenario is enabled: {signingScenario} ({scenarioHandle})");

            // Query the filter set
            IScenarioFilterProvider scenarioFilterProvider = new BranchScenarioFilterProvider();
            List<Scenario> filterScenarios = scenarioHandle.Architecture is not null ? 
                scenarioFilterProvider.GetScenarios(scenarioHandle.Architecture)?.ToList() ?? [] : [];

            if (filterScenarios.Count == 0)
            {
                Log.Info($"Signing scenario {signingScenario} is enabled because there are no active filters.");
                scenarioEnabled = true;
            }
            else if (scenarioHandle.Scenario is not null && filterScenarios.Contains(scenarioHandle.Scenario))
            {
                Log.Info($"Signing scenario {signingScenario} is enabled in the active filter set.");
                scenarioEnabled = true;
            }
            else
            {
                Log.Info($"Signing scenario {signingScenario} is not enabled in the active filter set.");
                scenarioEnabled = false;
            }
        }

        return scenarioEnabled;
    }
}