// <copyright file="ICoseSigner.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

// Ignore Spelling: Cose Json auth offline App

namespace ES.Build.Signing.Cose.Interfaces;
using System;
using System.IO;
using CoseSign1.Abstractions.Interfaces;
using ES.Build.Signing.Cose;
using ES.Build.Signing.Cose.Exceptions;
using Microsoft.Extensions.Logging;

/// <summary>
/// An interface for COSE signing.
/// </summary>
public interface ICoseSigner
{
    /// <summary>
    /// COSE signs a payload from a byte[].
    /// </summary>
    /// <param name="payloadBytes">A byte array containing the payload bytes to sign</param>
    /// <param name="contentType">The content type of the payload, defaults to "application/spdx+json"</param>
    /// <param name="logger">An optional logger to use for logging</param>
    /// <param name="coseHeaderExtender">An optional COSE header extender to use for extending the COSE header</param>
    /// <param name="useCoseHashEnvelopeFormat">If true, the COSE signature will be in the CoseHashEnvelope (new) format rather than CoseHash_V (legacy) format.</param>
    /// <returns>A byte[] representing an indirect COSE signature.</returns>
    /// <exception cref="ArgumentNullException">The supplied payload is null or empty</exception>
    /// <exception cref="CoseSignerException">The signing provider encountered an error while attempting to sign</exception>
    public SignResult CoseSignIndirect(
        byte[] payloadBytes,
        string contentType = "application/spdx+json",
        ILogger? logger = null,
        ICoseHeaderExtender? coseHeaderExtender = null,
        bool useCoseHashEnvelopeFormat = false);

    /// <summary>
    /// COSE signs a payload from a stream.
    /// </summary>
    /// <param name="payloadStream">A stream containing the payload bytes to sign. Useful for payloads > 2GB, which cannot be represented as a byte[]</param>
    /// <param name="contentType">The content type of the payload, defaults to "application/spdx+json"</param>
    /// <param name="logger">An optional logger to use for logging</param>
    /// <param name="coseHeaderExtender">An optional COSE header extender to use for extending the COSE header</param>
    /// <param name="useCoseHashEnvelopeFormat">If true, the COSE signature will be in the CoseHashEnvelope (new) format rather than CoseHash_V (legacy) format.</param>
    /// <returns>A byte[] representing an indirect COSE signature.</returns>
    /// <exception cref="ArgumentNullException">The supplied payload is null or empty</exception>
    /// <exception cref="CoseSignerException">The signing provider encountered an error while attempting to sign</exception>
    public SignResult CoseSignIndirect(
        Stream payloadStream,
        string contentType = "application/spdx+json",
        ILogger? logger = null,
        ICoseHeaderExtender? coseHeaderExtender = null,
        bool useCoseHashEnvelopeFormat = false);

    /// <summary>
    /// COSE signs a payload from a file path.
    /// </summary>
    /// <param name="payloadFilePath">Path to the payload to sign.</param>
    /// <param name="contentType">The content type of the payload, defaults to "application/spdx+json"</param>
    /// <param name="logger">An optional logger to use for logging</param>
    /// <param name="coseHeaderExtender">An optional COSE header extender to use for extending the COSE header</param>
    /// <param name="useCoseHashEnvelopeFormat">If true, the COSE signature will be in the CoseHashEnvelope (new) format rather than CoseHash_V (legacy) format.</param>
    /// <returns>A byte[] representing an indirect COSE signature.</returns>
    /// <exception cref="ArgumentNullException">The supplied file path is null or empty</exception>
    /// <exception cref="FileNotFoundException">The supplied file path does not exist</exception>
    /// <exception cref="CoseSignerException">The signing provider encountered an error while attempting to sign</exception>
    public SignResult CoseSignIndirect(
        string payloadFilePath,
        string contentType = "application/spdx+json",
        ILogger? logger = null,
        ICoseHeaderExtender? coseHeaderExtender = null,
        bool useCoseHashEnvelopeFormat = false);

    /// <summary>
    /// COSE signs a payload from a raw hash.
    /// </summary>
    /// <param name="payloadHash">A byte[] containing the raw hash of the payload</param>
    /// <param name="contentType">The content type of the payload, defaults to "application/spdx+json"</param>
    /// <param name="logger">An optional logger to use for logging</param>
    /// <param name="coseHeaderExtender">An optional COSE header extender to use for extending the COSE header</param>
    /// <param name="useCoseHashEnvelopeFormat">If true, the COSE signature will be in the CoseHashEnvelope (new) format rather than CoseHash_V (legacy) format.</param>
    /// <returns>A byte[] representing an indirect COSE signature.</returns>
    /// <exception cref="ArgumentNullException">The supplied payload is null or empty</exception>
    /// <exception cref="CoseSignerException">The signing provider encountered an error while attempting to sign</exception>
    public SignResult CoseSignHash(
        byte[] payloadHash,
        string contentType = "application/spdx+json",
        ILogger? logger = null,
        ICoseHeaderExtender? coseHeaderExtender = null,
        bool useCoseHashEnvelopeFormat = false);

