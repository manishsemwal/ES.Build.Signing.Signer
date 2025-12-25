// <copyright file="IVsixToolWrapper.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

// Ignore Spelling: Vsix

namespace ES.Build.Signing.Library;

/// <summary>
/// Interface for VsixToolWrapper. Unique interface names required for Moq.
/// </summary>
public interface IVsixToolWrapper : IToolWrapper
{
    /// <summary>
    /// The path a temporary certificate is written to.
    /// </summary>
    string? CertFilePath { get; set; }
}