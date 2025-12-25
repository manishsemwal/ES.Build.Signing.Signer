// <copyright file="EsrpOperationFactoryTests.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Signer.Tests.Esrp;

using ES.Build.Signing.Data.DataModels;
using ES.Build.Signing.Library;
using MS.Ess.EsrpClient.Contracts.Sign.V1;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

[TestClass]
public class EsrpOperationFactoryTests
{
    private static Scenario CreateScenario(AlgorithmType alg = AlgorithmType.Sha2, HashType hash = HashType.File)
    {
        return new Scenario
        {
            Name = "TestScenario",
            EkuType = "TestEku",
            Algorithm = alg,
            Hash = hash
        };
    }

    private static CertificateInfo CreateCertificateInfo(bool withReleaseDetails = true)
    {
        return new CertificateInfo
        {
            AlgorithmType = AlgorithmType.Sha2,
            EkuType = "TestEku",
            ReleaseCertificateDetails = withReleaseDetails ? new ReleaseCertificateDetails { DisplayName = "TestName", Url = "aka.ms/test" } : null
        };
    }

    private static ScenarioHandle CreateScenarioHandle(Scenario scenario, EsrpOperationSet? opData = null)
    {
        return new ScenarioHandle
        {
            Scenario = scenario,
            PrsOperationData = opData ?? new()
        };
    }

    private static EsrpOperationData CreateOpData(
        string opCode,
        string? template = null,
        string? subject = null,
        List<Param>? parameters = null,
        bool timestamp = false)
    {
        return new EsrpOperationData
        {
            OperationCode = opCode,
            TimeStamp = timestamp,
            KeyCode = "TestKey",
            Template = template,
            Subject = subject,
            Parameters = parameters
        };
    }

    /// <summary>
    /// Helper method to compare two Operation objects for equality based on type, keycode, operation code, and parameters.
    /// </summary>
    public static void AssertEquivalentOperations(Operation op1, Operation op2)
    {
        Assert.IsFalse(op1 == null || op2 == null);

        // Compare derived type
        Assert.AreEqual(op1.GetType(), op2.GetType());

        if (op1 is DynamicSigningOperation operation)
        {
            Assert.AreEqual(operation.CertTemplateName, ((DynamicSigningOperation)op2).CertTemplateName);
            Assert.AreEqual(operation.CertSubjectName, ((DynamicSigningOperation)op2).CertSubjectName);
        }

        // Serialize for helpful debug message
        string op1String = JsonSerializer.Serialize(op1);
        string op2String = JsonSerializer.Serialize(op2);

        try
        {
            // Compare KeyCode and OperationCode
            Assert.AreEqual(op1.KeyCode, op2.KeyCode, true);
            Assert.AreEqual(op1.OperationCode, op2.OperationCode, true);

            // Compare parameters count
            Assert.AreEqual(op1.Parameters?.Count, op2.Parameters?.Count);

            // Compare parameter keys and values
            AssertDictionaryEquality(op1.Parameters, op2.Parameters);
        }
        catch (Exception e)
        {
            throw new AssertFailedException($"Assertion failed while comparing expected and actual {nameof(Operation)}s." +
                $"{Environment.NewLine}Expected: {op1String}" +
                $"{Environment.NewLine}Actual: {op2String}" +
                $"{Environment.NewLine}{e}", e);
        }
    }

    public static void AssertDictionaryEquality(Dictionary<string, string>? expected, Dictionary<string, string>? actual)
    {
        if (expected != null && actual != null)
        {
            foreach (var kvp in expected)
            {
                Assert.IsTrue(actual.TryGetValue(kvp.Key, out var value2));
                Assert.AreEqual(kvp.Value, value2, true);
            }
        }
        else
        {
            // Make sure one is not null while the other is not
            Assert.IsTrue(expected is null && actual is null);
        }
    }

    [TestMethod]
    public void CreateOperation_StaticSigningOperation_IsCreated_WhenTemplateIsNullOrEmpty()
    {
        var scenario = CreateScenario();
        var cert = CreateCertificateInfo();
        var opData = CreateOpData("signtoolsign", timestamp: true);
        var handle = CreateScenarioHandle(scenario);
        var op = EsrpOperationFactory.CreateOperation(handle, opData, cert);
        Assert.IsInstanceOfType(op, typeof(StaticSigningOperation));

        // Construct expected operation
        var expected = new StaticSigningOperation
        {
            OperationCode = "signtoolsign",
            KeyCode = "TestKey",
            Parameters = new(StringComparer.OrdinalIgnoreCase)
            {
                ["FileDigest"] = "/fd \"SHA256\"",
                ["OpusName"] = "TestName",
                ["OpusInfo"] = "aka.ms/test",
                ["PageHash"] = "/NPH",
                ["TimeStamp"] = "/tr \"http://rfc3161.gtm.corp.microsoft.com/TSS/HttpTspServer\" /td sha256"
            }
        };

        AssertEquivalentOperations(expected, op);
    }