    /// <summary>
    /// COSE signs a payload from a raw hash.
    /// </summary>
    /// <param name="streamHash">A stream containing the raw hash of the payload</param>
    /// <param name="contentType">The content type of the payload, defaults to "application/spdx+json"</param>
    /// <param name="logger">An optional logger to use for logging</param>
    /// <param name="coseHeaderExtender">An optional COSE header extender to use for extending the COSE header</param>
    /// <param name="useCoseHashEnvelopeFormat">If true, the COSE signature will be in the CoseHashEnvelope (new) format rather than CoseHash_V (legacy) format.</param>
    /// <returns>A byte[] representing a detached COSE signature.</returns>
    /// <exception cref="ArgumentNullException">The supplied payload is null or empty</exception>
    /// <exception cref="CoseSignerException">The signing provider encountered an error while attempting to sign</exception>
    public SignResult CoseSignHash(
        Stream streamHash,
        string contentType = "application/spdx+json",
        ILogger? logger = null,
        ICoseHeaderExtender? coseHeaderExtender = null,
        bool useCoseHashEnvelopeFormat = false);

    /// <summary>
    /// COSE signs a payload from a byte[]. This signature will not have the payload hash included in the COSE header.
    /// </summary>
    /// <param name="payloadBytes">A byte array containing the payload bytes to sign</param>
    /// <param name="contentType">The content type of the payload, defaults to "application/spdx+json"</param>
    /// <param name="logger">An optional logger to use for logging</param>
    /// <param name="coseHeaderExtender">An optional COSE header extender to use for extending the COSE header</param>
    /// <returns>A byte[] representing a detached COSE signature.</returns>
    /// <exception cref="ArgumentNullException">The supplied payload is null or empty</exception>
    /// <exception cref="CoseSignerException">The signing provider encountered an error while attempting to sign</exception>
    public SignResult CoseSignDetached(
        byte[] payloadBytes,
        string contentType = "application/spdx+json",
        ILogger? logger = null,
        ICoseHeaderExtender? coseHeaderExtender = null);

    /// <summary>
    /// COSE signs a payload from a stream. This signature will not have the payload hash included in the COSE header.
    /// </summary>
    /// <param name="payloadStream">A stream containing the payload bytes to sign. Useful for payloads > 2GB, which cannot be represented as a byte[]</param>
    /// <param name="contentType">The content type of the payload, defaults to "application/spdx+json"</param>
    /// <param name="logger">An optional logger to use for logging</param>
    /// <param name="coseHeaderExtender">An optional COSE header extender to use for extending the COSE header</param>
    /// <returns>A byte[] representing a detached COSE signature.</returns>
    /// <exception cref="ArgumentNullException">The supplied payload is null or empty</exception>
    /// <exception cref="CoseSignerException">The signing provider encountered an error while attempting to sign</exception>
    public SignResult CoseSignDetached(
        Stream payloadStream,
        string contentType = "application/spdx+json",
        ILogger? logger = null,
        ICoseHeaderExtender? coseHeaderExtender = null);

    /// <summary>
    /// COSE signs a payload from a file path. This signature will not have the payload hash included in the COSE header.
    /// </summary>
    /// <param name="payloadFilePath">Path to the payload to sign.</param>
    /// <param name="contentType">The content type of the payload, defaults to "application/spdx+json"</param>
    /// <param name="logger">An optional logger to use for logging</param>
    /// <param name="coseHeaderExtender">An optional COSE header extender to use for extending the COSE header</param>
    /// <returns>A byte[] representing a detached COSE signature.</returns>
    /// <exception cref="ArgumentNullException">The supplied file path is null or empty</exception>
    /// <exception cref="FileNotFoundException">The supplied file path does not exist</exception>
    /// <exception cref="CoseSignerException">The signing provider encountered an error while attempting to sign</exception>
    public SignResult CoseSignDetached(
        string payloadFilePath,
        string contentType = "application/spdx+json",
        ILogger? logger = null,
        ICoseHeaderExtender? coseHeaderExtender = null);
}