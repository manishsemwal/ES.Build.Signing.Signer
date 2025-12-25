// <copyright file="PipelineTestMethodAttribute.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.TestExtensions;

using Microsoft.VisualStudio.TestTools.UnitTesting;

public class PipelineTestMethodAttribute : TestMethodAttribute
{
    private const string AdoEnvVar = "SYSTEM_DEFINITIONID";
    private const string NonAdoMsg = "Test can only be run in an ADO pipeline.";

    public PipelineTestMethodAttribute() : base() {}
    public PipelineTestMethodAttribute(string displayName) : base(displayName) {}


    /// <summary>
    /// Overrides the base execute method, short-circuits test execution if not in ADO pipeline.
    /// </summary>
    /// <param name="testMethod"></param>
    /// <returns>A collection of results from the base method, or an inconclusive result.</returns>
    public override TestResult[] Execute(ITestMethod testMethod)
    {
        return IsFromPipeLineBuild()
            ? base.Execute(testMethod) // Detected pipeline environment, can execute as normal
            : [ new TestResult()
                {
                    LogOutput = NonAdoMsg,
                    Outcome = UnitTestOutcome.Inconclusive
                }
            ];
    }

    internal static bool IsFromPipeLineBuild()
        => !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(AdoEnvVar));
}
