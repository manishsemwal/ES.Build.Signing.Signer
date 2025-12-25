// ---------------------------------------------------------------------------
// <copyright file="ExceptionHelper.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
// ---------------------------------------------------------------------------

namespace Microsoft.Internal.Windows.Build.Signing.CertInstallation;
public static class ExceptionHelper
{
    public static void ThrowIfNotExist(string filePath, string? message = null)
    {
        ArgumentNullException.ThrowIfNull(filePath, nameof(filePath));
        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException(nameof(filePath));
        }
    }
}