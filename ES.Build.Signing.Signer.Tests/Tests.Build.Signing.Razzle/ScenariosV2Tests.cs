// <copyright file="ScenariosV2Tests.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Signer.Scenarios.v2.Tests;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using ES.Build.Signing.Signer.Tests.Command;
using ES.Build.Signing.Signer.Tests.Esrp;
using MS.Ess.EsrpClient.Contracts.Common;
using MS.Ess.EsrpClient.Contracts.Sign.V1;

[TestClass]
public class ScenariosV2Tests : CommandTestBase
{
    private bool WriteThumbprintsDone;
    private static string? ThumbprintsFolder;

    /// <summary>
    /// Per test initialization.
    /// </summary>
    /// <param name="context"></param>
    [TestInitialize]
    public override void TestInitialize()
    {
        base.TestInitialize();

        // Write thumbprints so that cert rotation doesn't break tests.
        // Write thumbprints writes the last update token thumbprint data to a disk cache.
        // The last update token is the evidence written by SignCertInstaller after installing certs from staging key vault.
        // When tests run after this, they pick the cert corresponding to thumbprint as installed from key vault and not cert xml file.
        if (!WriteThumbprintsDone)
        {
            //TODO:We have to make Signcertinstaller.exe call to place token in the below path before this writethumbprints execution. Follow up in work item: #45765425(Toolbenders Board)
            //For now its working because it takes checked-in token file from test data, but issue will raise certs are rotated.
            CommandLineArgs["LastUpdateTokenDirectory"] = @"TestData\SignCertInstallerTestTokens";

            string responseFilePath = WriteCommandLineArgsToVarsFile();

            int result = CommandLine.Execute(
            [
                "writethumbprints", $"@{responseFilePath}",
            ]);



            Assert.IsTrue(result == 0, "Write thumbprints failed. Further tests may fail due to cert thumbprint mismatch.");
            WriteThumbprintsDone = true;
            ThumbprintsFolder = Variables.ThumbprintsFolderPath;
        }
    }

    private static AutoMock DefaultAutoMock()
    {
        AutoMock mock = AutoMock.GetLoose();
        mock.Mock<IRelativePathProvider>().
               Setup(x => x.RelativePath(It.IsAny<string>(), It.IsAny<bool>())).
               Returns(delegate (string y, bool z)
               {
                   return y;
               });
        return mock;
    }

