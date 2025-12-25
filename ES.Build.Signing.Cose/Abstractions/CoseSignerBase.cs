// <copyright file="CoseSignerBase.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

// Ignore Spelling: Esrp auth cose offline Json App Egw

namespace ES.Build.Signing.Cose.Abstractions;

using System;
using System.IO;
using CoseIndirectSignature;
using CoseSign1;
using CoseSign1.Abstractions.Exceptions;
using CoseSign1.Abstractions.Interfaces;
using CoseSign1.Extensions;
using CoseSign1.Interfaces;
using ES.Build.Signing.Cose;
using ES.Build.Signing.Cose.Exceptions;
using ES.Build.Signing.Cose.Interfaces;
using Microsoft.Extensions.Logging;

/// <summary>
/// Base class used for COSE signing payloads.
/// </summary>
public abstract class CoseSignerBase : ICoseSigner
{
    private const string EmptyPayloadBytesExceptionMessage =
        $"[{nameof(CoseSignerBase)}::{nameof(CoseSignIndirect)}]: " +
        $"Input payloadBytes is null or empty";

    private const string FailedToSignBitsExceptionMessage =
        $"[{nameof(CoseSignerBase)}::{nameof(CoseSignIndirect)}]: " +
        $"Failed to create signed bits";

    private const string InvalidStreamExceptionMessage =
        $"[{nameof(CoseSignerBase)}::{nameof(CoseSignIndirect)}]: " +
        $"Input payloadStream is null or non-seekable";

    private const string OneOrTheOtherPayloadExceptionMessage =
        $"[{nameof(CoseSignerBase)}::{nameof(CoseSignInternal)}]: " +
        $"Please provide either a byte[] or stream containing the payload, but not both";

    internal virtual IndirectSignatureFactory IndirectCoseFactory { get; set; } = new IndirectSignatureFactory();
    internal virtual ICoseSign1MessageFactory CoseMessageFactory { get; set; } = new CoseSign1MessageFactory();

    /// <summary>
    /// The key provider used to sign.
    /// </summary>
    internal abstract ICoseSigningKeyProvider SigningKeyProvider { get; }

    private bool DisposedValue;

    /// <inheritdoc />
    public SignResult CoseSignIndirect(
        string payloadFilePath,
        string contentType = "application/spdx+json",
        ILogger? logger = null,
        ICoseHeaderExtender? coseHeaderExtender = null,
        bool useCoseHashEnvelopeFormat = false)
        => CoseSignFileInternal(
            payloadFilePath, 
            contentType, 
            false, 
            logger, 
            coseHeaderExtender,
            useCoseHashEnvelopeFormat);

    /// <inheritdoc />
    public SignResult CoseSignIndirect(
        byte[] payloadBytes,
        string contentType = "application/spdx+json",
        ILogger? logger = null,
        ICoseHeaderExtender? coseHeaderExtender = null,
        bool useCoseHashEnvelopeFormat = false)
        => CoseSignBytesInternal(
            payloadBytes,
            contentType,
            false,
            logger,
            coseHeaderExtender,
            useCoseHashEnvelopeFormat);

    /// <inheritdoc />
    public SignResult CoseSignIndirect(
        Stream payloadStream,
        string contentType = "application/spdx+json",
        ILogger? logger = null,
        ICoseHeaderExtender? coseHeaderExtender = null,
        bool useCoseHashEnvelopeFormat = false)
        => CoseSignStreamInternal(
            payloadStream,
            contentType,
            false,
            logger,
            coseHeaderExtender,
            useCoseHashEnvelopeFormat);

    /// <inheritdoc />
    public SignResult CoseSignHash(
        byte[] hashBytes,
        string contentType = "application/spdx+json",
        ILogger? logger = null,
        ICoseHeaderExtender? coseHeaderExtender = null,
        bool useCoseHashEnvelopeFormat = false)
    {
        using var scope = logger?.BeginScope(nameof(CoseSignHash));

        Exception err;
        if (hashBytes == null || hashBytes.Length == 0)
        {
            err = new ArgumentNullException(nameof(hashBytes), EmptyPayloadBytesExceptionMessage);
            logger?.LogError(err, err.ToString());
            return new SignResult()
            {
                IsSuccess = false,
                Exception = err
            };
        }

        return CoseSignInternal(
            payloadBytes: hashBytes,
            contentType: contentType,
            payloadHashed: true,
            logger: logger,
            headerExtender: coseHeaderExtender,
            useCoseHashEnvelopeFormat: useCoseHashEnvelopeFormat);
    }

