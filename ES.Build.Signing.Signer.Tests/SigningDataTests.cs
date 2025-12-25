// <copyright file="SigningDataTests.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Signer.Tests.Data;

using ES.Build.Signing.Data;
using ES.Build.Signing.Data.DataModels;
using ES.Build.Signing.SignCertInstaller.Library.Types;

/// <summary>
/// SigningData tests
/// </summary>
[TestClass]
public sealed class SigningDataTests : TestBase
{
    /// <summary>
    /// Validates all SigningData resources exist and are not empty
    /// </summary>
    [TestMethod]
    public void ValidateAllManifestResources()
    {
        string[] manifestResourceNames = ResourceHelper.GetManifestResourceNames();
        Assert.IsNotNull(manifestResourceNames, "manifestResourceNames is null");
        Assert.IsTrue(manifestResourceNames.Length != 0, "manifestResourceNames is empty");

        foreach (string manifestResourceName in manifestResourceNames)
        {
            string? fileContents = ResourceHelper.ReadAllText(manifestResourceName);
            Assert.IsFalse(
                string.IsNullOrWhiteSpace(fileContents),
                $"DataIsNullOrEmpty for manifestResourceName {manifestResourceName}");
        }
    }

    /// <summary>
    /// Verifies we can read Scenarios.3rdParty.xml data from embedded resource with slash separators in the source name path
    /// </summary>
    [TestMethod]
    public void Validate3rdPartyScenarioSlashResourcePath()
    {
        const string resourcePath = @"Scenarios\CertificateInfo\3rdParty.xml";
        string? fileContents = ResourceHelper.ReadAllText(resourcePath);

        Assert.IsFalse(string.IsNullOrWhiteSpace(fileContents), $"DataIsNullOrEmpty for manifestResourceName {resourcePath}");
        Assert.IsTrue(fileContents.Contains("<EkuType>3rdParty</EkuType>"), "Unable to find expected EkuType");
    }

    /// <summary>
    /// Verifies we can read Scenarios.3rdParty.xml data from embedded resource with dot separators in the resource name path.
    /// Dot path separators are the way the Resource Manifest reader expects by default
    /// </summary>
    [TestMethod]
    public void Validate3rdPartyScenarioDotResourceFormat()
    {
        const string resourcePath = "Scenarios.CertificateInfo.3rdParty.xml";
        string? fileContents = ResourceHelper.ReadAllText(resourcePath);

        Assert.IsFalse(string.IsNullOrWhiteSpace(fileContents), $"DataIsNullOrEmpty for manifestResourceName {resourcePath}");
        Assert.IsTrue(fileContents.Contains("<EkuType>3rdParty</EkuType>"), "Unable to find expected EkuType");
    }

    /// <summary>
    /// Verifies of deserialization of [AuthCert]
    /// </summary>
    [TestMethod]
    public void ValidateAuthenticationCert()
    {
        string path = Path.Combine(TestContext.DeploymentDirectory, "ESRPConfig", "authcerts", "auth_7d86f455.json");
        VerifyFileExists(path);
        string json = File.ReadAllText(path);
        Assert.IsFalse(string.IsNullOrWhiteSpace(json), $"DataIsNullOrEmpty for json");

        var authCert = AuthenticiationCert.Deserialize(json);
        Assert.IsNotNull(authCert, "json cannot be deserialized");

        Assert.AreEqual(authCert.AuthenticationType, "AAD_CERT");
        Assert.AreEqual(authCert.ClientId, "7d86f455-51de-4fe1-bb5d-dafbb27f9cdc");
        Assert.AreEqual(authCert.Version, "1.0.0");
        Assert.AreEqual(authCert.AuthCert?.SubjectName, "7d86f455-51de-4fe1-bb5d-dafbb27f9cdc.microsoft.com");
        Assert.AreEqual(authCert.AuthCert?.StoreLocation, "CurrentUser");
        Assert.AreEqual(authCert.AuthCert?.StoreName, "My");
        Assert.AreEqual(authCert.AuthCert?.SendX5c, true);
        Assert.AreEqual(authCert.RequestSigningCert?.SubjectName, "7d86f455-51de-4fe1-bb5d-dafbb27f9cdc");
        Assert.AreEqual(authCert.RequestSigningCert?.StoreLocation, "CurrentUser");
        Assert.AreEqual(authCert.RequestSigningCert?.StoreName, "My");
    }

