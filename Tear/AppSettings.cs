// <copyright file="AppSettings.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>


public sealed class AppSettings
{
    /// <summary>
    /// Gets the Embedded file path for Flight signing type.
    /// </summary>
    public string FlightPolicyFilePath { get; } = "Policy.esrpclient_digest_policy.xml";

    /// <summary>
    /// Gets the Embedded file path for Production signing type.
    /// </summary>
    public string ProductionPolicyFilePath { get; } = "Policy.windows_signing_policy.xml";

    /// <summary>
    /// Gets the Embedded file path for PreProduction signing type.
    /// </summary>
    public string PreProductionPolicyFilePath { get; } = "Policy.windows_signing_policy.xml";

    /// <summary>
    /// Gets the Embedded file path for Test signing type.
    /// </summary>
    public string TestPolicyFilePath { get; } = "Policy.esrpclient_dev_policy.xml";
}
