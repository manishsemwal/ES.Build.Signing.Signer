// <copyright file="CatalogNativeMethods.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.CatalogHelper;

using System.Runtime.InteropServices;
using ES.Build.Signing.CatalogHelper.CatalogStructures;

/// <summary>
/// Provides methods for interacting with catalog files using native Windows API functions.
/// </summary>
/// <remarks>This class contains P/Invoke declarations for functions in the wintrust.dll library, allowing for
/// operations such as opening, closing, and enumerating attributes and members of cat files. It is intended for internal use
/// within the application and provides low-level access to cat file management.</remarks>
internal partial class CatalogNativeMethods
{
    /// <summary>
    /// Represents the name of the WinTrust library used for importing functions.
    /// </summary>
    private const string ImportedWinTrustLibrary = "wintrust.dll";

    /// <summary>
    /// Opens a catalog, and returns a context handle to the open catalog.
    /// </summary>
    /// <param name="pwszFilePath">Catalog file path.</param>
    /// <param name="fdwOpenFlags">Zero, to open an existing catalog file, or a bitwise combination of one or more of the values
    /// listed in https://learn.microsoft.com/en-us/windows/win32/api/mscat/nf-mscat-cryptcatopen#parameters</param>
    /// <param name="hProv">A handle to a cryptographic service provider (CSP).</param>
    /// <param name="dwPublicVersion">Version of the file. Can be one of the values listed in
    /// https://learn.microsoft.com/en-us/windows/win32/api/mscat/nf-mscat-cryptcatopen#parameters</param>
    /// <param name="dwEncodingType"></param>
    /// <returns>Upon success, this function returns a handle to the open catalog; INVALID_HANDLE_VALUE if it fails.</returns>
    [LibraryImport(ImportedWinTrustLibrary, SetLastError = true)]
    private static partial IntPtr CryptCATOpen(
        [MarshalAs(UnmanagedType.LPWStr)]
        string pwszFilePath,
        uint fdwOpenFlags,
        IntPtr hProv,
        uint dwPublicVersion,
        uint dwEncodingType);

    /// <summary>
    /// Closes a catalog handle opened previously by the CryptCATOpen function.
    /// </summary>
    /// <param name="hCatalog">Handle opened previously by a call to the CryptCATOpen function.</param>
    /// <returns>True if the function succeeds; otherwise, false.</returns>
    [LibraryImport(ImportedWinTrustLibrary, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static partial bool CryptCATClose(IntPtr hCatalog);

    /// <summary>
    /// Opens a catalog file and returns a safe handle for reading and parsing operations.
    /// </summary>
    /// <param name="pwszFilePath">Catalog file path.</param>
    /// <param name="fdwOpenFlags">Zero, to open an existing catalog file, or a bitwise combination of one or more of the values
    /// listed in https://learn.microsoft.com/en-us/windows/win32/api/mscat/nf-mscat-cryptcatopen#parameters</param>
    /// <param name="hProv">A handle to a cryptographic service provider (CSP).</param>
    /// <param name="dwPublicVersion">Version of the file. Can be one of the values listed in
    /// https://learn.microsoft.com/en-us/windows/win32/api/mscat/nf-mscat-cryptcatopen#parameters</param>
    /// <param name="dwEncodingType"></param>
    /// <returns>Safe handle to the opened catalog.</returns>
    internal static SafeCatalogHandle CryptCATOpenSafe(
        string pwszFilePath,
        uint fdwOpenFlags,
        IntPtr hProv,
        uint dwPublicVersion,
        uint dwEncodingType)
    {
        IntPtr handle = CryptCATOpen(pwszFilePath, fdwOpenFlags, hProv, dwPublicVersion, dwEncodingType);
        return new SafeCatalogHandle(handle, ownsHandle: true);
    }

    /// <summary>
    /// Enumerates the members of a catalog.
    /// </summary>
    /// <param name="hCatalog">The handle of the catalog that contains the members to enumerate.</param>
    /// <param name="pPrevMember">A pointer to a <see cref="CRYPTCATMEMBER"/> structure that identifies which member of the catalog was last retrieved.</param>
    /// <returns>Pointer to a <see cref="CRYPTCATMEMBER"/> structure that represents the next member of the catalog, or NULL if there are no more members.</returns>
    [LibraryImport(ImportedWinTrustLibrary, SetLastError = true)]
    internal static partial IntPtr CryptCATEnumerateMember(
        SafeCatalogHandle hCatalog,
        IntPtr pPrevMember);

    /// <summary>
    /// Enumerates the attributes associated with a member of a catalog.
    /// </summary>
    /// <param name="hCatalog">Handle for the catalog that contains the member identified by pCatMember.</param>
    /// <param name="pCatMember">A pointer to the <see cref="CRYPTCATMEMBER"/> structure that identifies which member of the catalog is being enumerated.</param>
    /// <param name="pPrevAttr">A pointer to the previously returned value from this function or pointer to NULL to start the enumeration.</param>
    /// <returns>The return value is a pointer to the <see cref="CRYPTCATATTRIBUTE"/> structure that contains the attribute information or NULL, if no more attributes are in the enumeration or if an error is encountered.
    /// The returned pointer is passed in as the pPrevAttr parameter for subsequent calls to this function.</returns>
    [LibraryImport(ImportedWinTrustLibrary, SetLastError = true)]
    internal static partial IntPtr CryptCATEnumerateAttr(
        SafeCatalogHandle hCatalog,
        IntPtr pCatMember,
        IntPtr pPrevAttr);

    /// <summary>
    /// Provides <see cref="CRYPTCATSTORE"/> structure from a catalog handle.
    /// </summary>
    /// <param name="hCatalog">A handle to the catalog obtained from the CryptCATOpen or CryptCATHandleFromStore function.</param>
    /// <returns>A pointer to a <see cref="CRYPTCATSTORE"/> structure that contains the catalog store.</returns>
    [LibraryImport(ImportedWinTrustLibrary, SetLastError = true)]
    internal static partial IntPtr CryptCATStoreFromHandle(SafeCatalogHandle hCatalog);

    /// <summary>
    /// Indicates whether the specified file is a catalog file.
    /// </summary>
    /// <param name="hFile">A handle to the file to check. This parameter is optional, but it must contain a valid handle if the pwszFileName parameter is NULL.</param>
    /// <param name="pwszFileName">Name of the file to check. This parameter is optional, but it must contain a valid file name if the hFile parameter is NULL.</param>
    /// <returns></returns>
    [LibraryImport(ImportedWinTrustLibrary, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static partial bool IsCatalogFile(
        IntPtr hFile,
        [MarshalAs(UnmanagedType.LPWStr)]
        string pwszFileName);
}