    /// <summary>
    /// Verifies of deserialization of [CertificateInfo]
    /// </summary>
    [TestMethod]
    public void Validate3rdPartyCertificateInfo()
    {
        const string resourcePath = "Scenarios.CertificateInfo.3rdParty.xml";
        CertificateInfo certificateInfo = CertificateInfo.Deserialize(resourcePath);
        Assert.IsNotNull(certificateInfo);

        Assert.AreEqual(certificateInfo.AlgorithmType, AlgorithmType.Sha2);
        Assert.AreEqual(certificateInfo.Architecture, "any");
        Assert.AreEqual(certificateInfo.Description, "Microsoft Corp (SHA2)");
        Assert.AreEqual(certificateInfo.EkuType, "3rdParty");
        Assert.AreEqual(certificateInfo.HashAlgorithm, HashAlgorithm.Sha256);
        Assert.AreEqual(certificateInfo.TemplateName, "MSITTestCodeSigningSha2-CS");

        Assert.IsNotNull(certificateInfo.Ekus.FirstOrDefault(e => e.Type.EqualsIgnoreCase("cs")));
        Assert.IsNotNull(certificateInfo.Ekus.FirstOrDefault(e => e.Type.EqualsIgnoreCase("Arm")));

        Assert.AreEqual(certificateInfo.Subject.CommonName, "Microsoft Corporation");
        Assert.AreEqual(certificateInfo.Subject.CountryOrRegion, "US");
        Assert.AreEqual(certificateInfo.Subject.Location, "Redmond");
        Assert.AreEqual(certificateInfo.Subject.Origin, "Microsoft Corporation");
        Assert.AreEqual(certificateInfo.Subject.State, "Washington");

        Assert.IsNull(certificateInfo.TestCertificateDetails);
        Assert.AreEqual("CN=Microsoft Corporation, O=Microsoft Corporation, L=Redmond, S=Washington, C=US", certificateInfo.Subject.ToString());
    }

    /// <summary>
    /// Verifies of deserialization of [CertificateInfo]
    /// </summary>
    [TestMethod]
    public void ValidateWpOemSha2CertificateInfo()
    {
        const string resourcePath = "Scenarios.CertificateInfo.WpOemSha2.xml";
        CertificateInfo certificateInfo = CertificateInfo.Deserialize(resourcePath);
        Assert.IsNotNull(certificateInfo);

        Assert.AreEqual(certificateInfo.AlgorithmType, AlgorithmType.Sha2);
        Assert.AreEqual(certificateInfo.Architecture, "any");
        Assert.AreEqual(certificateInfo.Description, "Windows Phone WSCV OEM");
        Assert.AreEqual(certificateInfo.EkuType, "wp_oem");
        Assert.AreEqual(certificateInfo.HashAlgorithm, HashAlgorithm.Sha256);
        Assert.AreEqual(certificateInfo.TemplateName, string.Empty);

        Assert.IsNotNull(certificateInfo.Ekus.FirstOrDefault(e => e.Type.EqualsIgnoreCase("cs")));
        Assert.IsNotNull(certificateInfo.Ekus.FirstOrDefault(e => e.Type.EqualsIgnoreCase("WPOEM")));

        Assert.AreEqual(certificateInfo.Subject.CommonName, "Windows OEM Test Cert 2017 (TEST ONLY)");
        Assert.AreEqual(certificateInfo.Subject.CountryOrRegion, "US");
        Assert.AreEqual(certificateInfo.Subject.Location, "Redmond");
        Assert.AreEqual(certificateInfo.Subject.OrganizationalUnit, "Windows");
        Assert.AreEqual(certificateInfo.Subject.Origin, "Microsoft Partner");
        Assert.AreEqual(certificateInfo.Subject.State, "Washington");

        Assert.IsNotNull(certificateInfo.TestCertificateDetails);
        Assert.AreEqual(UpdateMethod.Manual, certificateInfo.TestCertificateDetails.UpdateMethod);
        Assert.AreEqual("CN=Windows OEM Test Cert 2017 (TEST ONLY), O=Microsoft Partner, OU=Windows, L=Redmond, S=Washington, C=US", certificateInfo.Subject.ToString());
    }

