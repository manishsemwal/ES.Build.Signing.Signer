// <copyright file="AppSettingsReadException.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.SignCertInstaller.Library.Types;

using System;

/// <summary>
/// An exception for issues with the AppSettings.json file
/// </summary>
public sealed class AppSettingsReadException : Exception
{
    /// <summary>
    /// The path to the appsettings.json file that was unsuccessfully read
    /// </summary>
    public string? AppSettingsFilePath { get; private set; }

    /// <summary>
    /// Initializes a new instance of the <see cref="AppSettingsReadException"/> class.
    /// </summary>
    public AppSettingsReadException()
        : base() { }

    /// <summary>
    /// Initializes a new instance of the <see cref="AppSettingsReadException"/> class.
    /// </summary>
    public AppSettingsReadException(string message)
        : base(message) { }

    /// <summary>
    /// Initializes a new instance of the <see cref="AppSettingsReadException"/> class.
    /// </summary>
    public AppSettingsReadException(string message, Exception innerException)
        : base(message, innerException) { }

    /// <summary>
    /// Initializes a new instance of the <see cref="AppSettingsReadException"/> class.
    /// </summary>
    public AppSettingsReadException(string message, string filePath, Exception inner)
        : base(message, inner)
    {
        AppSettingsFilePath = filePath;
    }
}
