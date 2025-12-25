// <copyright file="SignCertInstallerException.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.SignCertInstaller.Library.Types;

using System;

/// <summary>
/// Exception type for SignCertInstaller application
/// </summary>
public sealed class SignCertInstallerException : Exception
{
    /// <nodoc/>
    public SignCertInstallerException()
    {
    }

    /// <nodoc/>
    public SignCertInstallerException(string message)
        : base(message)
    {
    }

    /// <nodoc/>
    public SignCertInstallerException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