    /// <summary>
    /// Verifies of deserialization of [ArrayOfEnhancedKeyUsage]
    /// </summary>
    [TestMethod]
    public void ValidateEnhancedKeyUsage()
    {
        string? xml = ResourceHelper.ReadAllText(@"Scenarios.EkuValues.xml");
        Assert.IsFalse(string.IsNullOrWhiteSpace(xml), $"DataIsNullOrEmpty for xml");

        var arrayOfEnhancedKeyUsage = ArrayOfEnhancedKeyUsage.Deserialize(xml);
        Assert.IsNotNull(arrayOfEnhancedKeyUsage, "ArrayOfEnhancedKeyUsage is null");

        var enhancedKeyUsageCollection = arrayOfEnhancedKeyUsage.EnhancedKeyUsageCollection;
        Assert.IsNotNull(enhancedKeyUsageCollection, "EnhancedKeyUsageCollection is null");

        var enhancedKeyUsage = enhancedKeyUsageCollection.FirstOrDefault();
        Assert.IsNotNull(enhancedKeyUsage, "enhancedKeyUsage first element is null");

        Assert.AreEqual(enhancedKeyUsage.Type, "Cs");
        Assert.AreEqual(enhancedKeyUsage.Value, "1.3.6.1.5.5.7.3.3");
    }

    /// <summary>
    /// Verifies of deserialization of [ArrayOfScenario]
    /// </summary>
    [TestMethod]
    public void ValidateArrayOfScenario()
    {
        string? expectedXml = ResourceHelper.ReadAllText(@"Scenarios\Scenarios.xml");
        Assert.IsFalse(string.IsNullOrWhiteSpace(expectedXml), $"DataIsNullOrEmpty for xml");
        var expectedArrayOfScenario = ArrayOfScenario.Deserialize(expectedXml);
        ArrayOfScenarioVerification(expectedArrayOfScenario);
    }

    [TestMethod]
    [DeploymentItem("TestData\\Scenarios_legacy.xml")]
    public void ValidateLegacyArrayOfScenario()
    {
        // Read the legacy format
        string xmlPath = Path.Combine(TestContext!.TestDeploymentDir, "TestData", "Scenarios_legacy.xml");
        VerifyFileExists(xmlPath);
        string expectedXml = File.ReadAllText(xmlPath);
        Assert.IsFalse(string.IsNullOrWhiteSpace(expectedXml));
        var expectedArrayOfScenario = ArrayOfScenario.Deserialize(expectedXml);
        ArrayOfScenarioVerification(expectedArrayOfScenario);

        // Save the legacy format into the new format
        ArrayOfScenario expected = ArrayOfScenario.Deserialize(expectedXml);
        string expectedXmlPath = Path.Combine(TestContext.TestRunDirectory, "ScenariosExpected.xml");
        File.WriteAllText(expectedXmlPath, expectedXml);
        string actualXml = expected.Serialize();

        // Read the new format with the same model without XElement workarounds and validate the data is the same
        string actualXmlPath = Path.Combine(TestContext.TestRunDirectory, "ScenariosActual.xml");
        File.WriteAllText(actualXmlPath, actualXml);
        ArrayOfScenario actual = ArrayOfScenario.Deserialize(actualXml);
        ArrayOfScenarioVerification(actual);
    }

