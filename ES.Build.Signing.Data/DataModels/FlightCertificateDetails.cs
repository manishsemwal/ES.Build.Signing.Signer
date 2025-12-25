// <copyright file="FlightCertificateDetails.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Data.DataModels;

public sealed class FlightCertificateDetails
{
    /// <summary>
    /// Gets or sets if the certificate generates p7 files
    /// </summary>
    public bool GenerateP7 { get; set; }

    /// <summary>
    /// Gets or sets the SignTool.exe command arguments.
    /// </summary>
    public string? SignToolCommandArguments { get; set; }
}