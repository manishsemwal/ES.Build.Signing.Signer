// ----------------------------------------------------------------------------------------
// <copyright file="TestConstants.cs" company="Microsoft">
//      Copyright (c) Microsoft. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------
namespace Microsoft.Internal.Windows.Tools.Signing.Tests
{
    internal static class TestConstants
    {
        public const string BuildArchEnv = "_BuildArch";
        public const string BuildingInDattEnv = "BUILDINGINDATT";
        public const string FlightSign = "BUILD_SIGNED_WITH_PRS_FLIGHT_CERT";
        public const string NtTreeEnv = "_NTTREE";
        public const string OfficialBuildMachineEnv = "OFFICIAL_BUILD_MACHINE";
        public const string SdxRootEnv = "SDXROOT";

        public const string ConfigPolicyName = "signing.policy.name";
        public const string ConfigPrsSimulationMinMilliseconds = "signing.prssimulation.minMiliseconds";
        public const string ConfigPrsSimulationMaxMilliseconds = "signing.prssimulation.maxMiliseconds";

        public const string SigningPolicyTest = "Test";
        public const string SigningPolicyFlight = "Flight";
        public const string SigningPolicyPreproduction = "Preproduction";
        public const string SigningPolicyProduction = "Production";

    }
}
