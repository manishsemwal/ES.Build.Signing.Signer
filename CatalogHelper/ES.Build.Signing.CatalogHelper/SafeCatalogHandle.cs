// <copyright file="SafeCatalogHandle.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.CatalogHelper;

using Microsoft.Win32.SafeHandles;

/// <summary>
/// Provides safe handle to a catalog file.
/// </summary>
internal sealed class SafeCatalogHandle : SafeHandleZeroOrMinusOneIsInvalid
{
    /// <summary>
    /// Initializes a new instance for P/Invoke marshalling.
    /// </summary>
    internal SafeCatalogHandle() : base(true) { }

    /// <summary>
    /// Initializes a new instance with an existing handle.
    /// </summary>
    /// <param name="catalogHandle">The existing catalog file handle.</param>
    /// <param name="ownsHandle">Whether this instance owns the handle.</param>
    internal SafeCatalogHandle(nint catalogHandle, bool ownsHandle) : base(ownsHandle)
    {
        SetHandle(catalogHandle);
    }

    /// <summary>
    /// Releases the catalog handle by calling CryptCATClose.
    /// </summary>
    /// <returns>True if the handle was released successfully.</returns>
    protected override bool ReleaseHandle()
    {
        return handle == IntPtr.Zero || CatalogNativeMethods.CryptCATClose(handle);
    }
}