    /// <inheritdoc />
    public SignResult CoseSignHash(
        Stream hashStream,
        string contentType = "application/spdx+json",
        ILogger? logger = null,
        ICoseHeaderExtender? coseHeaderExtender = null,
        bool useCoseHashEnvelopeFormat = false)
    {
        using var scope = logger?.BeginScope(nameof(CoseSignHash));

        Exception err;
        if (hashStream.IsNullOrEmpty())
        {
            err = new ArgumentNullException(nameof(hashStream), InvalidStreamExceptionMessage);
            logger?.LogError(err, err.ToString());
            return new SignResult()
            {
                IsSuccess = false,
                Exception = err
            };
        }

        return CoseSignInternal(
            payloadStream: hashStream,
            contentType: contentType,
            payloadHashed: true,
            logger: logger,
            headerExtender: coseHeaderExtender,
            useCoseHashEnvelopeFormat: useCoseHashEnvelopeFormat);
    }

    /// <inheritdoc />
    public SignResult CoseSignDetached(
        string payloadFilePath,
        string contentType = "application/spdx+json",
        ILogger? logger = null,
        ICoseHeaderExtender? coseHeaderExtender = null)
        => CoseSignFileInternal(payloadFilePath, contentType, true, logger, coseHeaderExtender);

    /// <inheritdoc />
    public SignResult CoseSignDetached(
        byte[] payloadBytes,
        string contentType = "application/spdx+json",
        ILogger? logger = null,
        ICoseHeaderExtender? coseHeaderExtender = null)
        => CoseSignBytesInternal(payloadBytes, contentType, true, logger, coseHeaderExtender);

    /// <inheritdoc />
    public SignResult CoseSignDetached(
        Stream payloadStream,
        string contentType = "application/spdx+json",
        ILogger? logger = null,
        ICoseHeaderExtender? coseHeaderExtender = null)
        => CoseSignStreamInternal(payloadStream, contentType, true, logger, coseHeaderExtender);

    private SignResult CoseSignFileInternal(
        string payloadFilePath,
        string contentType = "application/spdx+json",
        bool detached = false,
        ILogger? logger = null,
        ICoseHeaderExtender? headerExtender = null,
        bool useCoseHashEnvelopeFormat = false)
    {
        using var scope = logger?.BeginScope(nameof(CoseSignFileInternal));

        Exception err;
        if (string.IsNullOrEmpty(payloadFilePath))
        {
            err = new ArgumentNullException(nameof(payloadFilePath));
            return new SignResult()
            {
                IsSuccess = false,
                Exception = err
            };
        }

        FileInfo payloadFile = new(payloadFilePath);

        if (!payloadFile.Exists)
        {
            string message = $"[{nameof(CoseSignerBase)}::{nameof(CoseSignIndirect)}]: Input payloadFile:{payloadFile.FullName} does not exist";
            err = new FileNotFoundException(message, payloadFile.FullName);
            logger?.LogError(err, err.ToString());
            return new SignResult()
            {
                IsSuccess = false,
                Exception = err
            };
        }

        string signAttemptMsg = $"Attempting to sign file at {payloadFile.FullName}";
        logger?.LogInformation(signAttemptMsg);

        // route to appropriate override based on size of file
        if (payloadFile.Length >= int.MaxValue)
        {
            using FileStream payloadFileStream = new(payloadFile.FullName, FileMode.Open, FileAccess.Read, FileShare.None);
            return CoseSignStreamInternal(payloadFileStream, contentType, detached, logger, headerExtender, useCoseHashEnvelopeFormat);
        }

        return CoseSignBytesInternal(File.ReadAllBytes(payloadFile.FullName), contentType, detached, logger, headerExtender, useCoseHashEnvelopeFormat);
    }

    private SignResult CoseSignBytesInternal(
        byte[] payloadBytes,
        string contentType = "application/spdx+json",
        bool detached = false,
        ILogger? logger = null,
        ICoseHeaderExtender? headerExtender = null,
        bool useCoseHashEnvelopeFormat = false)
    {
        using var scope = logger?.BeginScope(nameof(CoseSignBytesInternal));

        Exception err;
        if (payloadBytes == null || payloadBytes.Length == 0)
        {
            err = new ArgumentNullException(nameof(payloadBytes), EmptyPayloadBytesExceptionMessage);
            logger?.LogError(err, err.ToString());
            return new SignResult()
            {
                IsSuccess = false,
                Exception = err
            };
        }

        return CoseSignInternal(
            payloadBytes: payloadBytes,
            contentType: contentType,
            detached: detached,
            logger: logger,
            headerExtender: headerExtender,
            useCoseHashEnvelopeFormat: useCoseHashEnvelopeFormat);
    }

