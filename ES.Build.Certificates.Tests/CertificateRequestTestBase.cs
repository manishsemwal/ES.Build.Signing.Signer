// <copyright file="CertificateRequestTestBase.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Certificates.Tests;

using System.Reflection;
using ES.Build.Signing.Signer.Tests;
public class CertificateRequestTestBase : TestBase
{
    internal const string CustomTemplateCertInfo = "CustomTemplate";
    internal const string CustomTemplateName = "CustomTemplateForTesting";
    internal const string DataDirName = "TestData";
    internal const string EccCertInfo = "DrtmEcc";
    internal const string NonMspkiCertInfo = "WpOemSha2";
    internal const string LegacyRequestExt = ".req";
    internal const string LegacyRequestFolderName = "LegacyCertRequests";
    internal const string TestCertificateComment = "343GuiltySpark";
    internal const string TestCertInfoFolder = "TestCertificateInfos";
    internal const string UnitTestRootName = "CN=UnitTestRootCA";
    internal const string CertEnrollReqStore = "REQUEST";

    internal const int ExpectedKeySize = 2048;
    internal const int MinimumRequestAttributesCount = 3;
    internal const int MinimumExtensionCount = 5;

    internal string AssemblyPath;
    internal string OldRequestFolderPath;
    internal string RequestFolder;
    internal string TestDataPath;

    internal static CertificateInfoProvider TestCertInfoProvider;

    // Enforcing the number of certificates to be requested.
    internal virtual int RequestableCertificatesCount { get; } = 67;

    /// <summary>
    /// Per test initialization.
    /// </summary>
    /// <param name="context"></param>
    [TestInitialize]
    public override void TestInitialize()
    {
        AssemblyPath = Path.Combine(Path.GetDirectoryName(path: Assembly.GetExecutingAssembly().Location));
        TestDataPath = Path.Combine(AssemblyPath, DataDirName) ?? throw new FileNotFoundException("Assembly path not resolved");
        OldRequestFolderPath = Path.Combine(TestDataPath, LegacyRequestFolderName);
        RequestFolder = Path.Combine(TestContext!.TestRunDirectory, Path.GetRandomFileName());

        // Initialize the certificate info provider with test-test certificate info folder.
        EkuValueProvider ekuValueProvider = new(ResourceConstants.EkuValuesFilePath);
        TestCertInfoProvider = new(ekuValueProvider, Path.Combine(TestDataPath, TestCertInfoFolder));

        DirectoriesToDelete.Add(RequestFolder);
    }
}