    /// <summary>
    /// Verifies of deserialization of [ArrayOfScenarioFilter]
    /// This is the legacy format before modernization, make sure they are backwards compatible
    /// </summary>
    [TestMethod]
    [DeploymentItem("TestData\\xbox_on_rs_es_sign_ScenarioFilters.xml")]
    [DeploymentItem("TestData\\xbox_on_rs_es_sign_ScenarioFilters_formatted.xml")]
    public void ValidateLegacyArrayOfScenarioFilter()
    {
        string originalXmlPath = Path.Combine(TestContext!.TestDeploymentDir, "TestData", "xbox_on_rs_es_sign_ScenarioFilters.xml");
        VerifyFileExists(originalXmlPath);

        ArrayOfScenarioFilter arrayOfScenarioFilter = ArrayOfScenarioFilter.Deserialize(originalXmlPath);
        Assert.IsNotNull(arrayOfScenarioFilter, "arrayOfScenarioFilter is null");

        ScenarioFilter[] scenarioFilterCollection = arrayOfScenarioFilter.ScenarioFilters;
        Assert.IsNotNull(scenarioFilterCollection, "scenarioFilterCollection is null");

        string formattedXmlPath = Path.Combine(TestContext!.TestDeploymentDir, "TestData", "xbox_on_rs_es_sign_ScenarioFilters_formatted.xml");
        VerifyFileExists(originalXmlPath);
        string expectedXml = File.ReadAllText(formattedXmlPath);
        Assert.IsFalse(string.IsNullOrWhiteSpace(expectedXml));
        string actualXml = arrayOfScenarioFilter.Serialize();

        bool result = CompareFileCharacters(expectedXml, actualXml);
        if (!result)
        {
            Assert.IsTrue(result, $"File compare failed between {formattedXmlPath} and deserialized {nameof(arrayOfScenarioFilter)}," +
                $"{Environment.NewLine}Expected: {expectedXml}" +
                $"{Environment.NewLine}Actual: {actualXml}");
        }
    }

    /// <summary>
    /// Verifies of deserialization of [ArrayOfScenarioFilter]
    /// </summary>
    [TestMethod]
    public void ValidateArrayOfScenarioFilter()
    {
        var arrayOfScenarioFilter = ArrayOfScenarioFilter.Deserialize(@"Scenarios\xbox_on_rs_es_sign_ScenarioFilters.xml");
        Assert.IsNotNull(arrayOfScenarioFilter, "arrayOfScenarioFilter is null");

        var scenarioFilterCollection = arrayOfScenarioFilter.ScenarioFilters;
        Assert.IsNotNull(scenarioFilterCollection, "scenarioFilterCollection is null");
    }

    [TestMethod]
    [DeploymentItem("TestData\\TestScenarioFilters.xml")]
    public void ValidateArrayOfScenarioFilterTestScenarios()
    {
        string testDataPath = Path.Combine(TestContext!.TestDeploymentDir, "TestData", "TestScenarioFilters.xml");
        VerifyFileExists(testDataPath);

        ArrayOfScenarioFilter? arrayOfScenarioFilter = ArrayOfScenarioFilter.Deserialize(testDataPath);
        Assert.IsNotNull(arrayOfScenarioFilter);

        var firstScenarioFilter = arrayOfScenarioFilter.ScenarioFilters?.FirstOrDefault();
        Assert.IsNotNull(firstScenarioFilter);
        Assert.IsFalse(firstScenarioFilter.Branches.IsNullOrEmpty());
        Assert.IsTrue(firstScenarioFilter.Branches.ContainsIgnoreCase("foo"));
        Assert.AreEqual(firstScenarioFilter?.Scenarios?.FirstOrDefault()?.Name, "TestScenario");
    }

    /// <summary>
    /// Verifies of deserialization of [Config]
    /// </summary>
    [TestMethod]
    public void ValidateConfig()
    {
        string path = Path.Combine(TestContext.DeploymentDirectory, "ESRPConfig", "Config.json");
        VerifyFileExists(path);
        string json = File.ReadAllText(path);
        Assert.IsFalse(string.IsNullOrWhiteSpace(json), $"DataIsNullOrEmpty for json");

        var config = Config.Deserialize(json);
        Assert.IsNotNull(config, "json cannot be deserialized");

        Assert.AreEqual(config.AppDataFolder, "%TEMP%");
        Assert.AreEqual(config.CertificateCacheFolder, "%OSBuildToolsRoot%\\esrpclient_certcache");
        Assert.AreEqual(config.EsrpApiBaseUri, "https://api.esrp.microsoft.com/api/v2/");
    }

