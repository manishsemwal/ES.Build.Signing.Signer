// <copyright file="MigrateCertsCommandTests.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Certificates.Migrator.Tests;

using System.Collections.Generic;
using System.Net;
using System.Runtime.ConstrainedExecution;
using System.Text;
using System.Text.RegularExpressions;
using Azure;
using Azure.Core;
using Azure.Identity;
using Azure.Security.KeyVault.Certificates;
using ES.Build.Certificates.Tests;
using ES.Build.Signing.Extensions;
using ES.Build.Signing.Library;
using ES.Build.Signing.Signer.Tests;
using Microsoft.Internal.Windows.Tools.Build.Utilities;
using Moq;

[TestClass]
public class MigrateCertificatesCommandTests : TestBase
{
    // A vault for integration testing. Should only be used for local tests sparingly.
    private static readonly string TestSourceVault = "https://certprovidertestvault.vault.azure.net";
    private static readonly string TestDestinationVault = "https://certprovidertestvault2.vault.azure.net";
    private static readonly string TestGuid = Guid.NewGuid().ToString();

    private static readonly Uri FakeVaultUri = new ("https://aka.ms");

    // Test certificates representing the source key vault.
    private readonly List<X509Certificate2> MockSourceKeyVaultCerts =
    [
        CertificateRequestHelper.CreateRsaTestCertificate("CN=UnitTestCert"),
        CertificateRequestHelper.CreateECDsaTestCertificate("CN=AnyFeebleBranchToPutMyWeightUpon"),
        CertificateRequestHelper.CreateRsaTestCertificate("CN=Wah")
    ];

    /// <summary>
    /// Gets or sets the tests command line args
    /// </summary>
    public Dictionary<string, string> CommandLineArgs { get; set; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        { "Clobber", "true" },
        { "FriendlyNameSuffix", TestGuid },
        { "SetFriendlyName", "true" },
        { "Verbose", "true" }
    };

    /// <summary>
    /// Test successful migration of test certificates from one key vault to another.
    /// FOR ONE-OFF TESTING PURPOSES ONLY.
    /// </summary
    //[TestMethod]
    public async Task EndToEndIntegration_Test()
    {
        // Migrate the certificates
        int rotationLifetime = RandomNumberGenerator.GetInt32(50, 100);
        CommandLineArgs["AzureKeyVault"] = TestSourceVault;
        CommandLineArgs["DestinationVaults"] = TestDestinationVault;
        CommandLineArgs["destination"] = TestSourceVault; // Source can target itself
        CommandLineArgs["LifetimeRotationPercentage"] = rotationLifetime.ToString();
        string responseFilePath = WriteCommandLineArgsToVarsFile();

        int exitCode = Migrator.CommandLine.Execute(
        [
            "migrate",
            $"@{responseFilePath}"
        ]);

        // Verify successful exit code
        Assert.AreEqual((int)ErrorCodes.None, exitCode);

        // Verify the certificates were actually migrated
        TokenCredential credential = new DefaultAzureCredential();
        CertificateClientOptions clientOptions = new()
        {
            Retry =
            {
                Delay= TimeSpan.FromSeconds(2),
                MaxDelay = TimeSpan.FromSeconds(16),
                MaxRetries = 5,
                Mode = RetryMode.Exponential
            }
        };

        // Verify the certificates were migrated to the destination vaults
        CertificateClient sourceClient = new(new Uri(TestSourceVault), credential, clientOptions);
        CertificateClient[] destinationClients =
        [
            new (new Uri(TestSourceVault), credential, clientOptions),
            new (new Uri(TestDestinationVault), credential, clientOptions)
        ];

        await VerifyDestinationVaultsAsync(
            sourceClient,
            destinationClients,
            rotationLifetime)
        .ConfigureAwait(false);
    }

    /// <summary>
    /// Test unsuccessful execution of the MergeCertificates when invalid AKVs are provided.
    /// </summary>
    [TestMethod]
    public void InvalidMigrateDestinationsFailure_Test()
    {
        // Test no merge destination provided
        string responseFilePath = WriteCommandLineArgsToVarsFile();
        int result = Migrator.CommandLine.Execute(
        [
            "migrate",
            $"@{responseFilePath}"
        ]);

        Assert.AreEqual(OptionsParser.ExitCode_MissingRequiredOption, result);
    }

