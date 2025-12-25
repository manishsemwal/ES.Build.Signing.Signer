// <copyright file="TokenState.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.SignCertInstaller.Library.Types;

/// <summary>
/// A return code type that indicates why or why not the token is fresh
/// </summary>
public enum TokenState
{
    /// <summary>
    /// The token is valid, certs do not need to be installed.
    /// </summary>
    Fresh,

    // the remainder of these require certs to be reinstalled

    /// <summary>
    /// The last update uri is not in the install scenario.
    /// </summary>
    NoLastUpdateUri,

    /// <summary>
    /// A token wasn't found on disk.
    /// </summary>
    NotFound,

    /// <summary>
    /// The token version does not match the token version in code.
    /// </summary>
    MismatchedVersion,

    /// <summary>
    /// The destination URI is different than what is in the token.
    /// </summary>
    UriChanged,

    /// <summary>
    /// The last update URI failed to return a token
    /// </summary>
    FailedToGetLastUpdateTime,

    /// <summary>
    /// The token time is older than the URI time, meaning an update is required.
    /// </summary>
    Stale,

    /// <summary>
    /// The thumbprints in the token file are null or empty
    /// </summary>
    ThumbprintsEmptyOrNull,

    /// <summary>
    /// Certificates specified in the token are missing from the local store
    /// </summary>
    CertificatesMissingFromStore
}