    /// <summary>
    /// Verifies of deserialization of [Cops]
    /// </summary>
    [TestMethod]
    public void ValidateCops()
    {
        string? copsJson = ResourceHelper.ReadAllText(@"ESRPConfig\cops\742424242.json");
        Assert.IsFalse(string.IsNullOrWhiteSpace(copsJson), $"DataIsNullOrEmpty for copsJson");

        var copsCollection = Cops.Deserialize(copsJson);
        Assert.IsNotNull(copsCollection, "cops cannot be deserialized");

        var cops = copsCollection.FirstOrDefault();
        Assert.IsNotNull(cops);

        Assert.AreEqual(cops.KeyCode, "CP-230072");
        Assert.AreEqual(cops.OperationCode, "SigntoolSign");
        Assert.AreEqual(cops.Parameters?.OpusInfo, "http://www.microsoft.com");
        Assert.AreEqual(cops.Parameters?.OpusName, "Microsoft");
        Assert.AreEqual(cops.Parameters?.PageHash, "/PH");
    }

    /// <summary>
    /// Verifies of deserialization of [KeyVault]
    /// </summary>
    [TestMethod]
    public void ValidateESRPPolicy()
    {
        string path = Path.Combine(TestContext.DeploymentDirectory, "ESRPConfig", "Policy.json");
        VerifyFileExists(path);
        string json = File.ReadAllText(path);
        Assert.IsFalse(string.IsNullOrWhiteSpace(json), $"DataIsNullOrEmpty for json");

        var policy = ESRPPolicy.Deserialize(json);
        Assert.IsNotNull(policy, "policy cannot be deserialized");

        Assert.AreEqual(policy.Audience, "Internal Broad");
        Assert.AreEqual(policy.ContentType, "Apps");
        Assert.AreEqual(policy.ContentOrigin, "1st Party");
        Assert.AreEqual(policy.Intent, "ProdRelease");
        Assert.AreEqual(policy.Version, "1.0.0");
    }

    /// <summary>
    /// Verifies of deserialization of [KeyVault]
    /// </summary>
    /// TODO: Enable when SCI and Signing.Data is merged to read Install Scenarios. Currently out of sync.
    // [TestMethod]
    public void ValidateKeyVault()
    {
        string? json = ResourceHelper.ReadAllText(@"Keyvaults\WindowsEsFlight-IM-PME-Official.json");
        Assert.IsFalse(string.IsNullOrWhiteSpace(json), $"DataIsNullOrEmpty for json");

        var keyvault = KeyVault.Deserialize(json);
        Assert.IsNotNull(keyvault, "keyvault cannot be deserialized");

        Assert.AreEqual(keyvault.AreaPath, @"OS\Core\ES\BLD-Build\IDEAS\Signing");
        Assert.AreEqual(keyvault.IncidentTeam, "Windows Build Signing");
        Assert.AreEqual(keyvault.Owner, "ft_signing_hot");
        Assert.AreEqual(keyvault.Version, "1.0.1");

        var installScenario = keyvault.InstallScenarios?.FirstOrDefault();
        Assert.IsNotNull(installScenario, "installScenario is null");
        Assert.AreEqual(installScenario.Name, "Test-IM-PME");
        Assert.AreEqual(installScenario.StoreName, CertStoreNames.Test);
        Assert.AreEqual(installScenario.StoreLocation, "CurrentUser");
        Assert.IsNotNull(installScenario.AuthenticationSettings);
        Assert.AreEqual("False", installScenario.AuthenticationSettings.AllowInteractive);
        Assert.AreEqual("LocalMachine", installScenario.AuthenticationSettings.AuthCertStoreLocation);
        Assert.AreEqual("My", installScenario.AuthenticationSettings.AuthCertStoreName);
        Assert.AreEqual("pme", installScenario.AuthenticationSettings.TenantName);
    }

