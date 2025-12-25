// <copyright file="InstallScenarioPasswordTests.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.SignCertInstaller.Tests;

using System.Reflection;
using ES.Build.Signing.SignCertInstaller.Library.Types;
using Microsoft.VisualStudio.TestTools.UnitTesting;

[TestClass()]
public class InstallScenarioPasswordTests
{
    /// <summary>
    /// Tests if the default password is returned when Type and Algorithm are not set.
    /// </summary>
    [TestMethod]
    public void TestDefaultPassword()
    {
        InstallScenarioPassword scenario = new();
        string password = InstallScenarioPassword.GetPassword(scenario);
        Assert.AreEqual("HODL", password);
    }

    /// <summary>
    /// Tests if the default password is returned when Type is 'Algorithm' but no Algorithm is specified.
    /// </summary>
    [TestMethod]
    public void TestAlgorithmTypeWithoutAlgorithm()
    {
        InstallScenarioPassword scenario = new() { Type = "Algorithm" };
        string password = InstallScenarioPassword.GetPassword(scenario);
        Assert.AreEqual("HODL", password);
    }

    /// <summary>
    /// Tests if the correct password is generated for a valid file path and Algorithm 'FileContent'.
    /// </summary>
    [TestMethod]
    [DeploymentItem("TestData\\3rdParty.certinfo")]
    public void TestFileAlgorithmWithValidFile()
    {
        string assemblyPath = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
        string fullPathToFile = Path.Combine(assemblyPath, "TestData", "3rdParty.certinfo");

        InstallScenarioPassword scenario = new()
        {
            Type = "Algorithm",
            Algorithm = "FileContent",
            FilePath = fullPathToFile
        };

        string password = InstallScenarioPassword.GetPassword(scenario);
        Assert.AreEqual("2e2287d6509283aa71d42a6c86220c953e84793dcbf599fa9cc4ba1fc84639f1", password, "Password does not match");
    }
}

