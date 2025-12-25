// <copyright file="SecretDownloaderTests.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

// Ignore Spelling: Downloader


namespace ES.Build.Signing.SignCertInstaller.Tests;

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security;
using System.Threading;
using System.Threading.Tasks;
using Autofac;
using Autofac.Extras.Moq;
using Azure.Security.KeyVault.Secrets;
using ES.Build.Signing.SignCertInstaller.Implementations;
using ES.Build.Signing.SignCertInstaller.Interfaces;
using ES.Build.Signing.SignCertInstaller.Library.Types;
using ES.Build.Signing.SignCertInstaller.Types;
using global::Azure;
using Microsoft.Internal.Windows.Tools.Build.Utilities;
using Microsoft.Internal.Windows.Tools.Utilities.Certificates.Implementations;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using Polly;
using Polly.Registry;

[TestClass()]
public sealed class SecretDownloaderTests
{
    private static readonly string[] Names = ["First", "Second", "Third"];
    private static readonly string[] Values = ["Rmlyc3Q=", "U2Vjb25k", "VGhpcmQ="];
    private static readonly string[] Ids = [@"http://somevault.com/secrets/first", "http://somevault.com/secrets/second", "http://somevault.com/secrets/third"];
    private readonly CancellationToken Token = new();
    private static readonly KeyVaultSecret[] Secrets = Names.Zip(Values, (n, v) => new KeyVaultSecret(n, v)).ToArray();
    private static readonly List<SecretProperties> Items = new(Ids.Select(i => new SecretProperties(new Uri(i))));

    private static IPolicyRegistry<string> TestRegistry
    {
        get
        {
            PolicyRegistry registry = new()
            {
                {
                    PollyPolicies.FileWriteRetryPolicyName,
                    Policy.Handle<IOException>()
                    .Or<SecurityException>()
                    .Or<UnauthorizedAccessException>()
                    .WaitAndRetryAsync(3, i => TimeSpan.FromSeconds(10) * Math.Pow(2, i))
                }
            };

            return registry;
        }
    }

    [TestMethod]
    public async Task DownloadSecretByIdSetAsyncSuccessOneFile()
    {
        FileWriteSecretSpecification secret = GetSecrets().First();

        AutoMock mock = GetCertificateProviderMock();

        mock.Mock<IClientFactory>()
            .Setup(x => x.GetCertificateProvider(
                It.IsAny<AuthenticationSettings>(),
                It.IsAny<PolicyNames>(),
                It.IsAny<IClientFactory>()))
            .Returns(() => mock.Create<ICertificateProvider>());

        AppSettings appSettings = new()
        {
            Action = CertAction.Install
        };
        mock.Provide(appSettings);

        SecretDownloader downloader = mock.Create<SecretDownloader>();

        KeyVaultSecretsResponse result = await downloader.GetSecretByIdSetAsync(Names, Token)
            .ConfigureAwait(false);
        Assert.AreEqual(result.Secrets[0].Value, Values[0]);
    }

    [TestMethod]
    public async Task DownloadSecretByIdSetAsyncSuccessOneFile_WithIdsInsteadOfName()
    {
        FileWriteSecretSpecification secret = GetSecretsButIds().First();

        AutoMock mock = GetCertificateProviderMock();

        mock.Mock<IClientFactory>()
            .Setup(x => x.GetCertificateProvider(
                It.IsAny<AuthenticationSettings>(),
                It.IsAny<PolicyNames>(),
                It.IsAny<IClientFactory>()))
            .Returns(() => mock.Create<ICertificateProvider>());

        AppSettings appSettings = new()
        {
            Action = CertAction.Install
        };
        mock.Provide(appSettings);

        SecretDownloader downloader = mock.Create<SecretDownloader>();

        KeyVaultSecretsResponse result = await downloader.GetSecretByIdSetAsync(Names, Token)
            .ConfigureAwait(false);
        Assert.AreEqual(result.Secrets[0].Value, Values[0]);
    }