    /// <summary>
    /// Verifies of deserialization of [SigningPolicy]
    /// </summary>
    [TestMethod]
    public void ValidateSigningPolicy()
    {
        SigningPolicy? signingPolicy = SigningPolicy.Deserialize(@"Policy\esrpclient_dev_policy.xml");
        Assert.IsNotNull(signingPolicy, "signing policy cannot be deserialized");

        SigningPolicyScenario? thirdPartyScenario = signingPolicy.SigningScenarioCollection?.FirstOrDefault(s => s.Eku == "3rdParty");
        Assert.IsNotNull(thirdPartyScenario, "unable to get 3rdParty signing scenario");

        Assert.AreEqual(thirdPartyScenario.Alg, "sha2");
        Assert.AreEqual(thirdPartyScenario.Arch, "any");
        Assert.AreEqual(thirdPartyScenario.Eku, "3rdParty");
        Assert.AreEqual(thirdPartyScenario.HashType, "file");
        Assert.IsNotNull(thirdPartyScenario.PRSID);
        Assert.IsTrue(thirdPartyScenario.PRSID.Production.EqualsIgnoreCase("742424242"));
        Assert.IsTrue(thirdPartyScenario.PRSID.Flight.EqualsIgnoreCase("742424242"));
        Assert.IsTrue(thirdPartyScenario.PRSID.Test.EqualsIgnoreCase("Test_500008"));

        SigningPolicy? windowsSigningPolicy = SigningPolicy.Deserialize("Policy.windows_signing_policy.xml");
        Assert.IsNotNull(windowsSigningPolicy, "windows signing policy cannot be deserialized");
    }

    /// <summary>
    /// Verifies of deserialization of [SigningPolicy under TestData\\TestPolicies.xml and Data proj Policy\\windows_signing_policy.xml]
    /// </summary>
    [TestMethod]
    [DeploymentItem("TestData\\TestPolicies.xml")]
    public void ValidateSigningPolicyForEmptyOrNullValues()
    {
        //Manual path
        SigningPolicy? signingPolicy = SigningPolicy.Deserialize(Path.Combine(TestContext!.TestDeploymentDir, "TestData", "TestPolicies.xml"));
        Assert.IsNotNull(signingPolicy, "signing policy cannot be deserialized");

        SigningPolicyScenario? thirdPartyScenario = signingPolicy.SigningScenarioCollection?.FirstOrDefault(s => s.Eku == "Test");
        Assert.IsNotNull(thirdPartyScenario, "unable to get 'Test' signing scenario");

        Assert.AreEqual(thirdPartyScenario.Alg, "sha2");
        Assert.AreEqual(thirdPartyScenario.Arch, "arm");
        Assert.AreEqual(thirdPartyScenario.Eku, "Test");
        Assert.AreEqual(thirdPartyScenario.HashType, "file");
        Assert.IsNotNull(thirdPartyScenario.PRSID);
        Assert.IsTrue(thirdPartyScenario.PRSID.Production.EqualsIgnoreCase("600"));
        Assert.IsNull(thirdPartyScenario.PRSID.Preproduction);
        Assert.IsTrue(thirdPartyScenario.PRSID.Flight.EqualsIgnoreCase(GenericConstants.DisabledPrsId));
        Assert.IsTrue(thirdPartyScenario.PRSID.Test.EqualsIgnoreCase(string.Empty));

        //Embedded path
        SigningPolicy? windowsSigningPolicy = SigningPolicy.Deserialize("Policy.windows_signing_policy.xml");
        Assert.IsNotNull(windowsSigningPolicy, "windows signing policy cannot be deserialized");
    }

