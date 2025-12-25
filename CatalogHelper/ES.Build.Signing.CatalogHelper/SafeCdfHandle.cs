// <copyright file="SafeCdfHandle.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.CatalogHelper;

using Microsoft.Win32.SafeHandles;

/// <summary>
/// Provides safe handle to a CDF (Catalog Definition File).
/// </summary>
internal sealed class SafeCdfHandle : SafeHandleZeroOrMinusOneIsInvalid
{
    /// <summary>
    /// Initializes a new instance for P/Invoke marshalling.
    /// </summary>
    internal SafeCdfHandle() : base(true) { }

    /// <summary>
    /// Initializes a new instance with an existing handle.
    /// </summary>
    /// <param name="cdfHandle">The existing CDF handle.</param>
    /// <param name="ownsHandle">Whether this instance owns the handle.</param>
    internal SafeCdfHandle(nint cdfHandle, bool ownsHandle) : base(ownsHandle)
    {
        SetHandle(cdfHandle);
    }

    /// <summary>
    /// Releases the CDF handle by calling CryptCATCDFClose.
    /// </summary>
    /// <returns>True if the handle was released successfully.</returns>
    protected override bool ReleaseHandle()
    {
        return handle == IntPtr.Zero || CatalogDefinitionNativeMethods.CryptCATCDFClose(handle);
    }
}