    [TestMethod]
    public void CreateOperation_DynamicSigningOperation_IsCreated_WhenTemplateIsNotEmpty()
    {
        var scenario = CreateScenario();
        var cert = CreateCertificateInfo();
        var opData = CreateOpData("Authenticode_SignTool_FDSHA256", "TestTemplate", "TestSubject");
        var handle = CreateScenarioHandle(scenario);
        var op = EsrpOperationFactory.CreateOperation(handle, opData, cert);
        Assert.IsInstanceOfType(op, typeof(DynamicSigningOperation));

        var expected = new DynamicSigningOperation
        {
            CertTemplateName = "TestTemplate",
            CertSubjectName = "TestSubject",
            OperationCode = "Authenticode_SignTool_FDSHA256",
            KeyCode = "TestKey",
            Parameters = new(StringComparer.OrdinalIgnoreCase)
            {
                ["OpusName"] = "TestName",
                ["OpusInfo"] = "aka.ms/test",
            }
        };

        AssertEquivalentOperations(expected, op);
    }

    [TestMethod]
    public void CreateOperation_SignToolSignNoVerify_SetsSkipDigestChecks()
    {
        var scenario = CreateScenario();
        var cert = CreateCertificateInfo();
        var opData = CreateOpData("signtoolsignnoverify");
        var handle = CreateScenarioHandle(scenario);
        var op = EsrpOperationFactory.CreateOperation(handle, opData, cert);

        var expected = new StaticSigningOperation
        {
            OperationCode = "signtoolsignnoverify",
            KeyCode = "TestKey",
            Parameters = new(System.StringComparer.OrdinalIgnoreCase)
            {
                ["FileDigest"] = "/fd \"SHA256\"",
                ["OpusName"] = "TestName",
                ["OpusInfo"] = "aka.ms/test",
                ["PageHash"] = "/NPH",
                ["SkipDigestSignSourceFileHash"] = "true",
                ["SkipDigestSignDestinationFileHash"] = "true",
                ["SkipDigestSignTempFileCopy"] = "true"
            }
        };
        AssertEquivalentOperations(expected, op);
    }

    [TestMethod]
    public void CreateOperation_SignToolDigestSign_SetsFileDigest()
    {
        var scenario = CreateScenario(AlgorithmType.Sha384);
        var cert = CreateCertificateInfo();
        var opData = CreateOpData("signtooldigestsign");
        var handle = CreateScenarioHandle(scenario);
        var op = EsrpOperationFactory.CreateOperation(handle, opData, cert);

        var expected = new StaticSigningOperation
        {
            OperationCode = "signtooldigestsign",
            KeyCode = "TestKey",
            Parameters = new(StringComparer.OrdinalIgnoreCase)
            {
                ["FileDigest"] = "/fd \"SHA384\"",
                ["OpusName"] = "TestName",
                ["OpusInfo"] = "aka.ms/test",
                ["PageHash"] = "/NPH"
            }
        };
        AssertEquivalentOperations(expected, op);
    }

    [TestMethod]
    public void CreateOperation_SignToolPKCS7Sign_SucceedsWithP7EKU()
    {
        var scenario = CreateScenario();
        scenario.P7Info = new()
        {
            P7ce = P7ContentEmbedding.Embedded,
            P7Eku = "EKUValue"
        };

        var cert = CreateCertificateInfo();
        var opData = CreateOpData("signtoolpkcs7sign");
        var handle = CreateScenarioHandle(scenario);
        var op = EsrpOperationFactory.CreateOperation(handle, opData, cert);

        var expected = new StaticSigningOperation
        {
            OperationCode = "signtoolpkcs7sign",
            KeyCode = "TestKey",
            Parameters = new(StringComparer.OrdinalIgnoreCase)
            {
                ["FileDigest"] = "/fd \"SHA256\"",
                ["P7CE"] = "/p7ce Embedded",
                ["P7EKU"] = "EKUValue"
            }
        };

        AssertEquivalentOperations(expected, op);
    }

