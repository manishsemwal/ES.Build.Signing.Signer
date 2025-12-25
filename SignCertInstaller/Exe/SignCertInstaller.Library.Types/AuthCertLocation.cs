// <copyright file="AuthCertLocation.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.SignCertInstaller.Library.Types;

using System.Security.Cryptography.X509Certificates;
using Newtonsoft.Json;

/// <summary>
/// Contains the information about where the auth cert store location could be
/// </summary>
public sealed class AuthCertLocation
{
    /// <summary>
    /// Gets or sets the store name of where the auth cert is located.
    /// </summary>
    [JsonProperty]
    public string? AuthCertStoreName { get; set; }

    /// <summary>
    /// Gets or sets the store location of where the auth cert is located.
    /// </summary>
    [JsonProperty]
    public StoreLocation? AuthCertStoreLocation { get; set; }
}