    /// <summary>
    /// Test unsuccessful execution of the MergeCertificates when invalid lifetime rotation percentage is provided.
    /// </summary>
    [TestMethod]
    public void InvalidLifetimeFailure_Test()
    {
        CommandLineArgs["AzureKeyVault"] = FakeVaultUri.OriginalString;
        CommandLineArgs["DestinationVaults"] = FakeVaultUri.OriginalString;
        CommandLineArgs["LifetimeRotationPercentage"] = "0";
        string responseFilePath = WriteCommandLineArgsToVarsFile();
        int result = Migrator.CommandLine.Execute(
        [
            "migrate",
            $"@{responseFilePath}"
        ]);

        Assert.AreEqual((int)ErrorCodes.BadArguments, result);

        CommandLineArgs["LifetimeRotationPercentage"] = "5000";
        responseFilePath = WriteCommandLineArgsToVarsFile();
        result = Migrator.CommandLine.Execute(
        [
            "migrate",
            $"@{responseFilePath}"
        ]);

        Assert.AreEqual((int)ErrorCodes.BadArguments, result);
    }

    /// <summary>
    /// Test successful execution of Migrate command.
    /// </summary>
    [TestMethod]
    public async Task MigrateSuccess_Test()
    {
        // Setup Test Certificates
        CertificateClient sourceClient = GetMockCertificateClient(MockSourceKeyVaultCerts).Object;

        // Setup destination certificate storage
        List<X509Certificate2> dest1 = [];
        List<X509Certificate2> dest2 = [];

        // Setup the destination vaults
        CertificateClient[] destinationClients =
        [
            GetMockCertificateClient(dest1).Object,
            GetMockCertificateClient(dest2).Object,
        ];

        // Set the lifetime rotation percentage
        int lifetime = RandomNumberGenerator.GetInt32(50, 100);

        MigrateCommand migrateCommand = new(sourceClient, destinationClients)
        {
            FriendlyNameSuffix = TestGuid,
            LifetimeRotationPercentage = lifetime,
            SetFriendlyName = true,
            Verbose = true
        };

        int result = await migrateCommand.RunAsync();
        Assert.AreEqual((int)ErrorCodes.None, result);

        // Validate the destination vaults
        await VerifyDestinationVaultsAsync(sourceClient, destinationClients, lifetime).ConfigureAwait(false);
    }

    [TestMethod]
    public async Task MigrateSkipIntegratedCertSuccess_Test()
    {
        // Create a certificate with an integrated issuer, add it to the source vault
        string skippableCertSubject = "CN=IssuedbyIntegratedCA";
        X509Certificate2 skippableCert = CertificateRequestHelper.CreateRsaTestCertificate(skippableCertSubject)!;
        CertificatePolicy skippablePolicy = new(WellKnownIssuerNames.Unknown, skippableCertSubject);
        skippablePolicy.LifetimeActions.Add(new LifetimeAction(CertificatePolicyAction.AutoRenew));
        MockSourceKeyVaultCerts.Add(skippableCert);

        // Setup Test Certificates
        Mock<CertificateClient> sourceClientMock = GetMockCertificateClient(MockSourceKeyVaultCerts);
        CertificateClient sourceClient = sourceClientMock.Object;

        // Setup the GetCertificatePolicyAsync method to return a response
        MockResponse genericSuccessResponse = new((int)HttpStatusCode.OK, "200 OK");
        genericSuccessResponse.SetIsError(false);

        // Setup the GetCertificateAsync method to return a response
        sourceClientMock.Setup(c => c.GetCertificateAsync(skippableCertSubject, default))
            .ReturnsAsync((string name, CancellationToken token) =>
            {
                CertificateProperties prop = new(skippableCertSubject);

                Mock<Response<KeyVaultCertificateWithPolicy>> mockCertResponse = new();
                mockCertResponse.Setup(r => r.Value)
                    .Returns(() =>
                        CertificateModelFactory.KeyVaultCertificateWithPolicy(
                            prop,
                            null,
                            null,
                            skippableCert.Export(X509ContentType.Cert),
                            skippablePolicy));

                mockCertResponse.Setup(r => r.GetRawResponse()).Returns(genericSuccessResponse);
                return mockCertResponse.Object;
            }).Verifiable();

        // Setup destination certificate storage
        List<List<X509Certificate2>> destinationStorage = [[],[]];

        // Setup the destination vaults
        CertificateClient[] destinationClients =
            destinationStorage.Select(d => GetMockCertificateClient(d).Object).ToArray();

        // Set the lifetime rotation percentage
        int lifetime = RandomNumberGenerator.GetInt32(50, 100);

        MigrateCommand migrateCommand = new(sourceClient, destinationClients)
        {
            FriendlyNameSuffix = TestGuid,
            LifetimeRotationPercentage = lifetime,
            SetFriendlyName = true,
            Verbose = true
        };

        int result = await migrateCommand.RunAsync();
        Assert.AreEqual((int)ErrorCodes.None, result);

        // Validate the vaults
        sourceClientMock.Verify(
            c => c.GetCertificateAsync(skippableCertSubject, default),
            Times.Once);
        sourceClientMock.Verify(
            c => c.DownloadCertificateAsync(It.IsAny<DownloadCertificateOptions>(), default),
            Times.Exactly(MockSourceKeyVaultCerts.Count - 1));
        destinationStorage.ForEach(c =>
        {
            Assert.AreEqual(MockSourceKeyVaultCerts.Count - 1, c.Count);
            Assert.IsFalse(c.Exists(cert => cert.Subject.EqualsIgnoreCase(skippableCertSubject)));
        });

        // Validate the destination vaults
        await VerifyDestinationVaultsAsync(sourceClient, destinationClients, lifetime).ConfigureAwait(false);
    }

