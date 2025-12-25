// <copyright file="ReturnCodesExtensions.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.SignCertInstaller.Extensions;

/// <summary>
/// Extensions for <see cref="ReturnCode"/>.
/// </summary>
public static class ReturnCodesExtensions
{
    /// <summary>
    /// Gets a success flag based on the return code.
    /// </summary>
    /// <param name="returnCode">The return code.</param>
    /// <returns>True if the code is a successful code.</returns>
    public static bool IsSuccess(this ReturnCode returnCode) =>
        returnCode == ReturnCode.Success;
}
