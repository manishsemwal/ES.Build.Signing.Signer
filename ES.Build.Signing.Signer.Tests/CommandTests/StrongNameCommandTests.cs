// <copyright file="StrongNameCommandTests.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

// Ignore Spelling: snpolicycheck

namespace ES.Build.Signing.Signer.Tests.Command;

using System.Linq;
using System.Reflection;
using System.Text;

/// <summary>
/// Test to validate strong name signing
/// </summary>
[TestClass]
public sealed class StrongNameCommandTests : CommandTestBase
{
    /// <summary>
    /// Used to store the path to the strong name tests
    /// </summary>
    private static readonly string StrongNameTestsTempDir = Path.Combine(Environment.GetEnvironmentVariable("temp"), "StrongNameTestsTemp", Guid.NewGuid().ToString());

    /// <summary>
    /// Test to validate snpolicycheck outputs the correct SN commands to log
    /// </summary>
    [TestMethod]
    public void snpolicycheck_Tests()
    {
        string? publicKey = GetExecutingAssemblyPublicKey();
        Assert.IsFalse(string.IsNullOrWhiteSpace(publicKey), "unable to get public key of executing assembly");

        // Add test specific args
        CommandLineArgs.Add("pkt", publicKey);
        CommandLineArgs.Add("64", null);

        // Write the response file
        string? responseFilePath = WriteCommandLineArgsToVarsFile();

        // Execute command
        // Note: This command requires elevation which we cannot do so it will exit code 1 and log a few warnings which is expected.
        // We can still validate the commands and get test regression coverage however.
        int result = CommandLine.Execute(
        [
            "snpolicycheck",
            $"@{responseFilePath}",
        ]);

        // Command runs successfully on the build agent because it runs as admin.
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("AGENT_NAME")) is false)
        {
            Assert.AreEqual(0, result);
        }
        // Command will fail locally because it requires elevation and we validate the error.
        else
        {
            Assert.AreNotEqual(0, result);

            string[] errorQueryStrings =
            [
                "Failed to open registry key -- Administrator permissions are needed to use the selected options. Use an administrator command prompt to complete these tasks."
            ];

            foreach (string queryString in errorQueryStrings)
            {
                string foundMessage = LogErrorMessages.FirstOrDefault(
                    s => s?.ToUpperInvariant().Contains(queryString.ToUpperInvariant()) == true);
                Assert.IsNotNull(foundMessage, $"Unable to find match in log for command '{queryString}'");
            }
        }

        string snToolPath = Path.Combine(CommandLineArgs["TheWaysDir"], "external", "sn", "x86", "sn.exe");
        string sn64ToolPath = Path.Combine(CommandLineArgs["TheWaysDir"], "external", "sn", "x64", "sn.exe");

        string[] infoQueryStrings =
        [
            $"\"{snToolPath}\" -Vl",
            $"\"{sn64ToolPath}\" -Vl",
            $"\"{snToolPath}\" -Vr *,{publicKey}",
            $"\"{sn64ToolPath}\" -Vr *,{publicKey}"
        ];

        foreach (string queryString in infoQueryStrings)
        {
            string foundMessage = LogInfoMessages.FirstOrDefault(
                s => s?.ToUpperInvariant().Contains(queryString.ToUpperInvariant()) == true);
            Assert.IsNotNull(foundMessage, $"Unable to find match in log for command '{queryString}'");
        }
    }

    /// <summary>
    /// Strong Name unit test signing to cover parallel signing of multiple assemblies
    /// </summary>
    /// <param name="fileToSign1">The first assembly file name which will be used for signing.</param>
    /// <param name="fileToSign2">The second assembly file name which will be used for signing.</param>    
    /// <param name="expectedResult">Used to compare with actual result</param>
    /// <param name="signingType">The type of signing (TestSignOnly,FlightSignAlways), Takes priority over signingPolicyName</param>
    /// <param name="signingPolicyName">If no signingType is passed, this value is used(Test,Flight)</param>
    [TestMethod]
    [DataRow("ES.Build.Signing.Signer.Tests.dll", "ES.Build.Signing.Signer.Tests.dll", 0, "FlightSignAlways", "Flight")]
    [DataRow("ES.Build.Signing.Signer.Tests.dll", "ES.Build.Signing.Library.dll", 1027, "FlightSignAlways", "Flight")]
    public void StrongNameParallelSign_Test(string fileToSign1, string fileToSign2, int expectedResult, string signingType, string signingPolicyName)
    {
        string testDataPath = CreateTestDataPathForStrongNameTests();
        string fileListName = Path.Combine(testDataPath, "FilesToSign.lst");

        string assemblyPath1 = Path.Combine(testDataPath, fileToSign1);
        string assemblyPath2 = Path.Combine(testDataPath, fileToSign2);

        File.WriteAllText(fileListName, assemblyPath1 + Environment.NewLine + assemblyPath2);
        File.Copy(fileToSign1, assemblyPath1, true);
        File.Copy(fileToSign2, assemblyPath2, true);

        PrepareStrongNameTestData(fileListName, signingType, signingPolicyName);

        string responseFilePath = WriteCommandLineArgsToVarsFile();

        int actualResult = CommandLine.Execute(
        [
            "strongname",
            $"@{responseFilePath}",
        ]);
        Assert.AreEqual(expectedResult, actualResult, "An error occurred during StrongNameParallelSign_Test execution");
    }

    /// <summary>
    /// Strong Name unit test Method to cover the flow of already signed file
    /// </summary>
    /// <param name="fileToSign">The assembly file name which will be used for signing.</param>
    /// <param name="expectedResult">Used to compare with actual result</param>
    /// <param name="signingType">The type of signing (TestSignOnly,FlightSignAlways), Takes priority over signingPolicyName</param>
    /// <param name="signingPolicyName">If no signingType is passed, this value is used(Test,Flight)</param>
    [TestMethod]
    [DataRow("ES.Build.Signing.Signer.Tests.dll", 0, "FlightSignAlways", "Flight")]
    public void StrongNameReSign_Test(string fileToSign, int expectedResult, string signingType, string signingPolicyName)
    {
        string testDataPath = CreateTestDataPathForStrongNameTests();
        string fileListName = Path.Combine(testDataPath, "FilesToSign.lst");
        string assemblyPath = Path.Combine(testDataPath, fileToSign);
        File.WriteAllText(fileListName, assemblyPath);
        File.Copy(fileToSign, assemblyPath, true);

        PrepareStrongNameTestData(fileListName, signingType, signingPolicyName);

        string responseFilePath = WriteCommandLineArgsToVarsFile();

        int actualResult = CommandLine.Execute(
        [
            "strongname",
            $"@{responseFilePath}",
        ]);
        if (actualResult == 0)
        {
            int actualResult2 = CommandLine.Execute(
           [
            "strongname",
            $"@{responseFilePath}",
           ]);
            Assert.AreEqual(expectedResult, actualResult2, "An error occured during StrongNameReSign_Test second execution");
        }
        else
        {
            Assert.Fail("An error occured during StrongNameReSign_Test first execution");
        }
    }

    /// <summary>
    /// Test StrongName signer command with assemblies which are delay-signed and not.
    /// Attempts to sign with Flight and Test signingType.
    /// </summary>
    /// <param name="fileToSign">The assembly file name which will be used for signing.</param>
    /// <param name="expectedResult">Used to comparet with actual result</param>
    /// <param name="urtVersion">UrtVersion is obsolete but we still have the option in the command and need a test for the same.</param>
    /// <param name="signingType">The type of signing (TestSignOnly,FlightSignAlways), Takes priority over signingPolicyName</param>
    /// <param name="signingPolicyName">If no signingType is passed, this value is used(Test,Flight)</param>
    [TestMethod]
    [DataRow("ES.Build.Signing.Signer.Tests.dll", 0, null, "FlightSignAlways", "Flight")]
    [DataRow("ES.Build.Signing.Signer.Tests.dll", 0, null, "TestSignOnly", "Test")]
    [DataRow("ES.Build.Signing.Signer.Tests.dll", 0, "1.1", "FlightSignAlways", "Flight")]
    [DataRow("ES.Build.Signing.Signer.Tests.dll", 0, "4", "FlightSignAlways", "Flight")]
    [DataRow("ES.Build.Signing.Signer.Tests.dll", 0, "2.0", "FlightSignAlways", "Flight")]
    [DataRow("ES.Build.Signing.Library.dll", 1027, "1.1", "FlightSignAlways", "Flight")]
    [DataRow("ES.Build.Signing.Signer.Tests.dll", 1000, null, "FlightSignAlways", null)]
    [DataRow("ES.Build.Signing.Signer.Tests.dll", 0, null, "NoSigning", "NoSigning")]
    [DataRow("ES.Build.Signing.Signer.Tests.dll", 0, null, null, "NoSigning")]
    public void StrongNameSign_Test(string fileToSign, int expectedResult, string urtVersion, string signingType, string signingPolicyName)
    {
        string testDataPath = CreateTestDataPathForStrongNameTests();
        string fileListName = Path.Combine(testDataPath, "FilesToSign.lst");
        string assemblyPath = Path.Combine(testDataPath, fileToSign);
        File.WriteAllText(fileListName, assemblyPath);
        File.Copy(fileToSign, assemblyPath, true);

        PrepareStrongNameTestData(fileListName, signingType, signingPolicyName);

        string responseFilePath = WriteCommandLineArgsToVarsFile();

        int actualResult = CommandLine.Execute(
        [
            "strongname",
            $"/u={urtVersion}", // UrtVersion is obsolete but we still have the option in the command and need a test for the same.
            $"@{responseFilePath}",
        ]);
        Assert.AreEqual(expectedResult, actualResult, "An error occurred during StrongNameSign_Test execution");
        Assert.IsNotNull(LogInfoMessages.FirstOrDefault(m => m.Contains($"Signer.exe {nameof(StrongNameSignCommand)} will return exit code '{expectedResult}' for files '{assemblyPath}'")));
    }

    /// <summary>
    /// Gets the public key of the executing assembly
    /// </summary>
    /// <returns>The public key of the executing assembly or an empty string if the public key is not available</returns>
    private static string GetExecutingAssemblyPublicKey()
    {
        // Get the currently executing assembly
        Assembly currentAssembly = Assembly.GetExecutingAssembly();

        // Get the assembly name to access the public key token
        AssemblyName assemblyName = currentAssembly.GetName() ?? throw new InvalidOperationException("The assembly name is unexpectedly null.");

        // Get the public key token
        byte[] publicKeyToken = assemblyName.GetPublicKeyToken();

        // If the public key token is null, return an empty string
        if (publicKeyToken == null || publicKeyToken.Length == 0)
        {
            return string.Empty;
        }

        // Convert the public key token to a hex string
        StringBuilder sb = new();
        foreach (byte b in publicKeyToken)
        {
            sb.AppendFormat("{0:x2}", b);
        }

        return sb.ToString();
    }

    /// <summary>
    /// Creates a unique temporary directory path for storing test data related to strong name tests.
    /// </summary>
    /// <returns>A string representing the path to the newly created test data directory.</returns>
    private static string CreateTestDataPathForStrongNameTests()
    {
        string testDataPath = Path.Combine(StrongNameTestsTempDir, Guid.NewGuid().ToString());
        Directory.CreateDirectory(testDataPath);

        return testDataPath;
    }

    /// <summary>
    /// Prepares the test data for strong name signing by populating command line arguments
    /// with the necessary parameters for the signing process.
    /// </summary>
    /// <param name="fileListName">The name of the file list to be used in the signing process.</param>
    /// <param name="signingType">The type of signing that should be used, such as 'real' or 'test' signing.</param>
    /// <param name="signingPolicyName">The name of the signing policy to apply during the signing process.</param>
    private void PrepareStrongNameTestData(string fileListName, string signingType, string signingPolicyName)
    {
        CommandLineArgs["Files"] = fileListName;
        CommandLineArgs["SigningType"] = signingType;
        CommandLineArgs["Key"] = "windows";
        CommandLineArgs["InputFile"] = "true";
        CommandLineArgs["SigningPolicyName"] = signingPolicyName;
        CommandLineArgs["VersionsFilePath"] = Path.Combine("TestData", "TestVersions.xml");
        CommandLineArgs["KeyFileSearchPaths"] = "TestData";
        CommandLineArgs["WindowsAlternateKey"] = "StrongNameTest";
    }
}