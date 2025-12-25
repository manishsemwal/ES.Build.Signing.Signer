// <copyright file="SecretSpecification.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.SignCertInstaller.Library.Types;

using Newtonsoft.Json;

/// <summary>
/// Specifies the name of a Secret in key vault.
/// </summary>
/// <remarks>
/// Inherited by <see cref="FileWriteSecretSpecification"/>
/// </remarks>
public class SecretSpecification
{
    /// <summary>
    /// The name of the secret to load from key vault. Used for secrets that correspond to certificates in key vault.
    /// </summary>
    [JsonProperty]
    public virtual string? Name { get; set; }
}