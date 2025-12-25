// <copyright file="WriteThumbprintsCommandTests.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Signer.Tests.Command;

using ES.Build.Signing.SignCertInstaller.Library.Types;
using Newtonsoft.Json;

[TestClass]
public sealed class WriteThumbprintsCommandTests : CommandTestBase
{
    /// <summary>
    /// Test the writethumbprints signer verb [Writes thumbprint for a combination of subject name and ekus]
    /// The mentioned folder is created part of response file given path and is deleted upon test completion
    /// </summary>
    [TestMethod]
    public void WriteThumbprint_Tests()
    {
        // Add test specific args
        string lastUpdateTokenDirectory = Path.Combine(TestContext!.TestRunDirectory, "WriteThumbprintTest", "tokens");
        string thumbprintsFolderPath = Path.Combine(TestContext!.TestRunDirectory, "WriteThumbprintTest", "thumbprints");

        CommandLineArgs.Add("LastUpdateTokenDirectory", lastUpdateTokenDirectory);
        CommandLineArgs.Add("ThumbprintsFolderPath", thumbprintsFolderPath);

        Directory.CreateDirectory(lastUpdateTokenDirectory);

        LastUpdateToken token = new()
        {
            Version = LastUpdateToken.CurrentVersion,
            InstallTime = DateTimeOffset.Now,
            SetName = "Test",
            SetType = CertificateSetType.Test,
            LastUpdateUri = "",
            StoreName = CertStoreNames.Test,
            StoreLocation = StoreLocation.CurrentUser,
            CertNameThumbprints = new Dictionary<string, string> { { "CsSha2", "Thumbprint" } }
        };

        string tokenContents = JsonConvert.SerializeObject(token);
        File.WriteAllText(Path.Combine(lastUpdateTokenDirectory, "TokenFile.token"), tokenContents);

        // Write the response file
        string responseFilePath = WriteCommandLineArgsToVarsFile();

        // Execute command
        int result = CommandLine.Execute(
        [
            "writethumbprints",
            $"@{responseFilePath}",
        ]);

        Assert.IsTrue(Directory.Exists(thumbprintsFolderPath), $"Does not exist {thumbprintsFolderPath}");
        string[] files = Directory.GetFiles(thumbprintsFolderPath, "*", SearchOption.TopDirectoryOnly);
        Assert.AreEqual(1, files.Length, "Unexpected count of thumbprint files in directory.");
        Assert.AreEqual("CsSha2-ES_Test-Thumbprint", Path.GetFileName(files.FirstOrDefault()));

        // Validate exit code
        Assert.IsTrue(result == 0, "An error occurred during WriteThumbprint_Tests command test execution");
    }
}