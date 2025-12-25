// <copyright file="ValidateThumbprintsCommandTests.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Signer.Tests.Command;

[TestClass]
public sealed class ValidateThumbprintsCommandTests : CommandTestBase
{
    /// <summary>
    /// validate thumbprints in temp folder with the ones in cert store
    /// Calling WriteThumpprint internally to create thumbprint which is needed for validate
    /// At the end of test method the folder gets deleted
    /// </summary>
    [TestMethod]
    public void ValidateThumbprint_Tests()
    {
        // Add test specific args
        string lastUpdateTokenDirectory = Path.Combine(TestContext!.TestDeploymentDir, "TestData", "SignCertInstallerTestTokens");
        CommandLineArgs.Add("LastUpdateTokenDirectory", lastUpdateTokenDirectory);

        // Write the response file
        string responseFilePath = WriteCommandLineArgsToVarsFile();

        // Write thumbprints
        int resultWrite = CommandLine.Execute(
        [
            "writethumbprints",
            $"@{responseFilePath}",
        ]);
        Assert.AreEqual(0, resultWrite, "An error occurred in writethumbprints logic of ValidateThumbprint_Tests command test execution");

        // Validate thumbprints
        int resultValidate = CommandLine.Execute(
        [
            "validatethumbprints",
            $"@{responseFilePath}",
        ]);
        Assert.AreEqual(0, resultValidate, "An error occurred during ValidateThumbprint_Tests command test execution");
    }
}