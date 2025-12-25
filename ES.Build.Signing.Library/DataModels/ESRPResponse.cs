// <copyright file="ESRPResponse.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Library;

/// <summary>
/// Used to store the ESRPResponse data
/// </summary>
public class ESRPResponse
{
    /// <summary>
    /// Gets or sets the ESRPResponse errors
    /// </summary>
    public List<KVP> Errors { get; set; } = [];

    /// <summary>
    /// Gets or sets the ESRPResponse ErrorCode
    /// </summary>
    public string? ErrorCode { get; set; }

    /// <summary>
    /// Gets or sets the ESRPResponse File that was attempted to be signed
    /// </summary>
    public string? File { get; set; }

    /// <summary>
    /// Gets or sets the ESRPResponse File hash
    /// </summary>
    public string? FileHash { get; set; }

    /// <summary>
    /// Gets or sets the ESRPResponse FileSizeInBytes
    /// </summary>
    public string? FileSizeInBytes { get; set; }

    /// <summary>
    /// Gets or sets the ESRPResponse OperationId which is used to
    /// correlate events in the ESRP service database
    /// </summary>
    public string? OperationId { get; set; }

    /// <summary>
    /// Gets or sets the ESRPResponse SessionGuid
    /// </summary>
    public string? SessionGuid { get; set; }

    /// <summary>
    /// Gets or sets the ESRPResponse StatusCode
    /// </summary>
    public string? StatusCode { get; set; }

    /// <summary>
    /// Converts ESRPResponse to KVP used for logging to telemetry
    /// </summary>
    /// <returns>The KVP</returns>
    public KVP[] ToKVP()
    {
        const string DefaultValue = "Unknown";

        List<KVP> kvpCollection =
        [
            new KVP($"{nameof(ESRPResponse)}{nameof(ErrorCode)}", ErrorCode ?? DefaultValue),
            new KVP($"{nameof(ESRPResponse)}{nameof(File)}", File ?? DefaultValue),
            new KVP($"{nameof(ESRPResponse)}{nameof(FileHash)}", FileHash ?? DefaultValue),
            new KVP($"{nameof(ESRPResponse)}{nameof(FileSizeInBytes)}", FileSizeInBytes ?? DefaultValue),
            new KVP($"{nameof(ESRPResponse)}{nameof(OperationId)}", OperationId ?? DefaultValue),
            new KVP($"{nameof(ESRPResponse)}{nameof(SessionGuid)}", SessionGuid ?? DefaultValue),
            new KVP($"{nameof(ESRPResponse)}{nameof(StatusCode)}", StatusCode ?? DefaultValue),
        ];

        Errors.ForEach(f => kvpCollection.Add(f));

        return [.. kvpCollection];
    }
}