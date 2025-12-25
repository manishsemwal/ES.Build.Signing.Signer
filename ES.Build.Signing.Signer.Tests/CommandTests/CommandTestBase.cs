// <copyright file="CommandTestBase.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Signer.Tests.Command;

using System.Collections.Generic;
using System.Text;

public class CommandTestBase : TestBase
{
    /// <summary>
    /// Gets or sets the tests command line args
    /// </summary>
    public Dictionary<string, string> CommandLineArgs { get; set; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Common test initialize for all test cases using this base class
    /// </summary>
    [TestInitialize()]
    public override void TestInitialize()
    {
        base.TestInitialize();

        ClearAndPopulateEnvVarRelatedCommandLineArgsForTest();
        CommandLineArgs.Add("SyntheticSource", "UnitTest");
        string testUrtRunCmdPath = Path.Combine("TestData", "PassParams.cmd");
        CommandLineArgs.Add("UrtRunPath", testUrtRunCmdPath);
        CommandLineArgs.Add("UrtRunPath64", testUrtRunCmdPath);
        CommandLineArgs.Add("EsrpDefaultConfig", "ESRPConfig");
        CommandLineArgs.Add("SigningPrssEsrpClientAuthJson", Path.Combine("ESRPConfig", "authcerts", "authdev.json"));
        CommandLineArgs.Add("ScanningEsrpClientAuthJson", Path.Combine("ESRPConfig", "authcerts", "authdev.json"));
        CommandLineArgs.Add("SigningPolicyFile", "Policy.esrpclient_dev_policy.xml");

        CommandLineArgs.Add("TheWaysDir", Environment.CurrentDirectory);
        string externalToolDirectory = Path.Combine(Environment.CurrentDirectory, "external");
        CommandLineArgs.Add("SignToolPath", Path.Combine(externalToolDirectory, GenericConstants.DesktopSigningToolsDir, "signtool.exe"));
        CommandLineArgs.Add("NuGetExePath", Path.Combine(externalToolDirectory, "nuget", "NuGet.exe"));
    }

    /// <summary>
    /// Writes the command line args to a vars file
    /// </summary>
    /// <returns>The file path</returns>
    public string WriteCommandLineArgsToVarsFile()
    {
        StringBuilder builder = new();
        foreach (KVP arg in CommandLineArgs)
        {
            if (arg.Value is null)
            {
                builder.AppendLine($"/{arg.Key}");
            }
            else
            {
                builder.AppendLine($"/{arg.Key}:{arg.Value}");
            }
        }

        string path = Path.Combine(TestContext!.TestRunDirectory, "CommandLineArgs.vars");
        File.WriteAllText(path, builder.ToString());
        VerifyFileExists(path);
        return path;
    }

    /// <summary>
    /// Populates environment variable related options to <see cref="CommandLineArgs"/> for test.
    /// </summary>
    protected void ClearAndPopulateEnvVarRelatedCommandLineArgsForTest()
    {
        CommandLineArgs.Clear();

        string sourceRoot = Path.Combine(TestContext!.TestRunDirectory, "src");
        CommandLineArgs.Add("BuildAlt", "buildalt");
        CommandLineArgs.Add("BuildArch", "amd64");
        CommandLineArgs.Add("BuildBranch", "RS_ES_SIGNING_TEST");
        CommandLineArgs.Add("BuildType", "fre");
        CommandLineArgs.Add("NTTree", Path.Combine(TestContext!.TestRunDirectory, "nttree"));
        CommandLineArgs.Add("NTTreeBak", Path.Combine(TestContext!.TestRunDirectory, "nttreebak"));
        CommandLineArgs.Add("ObjectRoot", Path.Combine(TestContext!.TestRunDirectory, "object_root"));
        CommandLineArgs.Add("OSBuildBranchConfig", Path.Combine(sourceRoot, "build", "config"));
        CommandLineArgs.Add("OSBuildToolsRoot", Path.Combine(TestContext!.TestRunDirectory, "tools"));
        CommandLineArgs.Add("RazzleDataPath", Path.Combine(sourceRoot, "data"));
        CommandLineArgs.Add("RazzleToolPath", Path.Combine(sourceRoot, "tools"));
        CommandLineArgs.Add("SourceRoot", sourceRoot);
        CommandLineArgs.Add("TempDirectory", Path.Combine(TestContext!.TestRunDirectory, "temp"));
    }
}