// <copyright file="AuthConfigException.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace SigningContractsCommon;

/// <summary>
/// Common exception type for errors involving the auth json file in ICoseSigner
/// </summary>
public class AuthConfigException : Exception
{
    /// <summary>
    /// Creates a new <see cref="AuthConfigException"/>.
    /// </summary>
    public AuthConfigException() : base() { }

    /// <summary>
    /// Creates a new <see cref="AuthConfigException"/>.
    /// </summary>
    /// <param name="message">The intended message.</param>
    public AuthConfigException(string message) : base(message) { }

    /// <summary>
    /// Creates a new <see cref="AuthConfigException"/>.
    /// </summary>
    /// <param name="message">The intended message.</param>
    /// <param name="inner">The inner <see cref="Exception"/> which is the underlying cause for this exception.</param>
    public AuthConfigException(string message, Exception inner) : base(message, inner) { }
}