    [TestMethod]
    public async Task MigrateOnlyFilteredCertSuccess_Test()
    {
        // Create a certificate with an integrated issuer, add it to the source vault
        string filteredCertName = "CN=VerySpecialCert";
        X509Certificate2 filteredCert = CertificateRequestHelper.CreateRsaTestCertificate(filteredCertName)!;
        CertificatePolicy filteredCertPolicy = new(WellKnownIssuerNames.Unknown, filteredCertName);
        MockSourceKeyVaultCerts.Add(filteredCert);

        // Setup Test Certificates
        Mock<CertificateClient> sourceClientMock = GetMockCertificateClient(MockSourceKeyVaultCerts);
        CertificateClient sourceClient = sourceClientMock.Object;

        // Setup the GetCertificatePolicyAsync method to return a response
        MockResponse genericSuccessResponse = new((int)HttpStatusCode.OK, "200 OK");
        genericSuccessResponse.SetIsError(false);

        // Setup the GetCertificateAsync method to return a response
        sourceClientMock.Setup(c => c.GetCertificateAsync(filteredCertName, default))
            .ReturnsAsync((string name, CancellationToken token) =>
            {
                CertificateProperties prop = new(filteredCertName);

                Mock<Response<KeyVaultCertificateWithPolicy>> mockCertResponse = new();
                mockCertResponse.Setup(r => r.Value)
                    .Returns(() =>
                        CertificateModelFactory.KeyVaultCertificateWithPolicy(
                            prop,
                            null,
                            null,
                            filteredCert.Export(X509ContentType.Cert),
                            filteredCertPolicy));

                mockCertResponse.Setup(r => r.GetRawResponse()).Returns(genericSuccessResponse);
                return mockCertResponse.Object;
            }).Verifiable();

        // Setup destination certificate storage
        List<List<X509Certificate2>> destinationStorage = [[], []];

        // Setup the destination vaults
        CertificateClient[] destinationClients =
            destinationStorage.Select(d => GetMockCertificateClient(d).Object).ToArray();

        // Set the lifetime rotation percentage
        int lifetime = RandomNumberGenerator.GetInt32(50, 100);

        MigrateCommand migrateCommand = new(sourceClient, destinationClients)
        {
            FriendlyNameSuffix = TestGuid,
            LifetimeRotationPercentage = lifetime,
            SetFriendlyName = true,
            Verbose = true,
            CertificateNameFilter = filteredCertName
        };

        int result = await migrateCommand.RunAsync();
        Assert.AreEqual((int)ErrorCodes.None, result);

        // Validate the vaults
        sourceClientMock.Verify(
            c => c.GetCertificateAsync(filteredCertName, default),
            Times.Once);
        sourceClientMock.Verify(
            c => c.DownloadCertificateAsync(It.IsAny<DownloadCertificateOptions>(), default),
            Times.Once);
        destinationStorage.ForEach(c =>
        {
            Assert.AreEqual(1, c.Count);
            Assert.IsTrue(c.Exists(cert => cert.Subject.EqualsIgnoreCase(filteredCertName)));
        });

        // Validate the destination vaults
        await VerifyDestinationVaultsAsync(sourceClient, destinationClients, lifetime, filteredCertName).ConfigureAwait(false);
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
    /// Test utility to verify the destination vaults contain the migrated certificates.
    /// </summary>
    /// <param name="sourceClient"></param>
    /// <param name="destinationClients"></param>
    /// <param name="rotationLifeTime"></param>
    /// <returns></returns>
    private static async Task VerifyDestinationVaultsAsync(
        CertificateClient sourceClient,
        CertificateClient[] destinationClients,
        int? rotationLifeTime = null,
        string nameFilter = ".*")
    {
        // Iterate through the source certificates and verify they exist in the destination vaults
        await foreach (CertificateProperties sourceProp in sourceClient.GetPropertiesOfCertificatesAsync().ConfigureAwait(false))
        {
            // Get the source certificate and its properties
            KeyVaultCertificateWithPolicy sourceCert = await sourceClient.GetCertificateAsync(sourceProp.Name).ConfigureAwait(false);

            if (sourceCert.Policy.LifetimeActions.Any(a => a.Action == CertificatePolicyAction.AutoRenew)
                || !Regex.IsMatch(sourceCert.Name, nameFilter, RegexOptions.IgnoreCase))
            {
                continue;
            }

            X509Certificate2 sourceX509 = X509CertificateLoader.LoadCertificate(sourceCert.Cer);

            // Validate each destination certificate
            foreach (CertificateClient destinationClient in destinationClients)
            {
                // Verify the certificate exists in each of the destination vaults
                CertificatePolicy destCertPolicy = await destinationClient
                    .GetCertificatePolicyAsync(sourceCert.Name)
                    .ConfigureAwait(false);

                // KeyVaultCertificateWithPolicy (public key cert) does not contain
                // friendly name, so we need to download the certificate
                X509Certificate2 destX509 = await destinationClient
                    .DownloadCertificateAsync(
                        new DownloadCertificateOptions(sourceCert.Name)
                        {
                            KeyStorageFlags = X509KeyStorageFlags.EphemeralKeySet
                        })
                    .ConfigureAwait(false);

                // Ensure x509 looks as intended
                Assert.AreEqual(sourceX509.Thumbprint, destX509.Thumbprint, true);
                Assert.AreEqual($"{sourceProp.Name}-{TestGuid}", destX509.FriendlyName, true);

                // Validate rotation lifetime
                if (rotationLifeTime.HasValue)
                {
                    Assert.AreEqual(1, destCertPolicy.LifetimeActions.Count);
                    Assert.AreEqual(rotationLifeTime, destCertPolicy.LifetimeActions[0].LifetimePercentage);
                }
            }
        }
    }

    private static Mock<CertificateClient> GetMockCertificateClient(List<X509Certificate2> certs)
    {
        // Setup generic success response
        MockResponse genericSuccessResponse = new((int)HttpStatusCode.OK, "200 OK");
        genericSuccessResponse.SetIsError(false);

        // Setup certificate not found response and associated error details
        MockResponse certificateNotFoundResponse = new((int)HttpStatusCode.NotFound, MigrateCommand.CertificateNotFoundReasonPhrase);
        ResponseError responseError = new(MigrateCommand.CertificateNotFoundReasonPhrase, "Certificate Not Found.");
        IDictionary<string, string>? dictRef = It.IsAny<IDictionary<string, string>>();
        Mock<RequestFailedDetailsParser> mockErrorDetailsParser = new();
        mockErrorDetailsParser.Setup(p => p.TryParse(It.IsAny<Response>(), out responseError!, out dictRef))
            .Returns(true).Verifiable();
        RequestFailedException requestException =
            new(certificateNotFoundResponse, null, mockErrorDetailsParser.Object);

        // Setup the certificate client
        Mock<CertificateClient> mockCertificateClient = new();
        mockCertificateClient.Setup(c => c.VaultUri).Returns(FakeVaultUri).Verifiable();

        // Initialize certificate properties
        List<CertificateProperties> props =
        [..
            certs.Select(c =>
            {
                CertificateProperties prop =
                    CertificateModelFactory.CertificateProperties(
                        default,
                        c.Subject,
                        FakeVaultUri);

                prop.Enabled = true;
                return prop;
            })
        ];

        // Initialize certificate policies
        List<CertificatePolicy> policies =
            [.. props.Select(p => new CertificatePolicy(WellKnownIssuerNames.Unknown, p.Name))];

        // Setup the GetPropertiesOfCertificates method to return a response
        mockCertificateClient
            .Setup(c => c.GetPropertiesOfCertificatesAsync(false, default))
            .Returns(AsyncPageable<CertificateProperties>.FromPages([
                Page<CertificateProperties>.FromValues(
                    props,
                    null,
                    new Mock<Response>().Object)]))
            .Verifiable();

        // Setup the DownloadCertificateAsync method to return a response
        mockCertificateClient
            .Setup(c => c.DownloadCertificateAsync(
                It.IsAny<DownloadCertificateOptions>(),
                default))
            .ReturnsAsync((DownloadCertificateOptions downloadOptions, CancellationToken token) =>
            {
                Mock<Response<X509Certificate2>> mockCertResponse = new();
                mockCertResponse.Setup(r => r.Value)
                    .Returns(certs.FirstOrDefault(
                        (X509Certificate2 cert) => cert.Subject.EqualsIgnoreCase(downloadOptions.CertificateName)));
                mockCertResponse.Setup(r => r.GetRawResponse()).Returns(genericSuccessResponse);
                return mockCertResponse.Object;
            }).Verifiable();

        // Setup the GetCertificatePolicyAsync method to return a response
        mockCertificateClient.Setup(c => c.GetCertificatePolicyAsync(It.IsAny<string>(), default))
            .ReturnsAsync((string name, CancellationToken token) =>
            {
                Mock<Response<CertificatePolicy>> mockPolicyResponse = new();
                mockPolicyResponse.Setup(r => r.Value)
                    .Returns(policies.First(p => p.Subject.EqualsIgnoreCase(name)));
                mockPolicyResponse.Setup(r => r.GetRawResponse()).Returns(genericSuccessResponse);
                return mockPolicyResponse.Object;
            }).Verifiable();

        // Setup the ImportCertificateAsync method to return a response
        mockCertificateClient.Setup(c => c.ImportCertificateAsync(It.IsAny<ImportCertificateOptions>(), default))
            .ReturnsAsync((ImportCertificateOptions options, CancellationToken token) =>
            {
                Mock<Response<KeyVaultCertificateWithPolicy>> mockCertResponse = new();
                policies.Add(options.Policy);
                CertificateProperties prop = new(options.Name)
                {
                    Enabled = true
                };
                props.Add(prop);

                Pkcs12LoaderLimits limits = new()
                {
                    // Preserves the certificate alias, also known as the friendly name.
                    PreserveCertificateAlias = true
                };
                certs.Add(X509CertificateLoader.LoadPkcs12(options.Certificate, string.Empty, loaderLimits: limits));

                mockCertResponse.Setup(r => r.Value)
                    .Returns(CertificateModelFactory.KeyVaultCertificateWithPolicy(
                        prop,
                        null,
                        null,
                        options.Certificate,
                        options.Policy));

                mockCertResponse.Setup(r => r.GetRawResponse()).Returns(genericSuccessResponse);
                return mockCertResponse.Object;
            }).Verifiable();

        // Setup the GetCertificateAsync method to return a response
        mockCertificateClient.Setup(c => c.GetCertificateAsync(It.IsAny<string>(), default))
            .ReturnsAsync((string name, CancellationToken token) =>
            {
                CertificateProperties prop =
                    props.FirstOrDefault(p => p.Name.EqualsIgnoreCase(name)) ??
                    throw requestException;

                Mock<Response<KeyVaultCertificateWithPolicy>> mockCertResponse = new();
                mockCertResponse.Setup(r => r.Value)
                    .Returns(() =>
                        CertificateModelFactory.KeyVaultCertificateWithPolicy(
                            prop,
                            null,
                            null,
                            certs.First(c => c.Subject.EqualsIgnoreCase(name)).Export(X509ContentType.Cert),
                            policies.First(policy => policy.Subject.EqualsIgnoreCase(name)))

                    );

                mockCertResponse.Setup(r => r.GetRawResponse()).Returns(genericSuccessResponse);
                return mockCertResponse.Object;
            });

        // Return the mock certificate client with all needed setups
        return mockCertificateClient;
    }
}
