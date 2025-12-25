// ----------------------------------------------------------------------------------------
// <copyright file="TestConstants.cs" company="Microsoft">
//      Copyright (c) Microsoft. All rights reserved.
// </copyright>
// ----------------------------------------------------------------------------------------
namespace Microsoft.Internal.Windows.Tools.Signing.Razzle.Tests
{
    using Microsoft.Build.Signing;

    internal static class TestConstants
    {
        public const string BuildArchEnv = "_BuildArch";
        public const string BuildingInDattEnv = "BUILDINGINDATT";
        public const string FlightIdMappingEmptyFileName = @"FlightIdMappingEmpty.xml";
        public const string FlightIdMappingOneFileName = @"FlightIdMappingOne.xml";
        public const string FlightSign = "BUILD_SIGNED_WITH_PRS_FLIGHT_CERT";
        public const string NtTreeEnv = "_NTTREE";
        public const string OfficialBuildMachineEnv = "OFFICIAL_BUILD_MACHINE";
        public const string OsBuildToolsRootEnv = "OSBUILDTOOLSROOT";
        public const string PrsSignEnv = "_PRS_SIGN";
        public const string SdxRootEnv = "SDXROOT";
        public const string ObjectRootEnv = "OBJECT_ROOT";

        public const string ConfigPolicyName = "signing.policy.name"; //"flight"
        public const string ConfigPrsSimulationMinMilliseconds = "signing.prssimulation.minMiliseconds"; // "0"
        public const string ConfigPrsSimulationMaxMilliseconds = "signing.prssimulation.maxMiliseconds"; // "0"

        public const int MaxAttempts = 2;
        public const int MaxRetryWaitTime = 1;
        public const int MinRetryWaitTime = 1;

        public const string EsrpClientPerformanceTargetConfigKey = "00:02:00";

        public const string AuthJson = "Auth.json";
        public const string ConfigJson = "Config.json";
        public const string PolicyJson = "Policy.json";

        public const string SigningPolicyFlight = "Flight";
        public const string SigningPolicyPreproduction = "Preproduction";
        public const string SigningPolicyProduction = "Production";

        private const string TestCertificateThumbprint = "1234567890";

        public static CertificateInfo TestCertificateInfo()
        {
            var certificateInfo = new CertificateInfo
            {
                AlgorithmType = AlgorithmType.Sha2,
                Architecture = "any",
                Description = "Microsoft Corp (SHA2)",
                EkuType = "Cs",
                HashAlgorithm = HashAlgorithm.Sha256,
                TemplateName = "MSITTestCodeSigningSha2-CS",
            };
            EnhancedKeyUsage eku = new EnhancedKeyUsage("Cs")
            {
                Value = "1.3.6.1.5.5.7.3.3"
            };
            certificateInfo.Ekus.Add(eku);
            certificateInfo.FileAllowList.Add(new AllowListFile("MsMpEng.exe") { Description = "Part of the anti-malware file set.", Owner = "jaimew" });
            certificateInfo.FileAllowList.Add(new AllowListFile("NisSrv.exe") { Description = "Part of the anti-malware file set.", Owner = "jaimew" });
            certificateInfo.FileAllowList.Add(new AllowListFile("mpcmdrun.exe") { Description = "Part of the anti-malware file set.", Owner = "jaimew" });
            certificateInfo.FlightCertificateDetails = new FlightCertificateDetails
            {
                GenerateP7 = false,
                SignToolCommandArguments = "/a /dlib \"%RazzleToolPath %\\x86\\FssLib.dll\" /fd SHA256 /du \"http://microsoft.com/windows\" /d \"Microsoft Windows\""
            };
            certificateInfo.ReleaseCertificateDetails = new ReleaseCertificateDetails()
            {
                Root = "product"
            };
            certificateInfo.Subject = new CertificateSubject()
            {
                CommonName = "Microsoft Corporation",
                Country = "US",
                Location = "Redmond",
                Origin = "Microsoft Corporation",
                State = "Washington"
            };
            certificateInfo.TestCertificateDetails = new TestCertificateDetails()
            {
                GenerateP7 = true,
                P7co = "1.3.6.1.4.1.311.79.3",
                Thumbprint = "FC688C531D6A77ED9434A466333592137F333B10",
                UpdateMethod = UpdateMethod.Manual,
            };

            return certificateInfo;
        }

        public static CertificateInfo TestCertificateInfo2()
        {
            var certificateInfo = new CertificateInfo
            {
                AlgorithmType = AlgorithmType.Sha1,
                Architecture = "any",
                Description = "Microsoft Corp (SHA1)",
                EkuType = "Cs",
                HashAlgorithm = HashAlgorithm.Sha1,
                TemplateName = "MSITTestCodeSigningSha1-CS",
            };
            EnhancedKeyUsage eku = new EnhancedKeyUsage("Cs")
            {
                Value = "1.3.6.1.5.5.7.3.3"
            };
            certificateInfo.Ekus.Add(eku);
            certificateInfo.FlightCertificateDetails = new FlightCertificateDetails
            {
                GenerateP7 = false,
                SignToolCommandArguments = "/a /dlib \"%RazzleToolPath %\\x86\\FssLib.dll\" /fd SHA256 /du \"http://microsoft.com/windows\" /d \"Microsoft Windows\""
            };
            certificateInfo.ReleaseCertificateDetails = new ReleaseCertificateDetails()
            {
                Root = "product"
            };
            certificateInfo.Subject = new CertificateSubject()
            {
                CommonName = "Microsoft Corporation",
                Country = "US",
                Location = "Redmond",
                Origin = "Microsoft Corporation",
                State = "Washington"
            };
            certificateInfo.TestCertificateDetails = new TestCertificateDetails()
            {
                Thumbprint = "358A02630D2BDD30BB9A0FDAF3FE6A44DD69B382",
            };

            return certificateInfo;
        }

        public static CertificateInfo TestCertificateInfoArm()
        {
            var certificateInfo = new CertificateInfo
            {
                AlgorithmType = AlgorithmType.Sha1,
                Architecture = "arm",
                Description = "Microsoft Corp (SHA2 Arm)",
                EkuType = "Cs",
                HashAlgorithm = HashAlgorithm.Sha1,
                TemplateName = "MSITTestCodeSigningSha2ARM-CS",
            };
            certificateInfo.Ekus.Add(new EnhancedKeyUsage("Opc"));
            certificateInfo.FlightCertificateDetails = new FlightCertificateDetails
            {
                GenerateP7 = false,
                SignToolCommandArguments = "/a /dlib \"%RazzleToolPath %\\x86\\FssLib.dll\" /fd SHA256 /du \"http://microsoft.com/windows\" /d \"Microsoft Windows\""
            };
            certificateInfo.ReleaseCertificateDetails = new ReleaseCertificateDetails()
            {
                Root = "product"
            };
            certificateInfo.Subject = new CertificateSubject()
            {
                CommonName = "Microsoft Corporation",
                Country = "US",
                Location = "Redmond",
                Origin = "Microsoft Corporation",
                State = "Washington"
            };
            certificateInfo.TestCertificateDetails = new TestCertificateDetails()
            {
                Thumbprint = "8D8D67D619673E10EF39EEF0E990757BAEA40F14",
            };

            return certificateInfo;
        }

        public static Scenario GetTestScenario()
        {
            return new Scenario()
            {
                Name = "test",
                Algorithm = AlgorithmType.Sha2,
                Hash = HashType.File,
                EkuType = "eku",
            };
        }

        public static ScenarioHandle GetTestScenarioHandle()
        {
            return new ScenarioHandle(GetTestScenario());
        }
    }
}
