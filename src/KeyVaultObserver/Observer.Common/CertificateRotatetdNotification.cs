// ---------------------------------------------------------------------------
// <copyright file="CertificateRotatetdNotification.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ---------------------------------------------------------------------------

namespace Observer.Common;
public class CertificateRotatetdNotification : MessageBase
{
    /// <summary>
    /// The version of the update event 
    /// </summary>
    public override string Version => "1.0";

    /// <summary>
    /// The resource ID of the resource that wrote the event to the KV
    /// </summary>
    public string? ResourceId { get; set; }

    /// <summary>
    /// The operation that occurred on the certificate
    /// </summary>
    public string? OperationName { get; set; }

    /// <summary>
    /// The time that record of the event was created in the log analytics workspace
    /// </summary>
    public string? TimeGenerated { get; set; }

    /// <summary>
    /// The id used to retrieve the secret
    /// </summary>
    public string? SecretId { get; set; }

    /// <summary>
    /// The certificate name, not including 'CN='
    /// </summary>
    public string CertificateName => SecretId?.Split('/')[4] ?? "unknown";
}