    [TestMethod]
    [DeploymentItem("TestData\\SignCertInstallerTestTokens\\IC-Test.token")]
    public void ValidateSignCertInstallerTestTokens()
    {
        string icTestTokenCache = Path.Combine(TestContext!.TestDeploymentDir, "TestData", "SignCertInstallerTestTokens", "IC-Test.token");
        VerifyFileExists(icTestTokenCache);
        string icTestTokenCacheJson = File.ReadAllText(icTestTokenCache);
        Assert.IsFalse(string.IsNullOrWhiteSpace(icTestTokenCacheJson));
        LastUpdateToken icTestTokenCacheContent = LastUpdateToken.Deserialize(icTestTokenCacheJson);
        Assert.IsNotNull(icTestTokenCacheContent);

        Assert.AreEqual("https://public-lastupdate.azurewebsites.net/certificatelastupdate/esic.txt", icTestTokenCacheContent.LastUpdateUri);
        Assert.AreEqual("IC", icTestTokenCacheContent.SetName);
        Assert.AreEqual(CertificateSetType.Test, icTestTokenCacheContent.SetType);
        Assert.AreEqual(StoreLocation.CurrentUser, icTestTokenCacheContent.StoreLocation);
        Assert.AreEqual("My", icTestTokenCacheContent.StoreName);
        Assert.AreEqual("1.0", icTestTokenCacheContent.Version);

        Assert.AreEqual(67, icTestTokenCacheContent.CertNameThumbprints.Count);
        KVP ThirdPartyThumbprint = icTestTokenCacheContent.CertNameThumbprints.FirstOrDefault(c => c.Key.EqualsIgnoreCase("3rdParty"));
        Assert.AreEqual("12FCE6929A8604E9C1D6907ED5AB90768A421D39", ThirdPartyThumbprint.Value);
    }

    /// <summary>
    /// Tests getting the file name from both resource and full path
    /// </summary>
    [TestMethod]
    public void ValidateGetManifestResourceFileName()
    {
        const string resourceFileName = "3rdParty.xml";

        string fileName = ResourceHelper.GetFileName($"Scenarios.CertificateInfo.{resourceFileName}");
        Assert.AreEqual(resourceFileName, fileName);

        fileName = ResourceHelper.GetFileName($"Scenarios\\CertificateInfo\\{resourceFileName}");
        Assert.AreEqual(resourceFileName, fileName);

        fileName = ResourceHelper.GetFileName($"d:\\os\\src\temp\\certificates\\{resourceFileName}");
        Assert.AreEqual(resourceFileName, fileName);

        fileName = ResourceHelper.GetFileName(resourceFileName);
        Assert.AreEqual(resourceFileName, fileName);

        fileName = ResourceHelper.GetFileName($"%temp%\\certificates\\{resourceFileName}");
        Assert.AreEqual(resourceFileName, fileName);
    }

    /// <summary>
    /// Tests getting the resource content when the resource name doesn't match the expected case.
    /// Basically tests the ability of ResourceHelper to handle case-insensitive resource names.
    /// </summary>
    [TestMethod]
    public void ValidateCaseInsensitiveResourceRead()
    {
        string resourceName = "policy.Esrpclient_dev_policy.xml";
        Assert.IsTrue(ResourceHelper.Exists(resourceName));
        string? resourceContent = ResourceHelper.ReadAllText(resourceName);
        Assert.IsTrue(!string.IsNullOrWhiteSpace(resourceContent));
    }

    /// <summary>
    /// Validate ArrayOfScenario
    /// </summary>
    /// <param name="xml"></param>
    private void ArrayOfScenarioVerification(ArrayOfScenario arrayOfScenario)
    {
        Assert.IsNotNull(arrayOfScenario);

        var scenarioCollection = arrayOfScenario.Scenarios;
        Assert.IsNotNull(scenarioCollection, "scenarioCollection is null");

        var scenario = scenarioCollection.FirstOrDefault();
        Assert.IsNotNull(scenario, "scenarioCollection first element is null");

        Assert.AreEqual(scenario.Name, "WindowsKitsPage");
        Assert.AreEqual(scenario.Algorithm, AlgorithmType.Sha2);

        Assert.AreEqual(scenario.CertificateInfos?.FirstOrDefault(), "KitSha2");

        Assert.AreEqual(scenario.EkuType, "Kit");

        var scenarioWithArchitectureSpecificCertificateInfo = scenarioCollection.FirstOrDefault(s => s.ArchitectureCertificateInfos.FirstOrDefault() != null);
        Assert.IsNotNull(scenarioWithArchitectureSpecificCertificateInfo);
        Assert.AreEqual(scenarioWithArchitectureSpecificCertificateInfo.ArchitectureCertificateInfos.FirstOrDefault().ArchitectureType, ArchitectureType.arm);
        Assert.AreEqual(scenarioWithArchitectureSpecificCertificateInfo.ArchitectureCertificateInfos.FirstOrDefault().CertificateInfos.FirstOrDefault(), "WscvArmSha2");
    }