    private SignResult CoseSignStreamInternal(
        Stream payloadStream,
        string contentType = "application/spdx+json",
        bool detached = false,
        ILogger? logger = null,
        ICoseHeaderExtender? headerExtender = null,
        bool useCoseHashEnvelopeFormat = false)
    {
        using var scope = logger?.BeginScope(nameof(CoseSignStreamInternal));

        Exception err;
        if (payloadStream.IsNullOrEmpty())
        {
            err = new ArgumentNullException(nameof(payloadStream), InvalidStreamExceptionMessage);
            logger?.LogError(err, err.ToString());
            return new SignResult()
            {
                IsSuccess = false,
                Exception = err
            };
        }

        return CoseSignInternal(
            payloadStream: payloadStream,
            contentType: contentType,
            detached: detached,
            logger: logger,
            headerExtender: headerExtender,
            useCoseHashEnvelopeFormat: useCoseHashEnvelopeFormat);
    }

    /// <summary>
    /// COSE signs a payload from a byte[].
    /// </summary>
    /// <param name="payloadBytes">A byte array containing the payload bytes to sign</param>
    /// <param name="payloadStream">A stream containing the payload bytes to sign. Useful for payloads > 2GB, which cannot be represented as a byte[].</param>
    /// <param name="contentType">Content type of the payload.</param>
    /// <param name="payloadHashed">Whether or not the payload represents the hash of the desired payload</param>
    /// <param name="detached">When set, will sign as a detached signature (payload hash not embedded)</param>
    /// <param name="logger">An optional logger to use for logging</param>
    /// <param name="headerExtender">An optional COSE header extender to use for extending the COSE header</param>
    /// <param name="useCoseHashEnvelopeFormat">When set, will use CoseHashEnvelope format (new) rather than COSE_Hash_V (legacy) format.</param>
    /// <returns>A byte[] representing a COSE signature.</returns>
    private SignResult CoseSignInternal(
        byte[]? payloadBytes = null,
        Stream? payloadStream = null,
         string contentType = "application/spdx+json",
        bool payloadHashed = false,
        bool detached = false,
        ILogger? logger = null,
        ICoseHeaderExtender? headerExtender = null,
        bool useCoseHashEnvelopeFormat = false)
    {
        using var scope = logger?.BeginScope(nameof(CoseSignInternal));

        Exception err;
        if (payloadBytes == null && payloadStream == null ||
            payloadBytes != null && payloadStream != null)
        {
            err = new ArgumentException(OneOrTheOtherPayloadExceptionMessage);
            logger?.LogError(err, err.ToString());
            throw err;
        }

        // Keep track of stream position to reset after signing
        long? originalStreamPosition = payloadStream?.Position;

        try
        {
            ReadOnlyMemory<byte>? coseMessageBytes = null;

            // Sign stream payload
            if (payloadStream != null)
            {
                // Sign payload that is already hashed
                if (payloadHashed)
                {
                    coseMessageBytes = IndirectCoseFactory
                        .CreateIndirectSignatureBytesFromHash(
                            rawHash: payloadStream,
                            contentType: contentType,
                            signingKeyProvider: SigningKeyProvider,
                            signatureVersion:
                                useCoseHashEnvelopeFormat
                                    ? IndirectSignatureFactory.IndirectSignatureVersion.CoseHashEnvelope
#pragma warning disable CS0618 // Type or member is obsolete                                    
                                    : IndirectSignatureFactory.IndirectSignatureVersion.CoseHashV,
#pragma warning restore CS0618 // Type or member is obsolete
                            coseHeaderExtender: headerExtender);
                }
                // Sign raw (unhashed) payload
                else
                {
                    coseMessageBytes = detached
                        ? CoseMessageFactory.CreateCoseSign1MessageBytes( // Sign as regular detached signature
                            payload: payloadStream,
                            contentType: contentType,
                            signingKeyProvider: SigningKeyProvider,
                            embedPayload: false,
                            headerExtender: headerExtender)
                        : IndirectCoseFactory.CreateIndirectSignatureBytes( // Sign as indirect signature
                            payload: payloadStream,
                            contentType: contentType,
                            signingKeyProvider: SigningKeyProvider,
                            signatureVersion:
                                useCoseHashEnvelopeFormat
                                    ? IndirectSignatureFactory.IndirectSignatureVersion.CoseHashEnvelope
#pragma warning disable CS0618 // Type or member is obsolete                                    
                                    : IndirectSignatureFactory.IndirectSignatureVersion.CoseHashV,
#pragma warning restore CS0618 // Type or member is obsolete
                            coseHeaderExtender: headerExtender);
                }
            }
            // Sign byte[] payload that is already hashed
            else if (payloadBytes is not null)
            {
                if (payloadHashed)
                {

                    coseMessageBytes = IndirectCoseFactory
                        .CreateIndirectSignatureBytesFromHash(
                            rawHash: payloadBytes,
                            contentType: contentType,
                            signingKeyProvider: SigningKeyProvider,
                            signatureVersion:
                                useCoseHashEnvelopeFormat
                                    ? IndirectSignatureFactory.IndirectSignatureVersion.CoseHashEnvelope
#pragma warning disable CS0618 // Type or member is obsolete                                    
                                    : IndirectSignatureFactory.IndirectSignatureVersion.CoseHashV,
#pragma warning restore CS0618 // Type or member is obsolete
                            coseHeaderExtender: headerExtender);

                }
                // Sign raw (unhashed) payload
                else
                {
                    coseMessageBytes = detached
                        ? CoseMessageFactory.CreateCoseSign1MessageBytes( // Sign as regular detached signature
                            payload: payloadBytes,
                            contentType: contentType,
                            signingKeyProvider: SigningKeyProvider,
                            embedPayload: false,
                            headerExtender: headerExtender)
                        : IndirectCoseFactory.CreateIndirectSignatureBytes( // Sign as indirect signature
                            payload: payloadBytes,
                            contentType: contentType,
                            signingKeyProvider: SigningKeyProvider,
                            signatureVersion:
                                useCoseHashEnvelopeFormat
                                    ? IndirectSignatureFactory.IndirectSignatureVersion.CoseHashEnvelope
#pragma warning disable CS0618 // Type or member is obsolete                                    
                                    : IndirectSignatureFactory.IndirectSignatureVersion.CoseHashV,
#pragma warning restore CS0618 // Type or member is obsolete
                            coseHeaderExtender: headerExtender);
                }
            }

            if (coseMessageBytes is null || coseMessageBytes.Value.Length == 0)
            {
                err = new CoseSignerException(FailedToSignBitsExceptionMessage);
                logger?.LogError(err, err.ToString());
                throw err;
            }

            SignResult result = new(coseMessageBytes)
            {
                IsSuccess = true,
            };

            return result;
        }
        catch (CoseSigningException e)
        {
            string innerExceptionMsg = e.InnerException?.ToString() ?? "";
            err = new CoseSignerException(
                $"Unexpected exception from {nameof(CoseSign1)} with error: " +
                $"{e} and InnerException message: {innerExceptionMsg}", e);

            logger?.LogError(err, err.ToString());
            return new SignResult()
            {
                IsSuccess = false,
                Exception = err
            };
        }
        catch (Exception e)
        {
            logger?.LogError(e, e.ToString());
            return new SignResult()
            {
                IsSuccess = false,
                Exception = e
            };
        }
        finally
        {
            // Reset stream position to original value
            if (payloadStream != null && originalStreamPosition.HasValue)
            {
                payloadStream.Position = originalStreamPosition.Value;
            }
        }
    }

    /// <summary>
    /// Releases resources used by the <see cref="CoseSignerBase"/> class.
    /// </summary>
    /// <param name="disposing">True to release both managed and unmanaged resources;
    /// false to release only unmanaged resources.</param>
    protected virtual void Dispose(bool disposing)
    {
        if (!DisposedValue)
        {
            if (disposing)
            {
                // dispose managed state (managed objects)
                IndirectCoseFactory.Dispose();
            }
            // free unmanaged resources (unmanaged objects) and override finalizer
            // set large fields to null
            DisposedValue = true;
        }
    }

    /// <summary>
    /// Releases resources used by the <see cref="CoseSignerBase"/> class.
    /// </summary>
    public void Dispose()
    {
        // Do not change this code. Put cleanup code in 'Dispose(bool disposing)' method
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }
}