    [TestMethod]
    [DataRow(SigningType.ReleaseSignAlways, "Production")]  // Resolves to production configuration
    [DataRow(SigningType.FlightSignAlways, null)]           // Resolves to flight configuration
    public void ScenariosV2OperationsMatchOld(SigningType signingType, string? policyName = null)
    {
        using AutoMock mock = DefaultAutoMock();
        var mockedProvider = mock.Create<IRelativePathProvider>();
        SignInfoFactory signInfoFactory = new(mockedProvider);

        Variables.SigningPolicyName = policyName ?? PrsIdProvider.PolicyName(signingType);
        Variables.UseScenarioFileSignPolicies = false;

        // TODO: For now, we are using the following policy as a default. A later update will allow
        // us to use a template configuration engine to override values 
        Variables.SigningPolicyFile = "Policy.windows_signing_policy.xml";

        ScenarioProvider scenarioProvider = new();
        ScenarioHandleFactory scenarioFactory = new(scenarioProvider, new CertificateInfoProvider(new EkuValueProvider()));

        // All possible inputs
        string[] roots = ["product", "standard", null];
        string[] archs = ["any", "arm", null];

        // Get all possible operations using legacy config
        Dictionary<ScenarioDescription, SubmissionRequest> submissions = [];
        foreach (Scenario scenario in scenarioProvider.GetScenarios())
        {
            SignInfo signInfo = signInfoFactory.CreateSignInfo(
                @"windows.dll",
                "13265565",
                "AuthenticodeSign",
                scenario.Name,
                signingType);

            foreach (string root in roots)
            {
                foreach (string arch in archs)
                {
                    ScenarioDescription? currentScenarioDescription = new(scenario.Name)
                    {
                        CertificateRoot = root,
                        Architecture = arch,
                    };

                    try
                    {
                        ScenarioHandle legacyHandle = scenarioFactory.Create(currentScenarioDescription);
                        EsrpSigner.GenerateEsrpDataFile(legacyHandle, [signInfo], out SubmissionRequest oldRequest, []);
                        ArgumentNullException.ThrowIfNull(oldRequest);
                        submissions.Add(currentScenarioDescription, oldRequest);
                    }
                    // TODO: find out if we are using any cops file overrides
                    catch (FileNotFoundException e) when (e.Message.Contains("Unable to locate ESRP COPS file", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }
                }
            }
        }

        // Create scenario provider using new config format
        Variables.UseScenarioFileSignPolicies = true;
        StringBuilder sb = new();
        string prevScenario = "";
        foreach (var oldSubmissionPair in submissions)
        {
            SignInfo signInfo = signInfoFactory.CreateSignInfo(
                @"windows.dll",
                "13265565",
                "AuthenticodeSign",
                oldSubmissionPair.Key.ScenarioName,
                signingType);

            try
            {
                ScenarioHandle newHandle = scenarioFactory.Create(oldSubmissionPair.Key);
                EsrpSigner.GenerateEsrpDataFile(newHandle, [signInfo], out SubmissionRequest newSubmission, [], useLegacy: false);
                Assert.IsNotNull(newSubmission);
                AssertEquivalentSubmissions(oldSubmissionPair.Value, newSubmission);
            }
            catch (Exception e)
            {
                if (oldSubmissionPair.Key.ScenarioName != prevScenario)
                {
                    //throw new AssertFailedException
                    sb.AppendLine($"Failed to create equivalent operation using operation builder for: " +
                        $"{oldSubmissionPair.Key.ScenarioName}," +
                        $"{oldSubmissionPair.Key.CertificateRoot}," +
                        $"{oldSubmissionPair.Key.Architecture}," +
                        $"{Environment.NewLine}{e}");
                }
            }
            prevScenario = oldSubmissionPair.Key.ScenarioName;
        }

        if (sb.Length > 0)
        {
            throw new AssertFailedException(sb.ToString());
        }
    }

    public static void AssertEquivalentSubmissions(SubmissionRequest expected, SubmissionRequest actual)
    {
        Assert.AreEqual(expected.GetType(), actual.GetType());
        Assert.AreEqual(expected.Version, actual.Version);
        Assert.AreEqual(expected.GroupId, actual.GroupId);
        Assert.AreEqual(expected.CorrelationVector, actual.CorrelationVector);
        Assert.AreEqual(expected.DriEmail, actual.DriEmail);
        EsrpOperationFactoryTests.AssertDictionaryEquality(expected.ContextData, actual.ContextData);

        Operation[] oldOperations;
        Operation[] newOperations;
        string oldSubText = "";
        string newSubText = "";

        try
        {
            switch (expected)
            {
                case DynamicSigningData:
                    oldSubText = JsonSerializer.Serialize((DynamicSigningData)expected);
                    newSubText = JsonSerializer.Serialize((DynamicSigningData)actual);
                    oldOperations = ((DynamicSigningData)expected).SignBatches.Select(sb => sb.SigningInfo.Operations).Aggregate((op1, op2) => [.. op1.Concat(op2)]);
                    newOperations = ((DynamicSigningData)actual).SignBatches.Select(sb => sb.SigningInfo.Operations).Aggregate((op1, op2) => [.. op1.Concat(op2)]);
                    break;
                case StaticSigningData:
                    oldSubText = JsonSerializer.Serialize((StaticSigningData)expected);
                    newSubText = JsonSerializer.Serialize((StaticSigningData)actual);
                    oldOperations = ((StaticSigningData)expected).SignBatches.Select(sb => sb.SigningInfo.Operations).Aggregate((op1, op2) => [.. op1.Concat(op2)]);
                    newOperations = ((StaticSigningData)actual).SignBatches.Select(sb => sb.SigningInfo.Operations).Aggregate((op1, op2) => [.. op1.Concat(op2)]);
                    break;
                default:
                    throw new AssertFailedException($"Unsupported {nameof(SubmissionRequest)} implementation detected: '{expected.GetType()}'");
            }

            Assert.AreEqual(oldOperations.Length, newOperations.Length);

            for (int i = 0; i < oldOperations.Length; i++)
            {
                EsrpOperationFactoryTests.AssertEquivalentOperations(
                    oldOperations[i],
                    newOperations[i]);
            }
        }
        catch (Exception e)
        {
            throw new AssertFailedException($"Assertion failed while comparing expected and actual {nameof(SubmissionRequest)}s." +
                $"{Environment.NewLine}Expected: {oldSubText}" +
                $"{Environment.NewLine}Actual: {newSubText}" + Environment.NewLine +
                $"{Environment.NewLine}{e}", e);
        }
    }
}
