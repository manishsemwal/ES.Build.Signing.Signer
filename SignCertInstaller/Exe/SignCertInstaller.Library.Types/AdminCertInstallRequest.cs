// <copyright file="AdminCertInstallRequest.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.SignCertInstaller.Library.Types;

using Microsoft.Internal.Windows.Tools.Utilities.Certificates.Implementations;
using System.Security.Cryptography.X509Certificates;

public sealed class AdminCertInstallRequest
{
    /// <summary>
    /// Base64-encoded certificates (DER or PFX). Intended for root/intermediate only; do not pass leaf certificates or private keys.
    /// </summary>
    /// <remarks>
    /// Security note: installing leaf/private-key material via this helper would bypass normal protections and is not supported.
    /// Callers should only populate this with trust anchors that require elevation.
    /// </remarks>
    public Dictionary<string, string> CertificatesBase64 { get; set; } = [];

    /// <summary>
    /// Gets or sets whether certificates should be exportable
    /// </summary>
    public bool Exportable { get; set; }

    /// <summary>
    /// Gets or sets the certificate store name
    /// </summary>
    public string StoreName { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the store location
    /// </summary>
    public StoreLocation StoreLocation { get; set; }

    /// <summary>
    /// Gets or sets the match criteria
    /// </summary>
    public CertMatchCriteria Criteria { get; set; }

    /// <summary>
    /// Gets or sets the certificate action
    /// </summary>
    public CertAction Action { get; set; }

    /// <summary>
    /// Gets or sets whether this is a WhatIf operation
    /// </summary>
    public bool WhatIf { get; set; }
}
