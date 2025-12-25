// <copyright file="RequestConfigLoaderTests.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.SignCertInstaller.Tests;

using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography.X509Certificates;
using Autofac.Extras.Moq;
using ES.Build.Signing.SignCertInstaller.Implementations;
using ES.Build.Signing.SignCertInstaller.Library.Types;
using ES.Build.Signing.SignCertInstaller.Library.Types.Extensions;
using ES.Build.Signing.SignCertInstaller.Types;
using Microsoft.VisualStudio.TestTools.UnitTesting;

[TestClass]
[DeploymentItem("TestData\\KeySet.json")]
[DeploymentItem("TestData\\KeySetCorrupted.json")]
public sealed class RequestConfigLoaderTests
{
    private const string KeySetConfig = @"TestData\KeySet.json";
    private const string KeySetConfigCorrupted = @"TestData\KeySetCorrupted.json";
    private const string DirectoryConfig = @"TestData\DirectoryConfig.json";
    private const string DirectoryConfigPartial = @"TestData\DirectoryConfigPartial.json";
    private const string RequestConfigMinimum = @"TestData\RequestConfigMinimum.json";
    private const string RequestV0_0_0 = @"TestData\Version0.0.0.json";
    private const string RequestV1_0_0 = @"TestData\Version1.0.0.json";
    private const string RequestV1_0_1 = @"TestData\Version1.0.1.json";
    private const string RequestV1_0_2 = @"TestData\Version1.0.2.json";
    private const string RequestV2_0_1 = @"TestData\Version2.0.1-DownloadTest.json";
    private const string RequestConfigCustomStore = @"TestData\RequestConfigCustomStore.json";

    [TestMethod]
    public void GetRequestConfig_ReturnsSet()
    {
        using AutoMock mock = AutoMock.GetLoose();

        AppSettings appSettings = new()
        {
            Request = [KeySetConfig]
        };
        mock.Provide(appSettings);

        RequestConfigLoader requestProvider = mock.Create<RequestConfigLoader>();

        var sets = requestProvider.GetRequestConfig().FirstOrDefault().AzureKeyVaultToCertStore;

        Assert.AreEqual(3, sets.Length);

        Assert.IsTrue(sets.Any(x => x.Name.Equals("Test", StringComparison.OrdinalIgnoreCase)));
        Assert.IsTrue(sets.Any(x => x.Name.Equals("Flight-ESRP", StringComparison.OrdinalIgnoreCase)));
        Assert.IsTrue(sets.Any(x => x.Name.Equals("Prod-ESRP", StringComparison.OrdinalIgnoreCase)));
    }

    /// <summary>
    /// Test used to validate RequestConfig owner data
    /// </summary>
    [TestMethod]
    public void GetRequestConfig_OwningTeamSchema()
    {
        using AutoMock mock = AutoMock.GetLoose();

        AppSettings appSettings = new()
        {
            Request = [@"TestData\IntegrationTest.json"]
        };
        mock.Provide(appSettings);

        RequestConfigLoader requestProvider = mock.Create<RequestConfigLoader>();

        RequestConfig request = requestProvider.GetRequestConfig().FirstOrDefault();
        Assert.IsNotNull(request);
        Assert.AreEqual(request.AreaPath, @"OS\Core\ES\BLD-Build\IDEAS\Signing");
        Assert.AreEqual(request.DocLink, "aka.ms/dochelp");
        Assert.AreEqual(request.IcMLink, "aka.ms/icm");
        Assert.AreEqual(request.IncidentTeam, "Windows Build Signing");
        Assert.AreEqual(request.Owner, "ft_signing_hot");
        Assert.AreEqual(request.Version, "2.0.2");
    }

    [TestMethod]
    [ExpectedException(typeof(FileNotFoundException))]
    public void GetRequestConfig_ThrowsOnFileNotFound()
    {
        using AutoMock mock = AutoMock.GetLoose();

        AppSettings appSettings = new()
        {
            Request = ["nothigntoseehere"]
        };
        mock.Provide(appSettings);

        RequestConfigLoader requestProvider = mock.Create<RequestConfigLoader>();

        var sets = requestProvider.GetRequestConfig().FirstOrDefault().AzureKeyVaultToCertStore;
    }

    [TestMethod]
    [ExpectedException(typeof(InvalidDataException))]
    public void GetRequestConfig_ThrowsOnCorruptedJson()
    {
        using AutoMock mock = AutoMock.GetLoose();

        AppSettings appSettings = new()
        {
            Request = [KeySetConfigCorrupted]
        };
        mock.Provide(appSettings);

        RequestConfigLoader requestProvider = mock.Create<RequestConfigLoader>();

        var sets = requestProvider.GetRequestConfig().FirstOrDefault().AzureKeyVaultToCertStore;
    }