    [TestMethod]
    public void DownloadSecretByIdSetAsyncSuccessMultipleFiles()
    {
        FileWriteSecretSpecification[] specs = [.. GetSecrets()];
        KeyVaultSecret currentSecret;

        AutoMock mock = GetCertificateProviderMock();

        mock.Mock<IClientFactory>()
            .Setup(x => x.GetCertificateProvider(
                It.IsAny<AuthenticationSettings>(),
                It.IsAny<PolicyNames>(),
                It.IsAny<IClientFactory>()))
            .Returns(() => mock.Create<ICertificateProvider>());

        AppSettings appSettings = new()
        {
            Action = CertAction.Install
        };
        mock.Provide(appSettings);

        SecretDownloader downloader = mock.Create<SecretDownloader>();
        List<Task<KeyVaultSecretsResponse>> tasks = [];

        for (int i = 0; i < 3; i++)
        {
            currentSecret = Secrets[i];
            tasks.Add(downloader.GetSecretByIdSetAsync(Ids, Token));
        }
        Task.WhenAll(tasks).Wait();

        foreach (var t in tasks)
        {
            Assert.IsTrue(t.IsCompletedSuccessfully);
            Assert.IsNotNull(t.Result);
        }
    }

    [TestMethod()]
    public void DownloadSecretsByVaultAsyncFileWriteSuccess()
    {
        using AutoMock mock = GetCertificateProviderMock();
        List<FileWriteSecretSpecification> specs = GetSecrets();
        List<SecretProperties> properties = new(Ids.Select(i => new SecretProperties(new Uri(i))));

        mock.Mock<ICertificateProvider>()
            .Setup(x => x.GetCertificatesListByVaultAsync(
                It.IsAny<Uri>(),
                It.IsAny<List<SecretSpecification>>(),
                It.IsAny<SecretClient>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.FromResult(properties));

        mock.Mock<IClientFactory>()
            .Setup(x => x.GetCertificateProvider(
                It.IsAny<AuthenticationSettings>(),
                It.IsAny<PolicyNames>(),
                It.IsAny<IClientFactory>()))
            .Returns(() => mock.Create<ICertificateProvider>());

        AppSettings appSettings = new()
        {
            Action = CertAction.Install
        };
        mock.Provide(appSettings);

        LongDirectoryInfo dir = new(specs.First().RestorePath);
        SecretDownloader downloader = mock.Create<SecretDownloader>(new NamedParameter("policyRegistry", TestRegistry), new NamedParameter("writer", new FileWriter()));

        try
        {
            List<FileWriteSecretSpecification> results = downloader.DownloadSecretsByVaultAsync(new Uri("http://somevault.com"), specs)
                .ConfigureAwait(false).GetAwaiter().GetResult();

            Assert.AreEqual(0, results.Count);
            Assert.AreEqual(3, dir.GetFiles().Length);
        }
        finally
        {
            specs.ToList().ForEach(s => Cleanup(s.RestorePath));
        }
    }

#if false
    // Do not run in an automated context. This is for verifying end to end installation of an actual cert from key vault.
    [TestMethod]
    public void CanDownloadRealCertToFile()
    {
        string filePath = @"d:\demo\CsSha2.pfx";
        string filePath2 = @"d:\demo\WscvSha2.pfx";
        var args = new string[] { @"/request=D:\SignCertInstaller\Tests\SignCertInstaller.Tests\TestData\democonfig.json" };
        var result = SignCertInstallerMain.Main(args);
        Assert.AreEqual(0, result);
        Assert.IsTrue(LongFile.Exists(filePath));
        Assert.IsTrue(LongFile.Exists(filePath2));

        var args2 = args.ToList();
        args2.Add("/Action=clean");
        result = SignCertInstallerMain.Main(args2.ToArray());
        Assert.AreEqual(0, result);
        Assert.IsFalse(LongFile.Exists(filePath));
    } 
#endif

    /// <summary>
    /// Returns a Mock that, when ICertificateProvider.GetSecretAsync is called three times, will return the corresponding secrets.
    /// </summary>
    /// <returns></returns>
    private static AutoMock GetCertificateProviderMock()
    {
        AutoMock mock = AutoMock.GetLoose();
        mock.Mock<ICertificateProvider>()
            .SetupSequence(x => x.GetSecretAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(Task.FromResult<KeyVaultSecretsResponse>(new()
            {
                KeyVault = new Uri("https://not_a_real_url.com"),
                Secrets = [Secrets[0]]
            }))
            .Returns(Task.FromResult<KeyVaultSecretsResponse>(new()
            {
                KeyVault = new Uri("https://not_a_real_url.com"),
                Secrets = [Secrets[1]]
            }))
            .Returns(Task.FromResult<KeyVaultSecretsResponse>(new()
            {
                KeyVault = new Uri("https://not_a_real_url.com"),
                Secrets = [Secrets[2]]
            }));
        return mock;
    }

    private static string Cleanup(string path)
    {
        LongDirectoryInfo dir = new(path);
        if (dir.Exists)
        {
            dir.Delete(true);
        }
        return path;
    }

    private static List<FileWriteSecretSpecification> GetSecrets()
    {
        string path = Cleanup(Environment.ExpandEnvironmentVariables($"%temp%\\{Guid.NewGuid()}\\"));
        return Names.Select(n => new FileWriteSecretSpecification() { Name = n, RestorePath = path, FileName = $"{n}.bin" }).ToList();
    }

    private static List<FileWriteSecretSpecification> GetSecretsButIds()
    {
        string path = Cleanup(Environment.ExpandEnvironmentVariables($"%temp%\\{Guid.NewGuid()}\\"));
        return Names.Select(n => new FileWriteSecretSpecification() { Ids = [ n ], RestorePath = path, FileName = $"{n}.bin" }).ToList();
    }

    [TestMethod()]
    public void DownloadSecretsByIdReturnsUnchangedIfNoNonCertsInList()
    {
        AutoMock mock = AutoMock.GetLoose();
        SecretDownloader loader = mock.Create<SecretDownloader>();

        FileWriteSecretSpecification spec = new()
        {
            FileName = "filename",
            RestorePath = "c:\\nowhere",
            Name = "name"
        };

        List<FileWriteSecretSpecification> specs = [spec];
        List<FileWriteSecretSpecification> result = loader.DownloadSecretsById(specs);

        Assert.AreEqual(specs.Count, result.Count);
    }


    [TestMethod()]
    public void DownloadSecretsByIdReturnsEmptyListIfAllNonCerts()
    {
        AutoMock mock = GetCertificateProviderMock();

        mock.Mock<IClientFactory>()
            .Setup(x => x.GetCertificateProvider(
                It.IsAny<AuthenticationSettings>(),
                It.IsAny<PolicyNames>(),
                It.IsAny<IClientFactory>()))
            .Returns(() => mock.Create<ICertificateProvider>());

        AppSettings appSettings = new()
        {
            Action = CertAction.Install
        };
        mock.Provide(appSettings);

        mock.Mock<IFileWriter>()
            .Setup(x => x.WriteSecretValueToFile(
                It.IsAny<KeyVaultSecret>(),
                It.IsAny<string>()))
            .Callback(() => { });

        SecretDownloader downloader = mock.Create<SecretDownloader>();

        FileWriteSecretSpecification spec = new()
        {
            FileName = "filename",
            RestorePath = "c:\\nowhere",
            Ids = Ids
        };

        List<FileWriteSecretSpecification> specs = [spec];
        List<FileWriteSecretSpecification> result = downloader.DownloadSecretsById(specs);
        Assert.AreEqual(0, result.Count);
    }

    [TestMethod()]
    public async Task DownloadSecretsByVaultAsync_MatchesCertsToSecrets()
    {
        FileWriteSecretSpecification[] goodSpecs = Items
            .Select(i => new FileWriteSecretSpecification()
            {
                Name = i.Name,
                Ids = [i.Id.ToString()],
                FileName = $"{i.Name}.cer",
                RestorePath = @"c:\somewhere"
            })
            .ToArray();

        FileWriteSecretSpecification[] badSpecs = [
            new FileWriteSecretSpecification()
            {
                Name = "badName",
                Ids = ["http://somevault.com/secrets/badname"],
                FileName = "badname.cer",
                RestorePath = @"c:\somewhere"
            },
            new FileWriteSecretSpecification()
            {
                Ids = Ids,
                FileName = "idCert.cer",
                RestorePath = @"c:\somewhere"
            },
        ];

        SecretProperties badItem = new(@"http://somevault.com/secrets/unwanted");
        List<SecretProperties> mixedItems = new(Items.Concat([badItem]));

        AutoMock mock = GetCertificateProviderMock();
        mock.Mock<ICertificateProvider>()
            .Setup(x => x.GetCertificatesListByVaultAsync(
                It.IsAny<Uri>(),
                It.IsAny<List<SecretSpecification>>(),
                It.IsAny<SecretClient>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.FromResult(mixedItems));

        mock.Mock<IClientFactory>()
            .Setup(x => x.GetCertificateProvider(
                It.IsAny<AuthenticationSettings>(),
                It.IsAny<PolicyNames>(),
                It.IsAny<IClientFactory>()))
            .Returns(() => mock.Create<ICertificateProvider>());

        var downloader = mock.Create<SecretDownloader>();
        var result = await downloader.DownloadSecretsByVaultAsync(new Uri(@"https://somevault.com"), [.. badSpecs, .. goodSpecs])
            .ConfigureAwait(false);

        Assert.AreEqual(2, result.Count);
        Assert.IsTrue(result.Contains(badSpecs[0]));
        Assert.IsTrue(result.Contains(badSpecs[1]));
    }

    [TestMethod]
    public void DownloadSecretsByScenarioRecognizesTimeOut()
    {
        _ = Uri.TryCreate("http://somevault.com", UriKind.Absolute, out Uri? keyvaultUri);
        _ = Uri.TryCreate(Ids[0], UriKind.Absolute, out Uri? certUri);  // http://somevault.com/secrets/first

        AutoMock mock = AutoMock.GetLoose();
        mock.Mock<ICertificateProvider>()
            .Setup(x => x.GetSecretAsync(
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .Throws(new OperationCanceledException());
        mock.Mock<ICertificateProvider>()
            .Setup(x => x.GetCertificatesListByVaultAsync(
                It.IsAny<Uri>(),
                It.IsAny<List<SecretSpecification>>(),
                It.IsAny<SecretClient>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.FromResult(new List<SecretProperties>() { new(certUri) }));
        mock.Mock<IClientFactory>()
            .Setup(x => x.GetCertificateProvider(
                It.IsAny<AuthenticationSettings>(),
                It.IsAny<PolicyNames>(),
                It.IsAny<IClientFactory>()))
            .Returns(() => mock.Create<ICertificateProvider>());

#pragma warning disable CS0618 // Type or member is obsolete
        FileWriteScenario scenario = new()
        {
            Secrets =
            [
                new FileWriteSecretSpecification()
                {
                    Name = Secrets[0].Name,
                    FileName = "filename",
                    RestorePath = "c:\\nowhere"
                }
            ],
            KeyVaultURLs =
            [
                keyvaultUri
            ]
        };
#pragma warning restore CS0618 // Type or member is obsolete

        var downloader = mock.Create<SecretDownloader>();

        Assert.AreEqual(ReturnCode.TimedOut, downloader.DownloadSecretsByScenario(scenario));
    }

    [TestMethod]
    public void GetSecretByIdSetAsyncParsesRequestFailedExceptions()
    {
        _ = Uri.TryCreate("http://somevault.com", UriKind.Absolute, out Uri? keyvaultUri);
        _ = Uri.TryCreate(Ids[0], UriKind.Absolute, out Uri? certUri);  // http://somevault.com/secrets/first
        RequestFailedException rfe = new(404, "Not found");

        AutoMock mock = AutoMock.GetLoose();
        mock.Mock<ICertificateProvider>()
            .Setup(x => x.GetSecretAsync(
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .Throws(rfe);
        mock.Mock<ICertificateProvider>()
            .Setup(x => x.GetCertificatesListByVaultAsync(
                It.IsAny<Uri>(),
                It.IsAny<List<SecretSpecification>>(),
                It.IsAny<SecretClient>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.FromResult(new List<SecretProperties>() { new(certUri) }));
        mock.Mock<IClientFactory>()
            .Setup(x => x.GetCertificateProvider(
                It.IsAny<AuthenticationSettings>(),
                It.IsAny<PolicyNames>(),
                It.IsAny<IClientFactory>()))
            .Returns(() => mock.Create<ICertificateProvider>());

#pragma warning disable CS0618 // Type or member is obsolete
        FileWriteScenario scenario = new()
        {
            Secrets =
            [
                new FileWriteSecretSpecification()
                {
                    Name = Secrets[0].Name,
                    FileName = "filename",
                    RestorePath = "c:\\nowhere"
                }
            ],
            KeyVaultURLs =
            [
                keyvaultUri
            ]
        };
#pragma warning restore CS0618 // Type or member is obsolete

        SecretDownloader downloader = mock.Create<SecretDownloader>();

        Assert.AreEqual(ReturnCode.SecretMissingFromKeyVault, downloader.DownloadSecretsByScenario(scenario));
    }
}

