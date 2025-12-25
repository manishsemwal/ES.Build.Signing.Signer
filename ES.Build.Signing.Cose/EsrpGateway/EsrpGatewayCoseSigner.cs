// <copyright file="EsrpGatewayCoseSigner.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

// Ignore Spelling: Esrp auth cose offline Json App Egw

namespace ES.Build.Signing.Cose.EsrpGateway;

using System;
using CoseSign1.Abstractions.Interfaces;
using CoseSign1.Esrp;
using ES.Build.Signing.Cose.Abstractions;
using ESRP.Gateway.Client;
using ESRP.Gateway.Client.Abstractions.Model;
using Microsoft.Extensions.Logging;

/// <summary>
/// Class used to sign manifests using ESRPGatewayClient.
/// </summary>
public class EsrpGatewayCoseSigner : CoseSignerBase
{
    /// <summary>
    /// Initializes a new instance of the <see cref="EsrpGatewayCoseSigner"/> class.
    /// </summary>
    /// <param name="client"></param>
    /// <param name="keyCode"></param>
    /// <param name="logger"></param>
    public EsrpGatewayCoseSigner(EsrpGatewayClient client, KeyCode keyCode, ILogger? logger = null) 
    {
        using var scope = logger?.BeginScope(nameof(EsrpGatewayCoseSigner));

        Exception err;
        ICoseSigningKeyProvider keyProvider;
        string keyCodeMsg = "";

        if (keyCode is null)
        {
            err = new ArgumentException("A non-null key code must be provided.", nameof(keyCode));
            logger?.LogError(err, err.ToString());
            throw err;
        }

        keyProvider = new EsrpCoseSigningKeyProvider(
            client: client,
            keyCode: keyCode);

        keyCodeMsg = $"key code: {keyCode}";

        logger?.LogInformation($"Created ESRP signing key provider for {keyCodeMsg}");

        SigningKeyProvider = keyProvider;
    }

    internal override ICoseSigningKeyProvider SigningKeyProvider { get; }
}