    [TestMethod]
    public void GetRequestConfig_CapturesMatchCriteria()
    {
        using AutoMock mock = AutoMock.GetLoose();

        AppSettings appSettings = new()
        {
            Request = [KeySetConfig]
        };
        mock.Provide(appSettings);

        RequestConfigLoader requestProvider = mock.Create<RequestConfigLoader>();

        var obj = requestProvider.GetRequestConfig();
        var sets = obj.FirstOrDefault().AzureKeyVaultToCertStore;

        Assert.AreEqual(3, sets.Length);

        Assert.AreEqual(CertMatchCriteria.Thumbprint, sets.First(x => x.Name.Equals("Test", StringComparison.OrdinalIgnoreCase)).MatchCriteria);
        Assert.AreEqual(CertMatchCriteria.SubjectName, sets.First(x => x.Name.Equals("Flight-ESRP", StringComparison.OrdinalIgnoreCase)).MatchCriteria);
        Assert.AreEqual(CertMatchCriteria.SubjectName, sets.First(x => x.Name.Equals("Prod-ESRP", StringComparison.OrdinalIgnoreCase)).MatchCriteria);
    }

    [TestMethod]
    public void GetRequestConfig_ThrowsOnMissingConfig()
    {
        using AutoMock mock = AutoMock.GetLoose();

        AppSettings appSettings = new()
        {
            Request = null
        };
        mock.Provide(appSettings);

        RequestConfigLoader provider = mock.Create<RequestConfigLoader>();
        Assert.ThrowsException<InvalidDataException>(() => provider.GetRequestConfig(), "Request config should be null.");
    }

