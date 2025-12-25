// <copyright file="IPollyPolicies.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.SignCertInstaller.Interfaces;

using Polly;

/// <summary>
/// A way to provide default polly policies
/// </summary>
public interface IPollyPolicies
{
    /// <summary>
    /// Gets the policy by name
    /// </summary>
    /// <typeparam name="TPolicy">The policy type to retrieve</typeparam>
    /// <param name="key">The policy name</param>
    /// <returns>The policy</returns>
#pragma warning disable CA1716 // Identifiers should not match keywords
    public TPolicy Get<TPolicy>(string? key) where TPolicy : IsPolicy;
#pragma warning restore CA1716 // Identifiers should not match keywords
}