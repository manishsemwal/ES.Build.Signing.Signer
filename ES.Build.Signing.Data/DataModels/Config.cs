// <copyright file="Config.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Data.DataModels;

/// <summary>
/// Class used to serialize the configuration
/// </summary>
public sealed class Config
{
    /// <summary>
    /// Gets or sets the app data folder
    /// </summary>
    public string? AppDataFolder { get; set; }

    /// <summary>
    /// Gets or sets the certificate cache folder
    /// </summary>
    public string? CertificateCacheFolder { get; set; }

    /// <summary>
    /// Gets or sets the ESRP API base uri
    /// </summary>
    public string? EsrpApiBaseUri { get; set; }

    /// <summary>
    /// Gets or sets the ESRP session timeout in seconds
    /// </summary>
    public int EsrpSessionTimeoutInSec { get; set; }

    /// <summary>
    /// Gets or sets whether to exit on flagged file
    /// </summary>
    public bool ExitOnFlaggedFile { get; set; }

    /// <summary>
    /// Gets or sets whether to retry
    /// </summary>
    public bool ExponentialFirstFastRetry { get; set; }

    /// <summary>
    /// Gets or sets the retry count
    /// </summary>
    public int ExponentialRetryCount { get; set; }

    /// <summary>
    /// Gets or sets the retry min back off
    /// </summary>
    public string? ExponentialRetryMinBackOff { get; set; }

    /// <summary>
    /// Gets or sets the retry max back off
    /// </summary>
    public string? ExponentialRetryMaxBackOff { get; set; }

    /// <summary>
    /// Gets or sets the retry delta back off
    /// </summary>
    public string? ExponentialRetryDeltaBackOff { get; set; }

    /// <summary>
    /// Gets or sets the flagged file client wait timeout
    /// </summary>
    public string? FlaggedFileClientWaitTimeout { get; set; }

    /// <summary>
    /// Gets or sets the max degree of parallelism
    /// </summary>
    public int MaxDegreeOfParallelism { get; set; }

    /// <summary>
    /// Gets or sets the min thread pool threads
    /// </summary>
    public int MinThreadPoolThreads { get; set; }

    /// <summary>
    /// Gets or sets the parallel operations in file upload download
    /// </summary>
    public string? ParallelOperationsInFileUploadDownload { get; set; }

    /// <summary>
    /// Gets or sets the versions
    /// </summary>
    public string? Version { get; set; }

    /// <summary>
    /// Deserialize the JSON
    /// </summary>
    /// <param name="contents">The string json contents to deserialize</param>
    /// <returns>The [Config] object if parsed; otherwise null</returns>
    public static Config? Deserialize(string contents)
    {
        return JsonSerializer.Deserialize<Config>(contents, Constants.DefaultJsonSerializerOptions);
    }
}