    [TestMethod]
    public void GetRequestConfig_ReadsDirectoryConfig()
    {
        using AutoMock mock = AutoMock.GetLoose();

        AppSettings appSettings = new()
        {
            Request = [DirectoryConfig]
        };
        mock.Provide(appSettings);

        RequestConfigLoader provider = mock.Create<RequestConfigLoader>();
        var cfg = provider.GetRequestConfig();
        var s = cfg.FirstOrDefault().AzureKeyVaultToFile.First();
        Assert.AreEqual(3, s.KeyVaultURLs.Count);
        Assert.AreEqual(3, s.Secrets.Count);
        Assert.AreEqual(@"c:\somepath\", s.Secrets[1].RestorePath);
    }

    [TestMethod]
    public void GetRequestConfig_GetDirectoryConfigFailsOnMissingRequiredValue()
    {
        using AutoMock mock = AutoMock.GetLoose();

        AppSettings appSettings = new()
        {
            Request = [DirectoryConfigPartial]
        };
        mock.Provide(appSettings);

        RequestConfigLoader provider = mock.Create<RequestConfigLoader>();
        Assert.ThrowsException<InvalidDataException>(() => provider.GetRequestConfig());
    }

    [TestMethod()]
    public void Validate_IdentifiesMissingElement()
    {
        using AutoMock mock = AutoMock.GetLoose();
        RequestConfigLoader provider = mock.Create<RequestConfigLoader>();

        var sec1 = new FileWriteSecretSpecification()
        {
            RestorePath = @"c:\somedir\",
            FileName = "file1.cer",
        };

        var sec2 = new FileWriteSecretSpecification()
        {
            RestorePath = @"c:\somedir\",
            FileName = "file2.cer",
            Name = "File2"
        };

        var cfg1 = new RequestConfig()
        {
            AzureKeyVaultToFile =
            [
                new AzureKeyVaultToFile() { Secrets = [sec1] , KeyVaultURLs = [new Uri(@"https://nowhere.com")] }
            ]
        };

        Assert.IsTrue(cfg1.Validate().Count > 0);

        var cfg2 = new RequestConfig()
        {
            AzureKeyVaultToFile =
            [
                new AzureKeyVaultToFile() { Secrets = [sec2] }
            ]
        };

        Assert.IsTrue(cfg2.Validate().Count > 0);
    }

    [TestMethod]
    public void GetRequestConfig_DoesNotThrowOnMinimumValidJson()
    {
        using AutoMock mock = AutoMock.GetLoose();

        AppSettings appSettings = new()
        {
            Request = [RequestConfigMinimum]
        };
        mock.Provide(appSettings);

        RequestConfigLoader provider = mock.Create<RequestConfigLoader>();
        provider.GetRequestConfig();
    }

    [TestMethod]
    public void GetRequestConfig_UpgradeFrom_0_0_0()
    {
        using AutoMock mock = AutoMock.GetLoose();

        AppSettings appSettings = new()
        {
            Request = [RequestV0_0_0]
        };
        mock.Provide(appSettings);

        RequestConfigLoader provider = mock.Create<RequestConfigLoader>();
        List<RequestConfig> configs = provider.GetRequestConfig();

        Assert.AreEqual(1, configs.Count);
        RequestConfig config = configs[0];

        Assert.AreEqual("2.0.2", config.Version);
        Assert.AreEqual("ft_signing_hot", config.Owner);
        Assert.AreEqual("OS\\Core\\ES\\BLD-Build\\IDEAS\\Signing", config.AreaPath);
        Assert.AreEqual("Windows Build Signing", config.IncidentTeam);

        Assert.IsNull(config.AzureKeyVaultToCertStore[0].AuthenticationSettings);
    }

    [TestMethod]
    public void GetRequestConfig_UpgradeFrom_1_0_0()
    {
        using AutoMock mock = AutoMock.GetLoose();

        AppSettings appSettings = new()
        {
            Request = [RequestV1_0_0]
        };
        mock.Provide(appSettings);

        RequestConfigLoader provider = mock.Create<RequestConfigLoader>();
        List<RequestConfig> configs = provider.GetRequestConfig();

        Assert.AreEqual(1, configs.Count);
        RequestConfig config = configs[0];

        Assert.AreEqual("2.0.2", config.Version);
        Assert.AreEqual("ft_signing_hot", config.Owner);
        Assert.AreEqual("OS\\Core\\ES\\BLD-Build\\IDEAS\\Signing", config.AreaPath);
        Assert.AreEqual("Windows Build Signing", config.IncidentTeam);
        Assert.AreEqual("aka.ms/icm", config.IcMLink);
        Assert.AreEqual("aka.ms/dochelp", config.DocLink);

        Assert.IsNull(config.AzureKeyVaultToCertStore[0].AuthenticationSettings);
    }

    [TestMethod]
    public void GetRequestConfig_UpgradeFrom_1_0_1()
    {
        using AutoMock mock = AutoMock.GetLoose();

        AppSettings appSettings = new()
        {
            Request = [RequestV1_0_1]
        };
        mock.Provide(appSettings);

        RequestConfigLoader provider = mock.Create<RequestConfigLoader>();
        List<RequestConfig> configs = provider.GetRequestConfig();

        Assert.AreEqual(1, configs.Count);
        RequestConfig config = configs[0];

        Assert.AreEqual("2.0.2", config.Version);
        Assert.AreEqual("ft_signing_hot", config.Owner);
        Assert.AreEqual("OS\\Core\\ES\\BLD-Build\\IDEAS\\Signing", config.AreaPath);
        Assert.AreEqual("Windows Build Signing", config.IncidentTeam);
        Assert.AreEqual("aka.ms/icm", config.IcMLink);
        Assert.AreEqual("aka.ms/dochelp", config.DocLink);

        Assert.IsNotNull(config.AzureKeyVaultToCertStore[0].AuthenticationSettings);
        Assert.AreEqual(1, config.AzureKeyVaultToCertStore[0].AuthenticationSettings.AuthCertLocations?.Length);
        Assert.AreEqual("My", config.AzureKeyVaultToCertStore[0].AuthenticationSettings.AuthCertLocations[0].AuthCertStoreName);
        Assert.AreEqual(StoreLocation.CurrentUser, config.AzureKeyVaultToCertStore[0].AuthenticationSettings.AuthCertLocations[0].AuthCertStoreLocation);
        Assert.IsNull(config.AzureKeyVaultToCertStore[0].AuthenticationSettings.AuthCertStoreName);
        Assert.IsNull(config.AzureKeyVaultToCertStore[0].AuthenticationSettings.AuthCertStoreLocation);
    }

    [TestMethod]
    public void GetRequestConfig_UpgradeFrom_1_0_2()
    {
        using AutoMock mock = AutoMock.GetLoose();

        AppSettings appSettings = new()
        {
            Request = [RequestV1_0_2]
        };
        mock.Provide(appSettings);

        RequestConfigLoader provider = mock.Create<RequestConfigLoader>();
        List<RequestConfig> configs = provider.GetRequestConfig();

        Assert.AreEqual(1, configs.Count);
        RequestConfig config = configs[0];

        Assert.AreEqual("2.0.2", config.Version);
        Assert.AreEqual("ft_signing_hot", config.Owner);
        Assert.AreEqual("OS\\Core\\ES\\BLD-Build\\IDEAS\\Signing", config.AreaPath);
        Assert.AreEqual("Windows Build Signing", config.IncidentTeam);
        Assert.AreEqual("aka.ms/icm", config.IcMLink);
        Assert.AreEqual("aka.ms/dochelp", config.DocLink);

        Assert.IsNotNull(config.AzureKeyVaultToCertStore[0].AuthenticationSettings);
        Assert.AreEqual(2, config.AzureKeyVaultToCertStore[0].AuthenticationSettings.AuthCertLocations?.Length);
        Assert.AreEqual("My", config.AzureKeyVaultToCertStore[0].AuthenticationSettings.AuthCertLocations[0].AuthCertStoreName);
        Assert.AreEqual(StoreLocation.CurrentUser, config.AzureKeyVaultToCertStore[0].AuthenticationSettings.AuthCertLocations[0].AuthCertStoreLocation);
        Assert.AreEqual("My", config.AzureKeyVaultToCertStore[0].AuthenticationSettings.AuthCertLocations[1].AuthCertStoreName);
        Assert.AreEqual(StoreLocation.LocalMachine, config.AzureKeyVaultToCertStore[0].AuthenticationSettings.AuthCertLocations[1].AuthCertStoreLocation);
        Assert.IsNull(config.AzureKeyVaultToCertStore[0].AuthenticationSettings.AuthCertStoreName);
        Assert.IsNull(config.AzureKeyVaultToCertStore[0].AuthenticationSettings.AuthCertStoreLocation);
    }

    /// <summary>
    /// Test version where KeyVaultToFile was implemented to package up test certs
    /// </summary>
    [TestMethod]
    public void GetRequestConfig_UpgradeFrom_2_0_1()
    {
        using AutoMock mock = AutoMock.GetLoose();

        AppSettings appSettings = new()
        {
            Request = [RequestV2_0_1]
        };
        mock.Provide(appSettings);

        RequestConfigLoader provider = mock.Create<RequestConfigLoader>();
        RequestConfig config = provider.GetRequestConfig().FirstOrDefault();

        Assert.AreEqual("2.0.2", config.Version);
        Assert.AreEqual("ft_signing_hot", config.Owner);
        Assert.AreEqual("OS\\Core\\ES\\BLD-Build\\IDEAS\\Signing", config.AreaPath);
        Assert.AreEqual("Windows Build Signing", config.IncidentTeam);

        AzureKeyVaultToFile keyVaultToFile = config.AzureKeyVaultToFile[0];
        Assert.IsNotNull(keyVaultToFile.AuthenticationSettings);
        Assert.AreEqual(1, keyVaultToFile.AuthenticationSettings.AuthCertLocations?.Length);
        Assert.AreEqual("My", keyVaultToFile.AuthenticationSettings.AuthCertLocations[0].AuthCertStoreName);
        Assert.AreEqual(StoreLocation.LocalMachine, keyVaultToFile.AuthenticationSettings.AuthCertLocations[0].AuthCertStoreLocation);

        Assert.AreEqual(63, keyVaultToFile.Secrets.Count);

        Assert.AreEqual("https://es-ic-ingestion.vault.azure.net/", keyVaultToFile.KeyVaultURLs.FirstOrDefault().ToString());
        Assert.AreEqual("Test", keyVaultToFile.Name);
        FileWriteSecretSpecification firstSuperSecret = keyVaultToFile.Secrets.FirstOrDefault();
        Assert.AreEqual("3rdParty.pfx", firstSuperSecret.FileName);
        Assert.AreEqual("%temp%\\SignCertInstaller\\WindowsEsTestIngestion-Download\\3rdParty.pfx", firstSuperSecret.FullPath);
        Assert.AreEqual("FileContent", firstSuperSecret.Password.Algorithm);
        Assert.AreEqual("%temp%\\SignCertInstaller\\WindowsEsTestIngestion-Download\\3rdParty.certinfo", firstSuperSecret.Password.FilePath);
        Assert.AreEqual("Algorithm", firstSuperSecret.Password.Type);
    }

    [TestMethod]
    public void GetRequestConfig_CustomCertStore()
    {
        string storeName = "Test/SomeUnlikelyStoreName";

        AppSettings settings = new()
        {
            Request = [RequestConfigCustomStore]
        };
        RequestConfigLoader loader = new(settings);

        List<RequestConfig> results = loader.GetRequestConfig();
        Assert.AreNotEqual(0, results.Count);
        Assert.IsNotNull(results[0].AzureKeyVaultToCertStore);
        Assert.AreNotEqual(0, results[0].AzureKeyVaultToCertStore!.Length);
        Assert.IsNotNull(results[0].AzureKeyVaultToCertStore![0]);
        Assert.AreEqual(storeName, results[0].AzureKeyVaultToCertStore![0].StoreName);
    }

    [TestMethod]
    public void TestAllAkvConfigurationsDeserialization()
    {
        string[] configs = Directory.GetFiles(Path.Combine(Directory.GetCurrentDirectory(), "akvconfigurations"), "*.json", SearchOption.AllDirectories);
        AppSettings settings = new()
        {
            Request = configs
        };

        RequestConfigLoader loader = new(settings);
        List<RequestConfig> results = loader.GetRequestConfig();
        Assert.AreEqual(configs.Length, results.Count);
    }
}

// TODO: Decide what to do about LastUpdateProvider re: certs written to file