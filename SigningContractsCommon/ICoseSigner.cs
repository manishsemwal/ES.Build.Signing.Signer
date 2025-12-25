// <copyright file="ICoseSigner.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

// Ignore Spelling: Cose Json auth offline App

namespace SigningContractsCommon; 
using System;
using System.Diagnostics.Tracing;
using System.IO;

/// <summary>
/// An interface for COSE signing.
/// </summary>
public interface ICoseSigner : IDisposable
{
    /// <summary>
    /// Used to initialize the signer based on provided ESRP-auth.json, and provided retry values
    /// </summary>
    /// <param name="authJsonPath">Path to auth.json which should contain information about how to authenticate with signing services</param>
    /// <param name="coseUsageScenario">The scenario that determines how the manifest should be signed</param>
    /// <param name="keyCode">The key code that should be use to sign. Replaces coseUsageScenario if set</param>
    /// <param name="offlineCerts">Attempt to use auth certs from system cert stores</param>
    /// <param name="maxRetries">The maximum number of retry attempts before giving up.</param>
    /// <param name="networkTimeout">The timeout applied to individual network operations. Must be >= 10 seconds</param>
    /// <param name="maxDelay">The maximum permissible delay between retry attempts when the service doesn't provide a Retry-After response header. Must be >= 1 second</param>
    /// <param name="sessionId">SessionId to use for App Insights Logging</param>
    /// <param name="disableAppInsights">Disables the logger from sending any events to ApplicationInsights</param>
    /// <param name="disableConsoleLogging">Disables the logger from sending any logs to console</param>
    /// <param name="logPath">If a log file path is specified, the logger will send log events to this file</param>
    /// <param name="connectionString">ApplicationInsights connection string to send telemetry to</param>
    /// <param name="azureLogLevel">The level of logs to emit from Azure sources</param>
    /// <exception cref="SignerInitializationException">The instance failed to initialize COSE signer</exception>
    public void Initialize(string authJsonPath,
                    string coseUsageScenario = "test",
                    string keyCode = null,
                    bool offlineCerts = true,
                    int maxRetries = 10,
                    TimeSpan? networkTimeout = null,
                    TimeSpan? maxDelay = null,
                    Guid sessionId = new Guid(),
                    bool disableAppInsights = false,
                    bool disableConsoleLogging = false,
                    string? logPath = null,
                    string? connectionString = null,
                    EventLevel azureLogLevel = EventLevel.Error);

    /// <summary>
    /// COSE signs a payload from a byte[].
    /// </summary>
    /// <param name="payloadBytes">A byte array containing the payload bytes to sign</param>
    /// <returns>A byte[] representing an indirect COSE signature.</returns>
    /// <exception cref="ArgumentNullException">The supplied payload is null or empty</exception>
    /// <exception cref="CoseSignerException">The signing provider encountered an error while attempting to sign</exception>
    public byte[] CoseSign(byte[] payloadBytes);

    /// <summary>
    /// COSE signs a payload from a stream.
    /// </summary>
    /// <param name="payloadStream">A stream containing the payload bytes to sign. Useful for payloads > 2GB, which cannot be represented as a byte[]</param>
    /// <returns>A byte[] representing an indirect COSE signature.</returns>
    /// <exception cref="ArgumentNullException">The supplied payload is null or empty</exception>
    /// <exception cref="CoseSignerException">The signing provider encountered an error while attempting to sign</exception>
    public byte[] CoseSign(Stream payloadStream);

    /// <summary>
    /// COSE signs a payload from a file path.
    /// </summary>
    /// <param name="payloadFilePath">Path to the payload to sign.</param>
    /// <returns>A byte[] representing an indirect COSE signature.</returns>
    /// <exception cref="ArgumentNullException">The supplied file path is null or empty</exception>
    /// <exception cref="FileNotFoundException">The supplied file path does not exist</exception>
    /// <exception cref="CoseSignerException">The signing provider encountered an error while attempting to sign</exception>
    public byte[] CoseSign(string payloadFilePath);

    /// <summary>
    /// COSE signs a payload from a raw hash.
    /// </summary>
    /// <param name="payloadHash">A byte[] containing the raw hash of the payload</param>
    /// <returns>A byte[] representing an indirect COSE signature.</returns>
    /// <exception cref="ArgumentNullException">The supplied payload is null or empty</exception>
    /// <exception cref="CoseSignerException">The signing provider encountered an error while attempting to sign</exception>
    public byte[] CoseSignHash(byte[] payloadHash);

    /// <summary>
    /// COSE signs a payload from a raw hash.
    /// </summary>
    /// <param name="streamHash">A stream containing the raw hash of the payload</param>
    /// <returns>A byte[] representing a detached COSE signature.</returns>
    /// <exception cref="ArgumentNullException">The supplied payload is null or empty</exception>
    /// <exception cref="CoseSignerException">The signing provider encountered an error while attempting to sign</exception>
    public byte[] CoseSignHash(Stream streamHash);

    /// <summary>
    /// COSE signs a payload from a byte[]. This signature will not have the payload hash included in the COSE header.
    /// </summary>
    /// <param name="payloadBytes">A byte array containing the payload bytes to sign</param>
    /// <returns>A byte[] representing a detached COSE signature.</returns>
    /// <exception cref="ArgumentNullException">The supplied payload is null or empty</exception>
    /// <exception cref="CoseSignerException">The signing provider encountered an error while attempting to sign</exception>
    public byte[] CoseSignLegacy(byte[] payloadBytes);

    /// <summary>
    /// COSE signs a payload from a stream. This signature will not have the payload hash included in the COSE header.
    /// </summary>
    /// <param name="payloadStream">A stream containing the payload bytes to sign. Useful for payloads > 2GB, which cannot be represented as a byte[]</param>
    /// <returns>A byte[] representing a detached COSE signature.</returns>
    /// <exception cref="ArgumentNullException">The supplied payload is null or empty</exception>
    /// <exception cref="CoseSignerException">The signing provider encountered an error while attempting to sign</exception>
    public byte[] CoseSignLegacy(Stream payloadStream);

    /// <summary>
    /// COSE signs a payload from a file path. This signature will not have the payload hash included in the COSE header.
    /// </summary>
    /// <param name="payloadFilePath">Path to the payload to sign.</param>
    /// <returns>A byte[] representing a detached COSE signature.</returns>
    /// <exception cref="ArgumentNullException">The supplied file path is null or empty</exception>
    /// <exception cref="FileNotFoundException">The supplied file path does not exist</exception>
    /// <exception cref="CoseSignerException">The signing provider encountered an error while attempting to sign</exception>
    public byte[] CoseSignLegacy(string payloadFilePath);
}