    [TestMethod]
    public void CreateOperation_SignToolSha256_SetsNoAlgOrHashType()
    {
        var scenario = CreateScenario();
        var cert = CreateCertificateInfo();
        var opData = CreateOpData("authenticode_signtool_fdsha256");
        var handle = CreateScenarioHandle(scenario);
        var op = EsrpOperationFactory.CreateOperation(handle, opData, cert);

        var expected = new StaticSigningOperation
        {
            OperationCode = "authenticode_signtool_fdsha256",
            KeyCode = "TestKey",
            Parameters = new(StringComparer.OrdinalIgnoreCase)
            {
                ["OpusName"] = "TestName",
                ["OpusInfo"] = "aka.ms/test",
            }
        };
        AssertEquivalentOperations(expected, op);
    }

    [TestMethod]
    public void CreateOperation_Custom()
    {
        string customOpName = "MyCustomOp";
        var scenario = CreateScenario();
        var cert = CreateCertificateInfo();
        var parameters = new List<Param> { new() { Key = "Custom", Value = "Parameter" } };
        var opData = CreateOpData(customOpName, parameters: parameters);
        var handle = CreateScenarioHandle(scenario);
        var op = EsrpOperationFactory.CreateOperation(handle, opData, cert);

        var expected = new StaticSigningOperation
        {
            OperationCode = customOpName,
            KeyCode = "TestKey",
            Parameters = new(StringComparer.OrdinalIgnoreCase)
            {
                ["Custom"] = "Parameter"
            }
        };

        AssertEquivalentOperations(expected, op);
    }

    [TestMethod]
    public void CreateOperation_SignToolPKCS7Sign_ThrowsIfNoP7EKU()
    {
        var scenario = CreateScenario();
        var cert = CreateCertificateInfo();
        var opData = CreateOpData("signtoolpkcs7sign", null, parameters: []);
        var handle = CreateScenarioHandle(scenario);
        Assert.ThrowsException<ArgumentNullException>(() => EsrpOperationFactory.CreateOperation(handle, opData, cert));
    }

    [TestMethod]
    public void CreateOperation_ThrowsOnNullArguments()
    {
        var scenario = CreateScenario();
        var cert = CreateCertificateInfo();
        var opData = CreateOpData("signtoolsign");
        var handle = CreateScenarioHandle(scenario);
        Assert.ThrowsException<ArgumentNullException>(() => EsrpOperationFactory.CreateOperation(null, opData, cert));
        Assert.ThrowsException<ArgumentNullException>(() => EsrpOperationFactory.CreateOperation(handle, null, cert));
        Assert.ThrowsException<ArgumentNullException>(() => EsrpOperationFactory.CreateOperation(handle, opData, null));
    }

    [TestMethod]
    public void CreateOperation_ThrowsIfReleaseCertificateDetailsMissing()
    {
        var scenario = CreateScenario();
        var cert = CreateCertificateInfo(false);
        var opData = CreateOpData("signtoolsign");
        var handle = CreateScenarioHandle(scenario);
        Assert.ThrowsException<ArgumentNullException>(() => EsrpOperationFactory.CreateOperation(handle, opData, cert));
    }

    [TestMethod]
    public void CreateOperations_ThrowsIfPrsOperationDataIsNull()
    {
        var scenario = CreateScenario();
        var cert = CreateCertificateInfo();
        var handle = CreateScenarioHandle(scenario, null);
        Assert.ThrowsException<ArgumentException>(() => EsrpOperationFactory.CreateOperations(handle, cert));
    }

    [TestMethod]
    public void CreateOperations_ReturnsAllOperations()
    {
        var scenario = CreateScenario();
        var cert = CreateCertificateInfo();
        var opData1 = CreateOpData("signtoolsign");
        var opData2 = CreateOpData("signtooldigestsign");
        var handle = CreateScenarioHandle(scenario, new EsrpOperationSet() { Operations = [opData1, opData2] });
        var ops = EsrpOperationFactory.CreateOperations(handle, cert);
        Assert.AreEqual(2, ops.Length);
        Assert.IsTrue(ops.Any(o => o.OperationCode == "signtoolsign"));
        Assert.IsTrue(ops.Any(o => o.OperationCode == "signtooldigestsign"));
    }
}