    /// <summary>
    /// Verifies deserialization of Legacy [SigningPolicy] files
    /// </summary>
    [DeploymentItem("TestData\\LegacyPolicyFiles")]
    [DataRow("TestData\\LegacyPolicyFiles\\esrpclient_digest_policy.xml", "234", "534", "900555021539", "3rdParty")]
    [DataRow("TestData\\LegacyPolicyFiles\\esrpclient_digest_policy.xml", GenericConstants.LegacyDisabledPrsId, GenericConstants.LegacyDisabledPrsId, GenericConstants.LegacyDisabledPrsId, "cs_wp2")]
    [DataRow("TestData\\LegacyPolicyFiles\\windows_signing_policy.xml", "234", "534", "900555021539", "3rdParty")]
    [DataRow("TestData\\LegacyPolicyFiles\\ecc_trial_signing_policy.xml", "234", "534", "555021539", "3rdParty")]
    [DataRow("TestData\\LegacyPolicyFiles\\bypass_signing_preproduction.xml", "9997", "9997", "9997", "3rdParty")]
    [TestMethod]
    public void ValidateLegacySigningPolicy(string policyFilePath, string prodPRSID, string preProdPRSID, string flightPRSID, string eku)
    {
        SigningPolicy? signingPolicy = SigningPolicy.Deserialize(policyFilePath);
        Assert.IsNotNull(signingPolicy, "signing policy cannot be deserialized");

        SigningPolicyScenario? policyScenario = signingPolicy.SigningScenarioCollection?.FirstOrDefault(s => s.Eku == eku);
        Assert.IsNotNull(policyScenario, "unable to get 3rdParty signing scenario");

        Assert.AreEqual(policyScenario.Alg, "sha2");
        Assert.AreEqual(policyScenario.Arch, "any");
        Assert.AreEqual(policyScenario.Eku, eku);
        Assert.AreEqual(policyScenario.HashType, "file");
        Assert.IsNotNull(policyScenario.PRSID);
        Assert.IsTrue(policyScenario.PRSID.Production.EqualsIgnoreCase(prodPRSID));
        Assert.IsTrue(policyScenario.PRSID.Preproduction.EqualsIgnoreCase(preProdPRSID));
        Assert.IsTrue(policyScenario.PRSID.Flight.EqualsIgnoreCase(flightPRSID));
        Assert.IsNull(policyScenario.PRSID.Test);
    }

    /// <summary>
    /// Test conversion of file path to embedded resource path.
    /// </summary>
    /// <param name="filePath">File path to convert.</param>
    /// <param name="expectedResourcePath">Expected resource path.</param>
    [TestMethod]
    [DataRow(@"d:\os\src\builddata\Policy\Windows_Signing_Policy.xml", "Policy.Windows_Signing_Policy.xml")]
    [DataRow(@"%RazzleToolPath%\builddata\policy\windows_signing_policy.xml", "Policy.windows_signing_policy.xml")]
    [DataRow(@"d:\os\src\tools\builddata\certificates\EkuValues.xml", "Scenarios.EkuValues.xml")]
    [DataRow(@"d:\os\src\tools\builddata\certificates\3rdParty.xml", "Scenarios.CertificateInfo.3rdParty.xml")]
    [DataRow(@"d:\os\src\build\Config\signing\esrp\136020001.json", "ESRPConfig.cops.136020001.json")]
    [DataRow("Policy.Windows_Signing_Policy.xml", "Policy.Windows_Signing_Policy.xml")]
    [DataRow(@"d:\os\src\builddata\Policy", null)]
    [DataRow("Policy.dummy.xml", null)]
    [DataRow(null, null, DisplayName = $"{nameof(TestConvertFilePathToResourcePath)}_WithNull")]
    [DataRow(" ", null, DisplayName = $"{nameof(TestConvertFilePathToResourcePath)}_WithWhitespace")]
    public void TestConvertFilePathToResourcePath(string? filePath, string? expectedResourcePath)
    {
        string? actualResourcePath = ResourceHelper.ConvertFilePathToResourcePath(filePath);
        Assert.AreEqual(expectedResourcePath, actualResourcePath);
    }
}