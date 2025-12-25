// <copyright file="EsrpGatewayCoseSignerTests.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

using System.Collections.Concurrent;
using System.Diagnostics.Tracing;
using System.Security.Cryptography.X509Certificates;
using Azure.Core;
using Azure.Core.Diagnostics;
using Azure.Identity;
using Azure.Security.KeyVault.Certificates;
using ES.Build.Signing.Cose.EsrpGateway;
using ESRP.Gateway.Client;
using ESRP.Gateway.Client.Abstractions.Model;
using ESRP.Gateway.Client.Azure;
using ES.Build.TestExtensions;

namespace ES.Build.Signing.Cose.Tests;

[PipelineTestClass]
public class EsrpGatewayCoseSignerTests : CoseSignerBaseTests
{
    private static readonly string AdoAccessTokenEnvVar = "ADO_PIPELINE_ACCESSTOKEN"; //Environment variable name for the ADO pipeline access token
    private static readonly string AdoEnvVar = "SYSTEM_DEFINITIONID";
    private static readonly string KeyVaultServicePrincipalClientId = "3df4f6f3-62e9-412d-8ad5-69ddd67dfbe7"; // The Entra ID associated with the service principal used to access the key vault
    private static readonly string AkvReqCertificateName = "7b27c433-96bb-4f79-ac50-9d7b8b604fba-rsc"; // The name of the request certificate in the key vault
    private static readonly string EsrpClientId = "7b27c433-96bb-4f79-ac50-9d7b8b604fba"; // The client ID associated with the ESRP registration
    private static readonly string EsrpServiceConnectionId = "681a7d52-c9be-4bd5-8f6c-4e2b9110731b"; // The ID of the service connection used to authenticate to ESRP
    private static readonly string EsrpServicePrincipalClientId = "1c88d805-2d5a-4575-9ea8-a2da0e2ffd1e"; // The Entra ID associated with the service principal used to access ESRP
    private static readonly string KeyVaultServiceConnectionId = "76921673-8c1e-44ac-ae57-b9080c9817d4"; // The ID of the service connection used to authenticate to the key vault
    private static readonly string TenantId = "975f013f-7f24-47e8-a7d3-abc4752bf346"; // The tenant ID associated with the ESRP service principal
    private static readonly string TestContentDirName = "TestContent";
    private static readonly string TestKeyCode = "CP-230072";
    private static readonly string TestRootCertName = "Microsoft_Testing_Root_Certificate_Authority_2010.cer";


    private static readonly Uri TestVaultUri = new(@"https://pmees-adoci-kv1.vault.azure.net/");
    private static AzureEventSourceListener? Listener = null;

    [ClassInitialize]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "IDE0060:Remove unused parameter", Justification = "<Pending>")]
    public static void ClassSetup(TestContext context)
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(AdoEnvVar)))
        {
            return;
        }

        // Get the known test root certificate
        string OutputPath = Path.GetDirectoryName(Environment.ProcessPath);
        string TestContentPath = Path.Combine(OutputPath, TestContentDirName);
        string RootCertPath = Path.Combine(TestContentPath, TestRootCertName);
        TrustRoot = X509CertificateLoader.LoadCertificateFromFile(RootCertPath);

        LogQueue = new();
        LogQueue = new ConcurrentQueue<string>();
        Listener = new AzureEventSourceListener((eventData, text) =>
        {
            LogQueue.Enqueue($"[{eventData?.EventSource?.Name}] {text}");
        }, EventLevel.Verbose);

        CertificateClient reqCertClient;
        TokenCredential esrpCred;

        (esrpCred, reqCertClient) = GetEsrpCredentials();

        // Setup request certificate provider
        AzureKeyVaultClientCertificateProvider reqCertProvider = new(reqCertClient, AkvReqCertificateName);

        // Create the ESRP client and the COSE signer
        EsrpGatewayClient client = new(esrpCred, new EsrpGatewayClientOptions(EsrpClientId, reqCertProvider));
        Instance = new EsrpGatewayCoseSigner(client, KeyCode.FromString(TestKeyCode));
    }

    /// <summary>
    /// Returns a credential used to authenticate to the ESRP service principal and a certificate client used to retrieve the request certificate.
    /// </summary>
    /// <returns></returns>
    private static (TokenCredential, CertificateClient) GetEsrpCredentials()
    {
        string? adoAccessToken = Environment.GetEnvironmentVariable(AdoAccessTokenEnvVar);

        // In this case, we are running in an Azure DevOps pipeline, so we can use an FIC service connection
        // to authenticate to AKV instead of the default azure credential.
        AzurePipelinesCredential pipelineCred = new(
            TenantId,
            KeyVaultServicePrincipalClientId,
            KeyVaultServiceConnectionId,
            adoAccessToken);

        // Setup the AKV client to retrieve the request certificate. The service connection
        // identity will need to have access to the AKV to retrieve the request certificate.
        CertificateClient certClient = new(TestVaultUri, pipelineCred);

        // Use a service connection with an FIC to authenticate to ESRP
        AzurePipelinesCredential esrpCred = new(
            TenantId,
            EsrpServicePrincipalClientId,
            EsrpServiceConnectionId,
            adoAccessToken);

        return (esrpCred, certClient);
    }

    [ClassCleanup]
    public static void ClassCleanup()
    {
        Listener?.Dispose();
    }
}
