// <copyright file="CatalogDefinitionNativeMethods.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.CatalogHelper;

using System;
using System.Runtime.InteropServices;

using ES.Build.Signing.CatalogHelper.CatalogStructures;

/// <summary>
/// Provides methods for interacting with catalog definition files (CDF) using native Windows API functions.
/// </summary>
/// <remarks>This class contains P/Invoke declarations for functions in the wintrust.dll library, allowing for
/// operations such as opening, closing, and enumerating attributes and members of CDFs. It is intended for internal use
/// within the application and provides low-level access to CDF management.</remarks>
internal partial class CatalogDefinitionNativeMethods
{
    /// <summary>
    /// Represents the name of the WinTrust library used for importing functions.
    /// </summary>
    private const string ImportedWinTrustLibrary = "wintrust.dll";

    /// <summary>
    /// Signature of call back function
    /// </summary>
    internal delegate void CryptCATCDFCallBack(
        uint dwErrorArea,
        uint dwLocalError,
        [MarshalAs(UnmanagedType.LPWStr)]
        string pwszLine);

    /// <summary>
    /// Closes a catalog definition file and frees the memory for the corresponding CRYPTCATCDF structure.
    /// </summary>
    /// <param name="pCDF">A pointer to a CRYPTCATCDF structure.</param>
    /// <returns>Upon success, this function returns TRUE. The CryptCATCDFClose function returns FALSE with an ERROR_INVALID_PARAMETER error if it fails.</returns>
    [LibraryImport(ImportedWinTrustLibrary, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static partial bool CryptCATCDFClose(IntPtr pCDF);

    /// <summary>
    /// Enumerates the attributes of member files in the CatalogFiles section of a CDF.
    /// </summary>
    /// <param name="pCDF">A pointer to a CRYPTCATCDF structure.</param>
    /// <param name="pwszMemberTag">A pointer to a null-terminated string that identifies the catalog file member.</param>
    /// <param name="pMember">A pointer to a <see cref="CRYPTCATMEMBER"/> structure that contains the member information.</param>
    /// <param name="pPrevAttr">A pointer to a <see cref="CRYPTCATATTRIBUTE"/> structure for a file member attribute in the CDF pointed to by pCDF.</param>
    /// <param name="pfnParseError">Callback function to handle file parse errors.</param>
    /// <returns>Upon success, this function returns a pointer to a <see cref="CRYPTCATATTRIBUTE"/> structure. Returns a NULL pointer if it fails.</returns>
    [LibraryImport(ImportedWinTrustLibrary, SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    internal static partial IntPtr CryptCATCDFEnumAttributesWithCDFTag(
        SafeCdfHandle pCDF,
        IntPtr pwszMemberTag,
        IntPtr pMember,
        IntPtr pPrevAttr,
        CryptCATCDFCallBack pfnParseError);

    /// <summary>
    /// Enumerates catalog-level attributes within the CatalogHeader section of a CDF.
    /// </summary>
    /// <param name="pCDF">A pointer to a CRYPTCATCDF structure.</param>
    /// <param name="pPrevAttr">A pointer to a <see cref="CRYPTCATATTRIBUTE"/> structure for a catalog attribute in the CDF pointed to by pCDF.</param>
    /// <param name="pfnParseError">Callback function to handle file parse errors.</param>
    /// <returns>Upon success, this function returns a pointer to a <see cref="CRYPTCATATTRIBUTE"/> structure. Returns a NULL pointer if it fails.</returns>
    [LibraryImport(ImportedWinTrustLibrary, SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    internal static partial IntPtr CryptCATCDFEnumCatAttributes(
        SafeCdfHandle pCDF,
        IntPtr pPrevAttr,
        CryptCATCDFCallBack pfnParseError);

    /// <summary>
    /// Enumerates the individual file members in the CatalogFiles section of a CDF.
    /// </summary>
    /// <param name="pCDF">A pointer to a CRYPTCATCDF structure.</param>
    /// <param name="pwszPrevCDFTag">A pointer to a null-terminated string that identifies the catalog file member.</param>
    /// <param name="pfnParseError">Callback function to handle file parse errors.</param>
    /// <param name="ppMember">A pointer to a <see cref="CRYPTCATMEMBER"/> structure that contains the file member information.</param>
    /// <param name="fContinueOnError">A value that specifies whether to keep in memory a reference to the last enumerated member.</param>
    /// <param name="pvReserved">This parameter is reserved; do not use it.</param>
    /// <returns>Upon success, this function returns a pointer to a null-terminated string that identifies a file member in the CatalogFiles section of a CDF. Returns a NULL pointer if it fails.</returns>
    [LibraryImport(ImportedWinTrustLibrary, SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    internal static partial IntPtr CryptCATCDFEnumMembersByCDFTagEx(
        SafeCdfHandle pCDF,
        IntPtr pwszPrevCDFTag,
        CryptCATCDFCallBack pfnParseError,
        ref IntPtr ppMember,
        [MarshalAs(UnmanagedType.Bool)]
        bool fContinueOnError,
        IntPtr pvReserved);

    /// <summary>
    /// Opens an existing CDF for reading and initializes a CRYPTCATCDF structure.
    /// </summary>
    /// <param name="pwszFilePath">Path of the CDF file to open.</param>
    /// <param name="pfnParseError">Callback function to handle file parse errors.</param>
    /// <returns>Upon success, this function returns a pointer to the newly created CRYPTCATCDF structure. Returns a NULL pointer if it fails.</returns>
    [LibraryImport(ImportedWinTrustLibrary, SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    private static partial IntPtr CryptCATCDFOpen(
        [MarshalAs(UnmanagedType.LPWStr)]
        string pwszFilePath,
        CryptCATCDFCallBack pfnParseError);

    /// <summary>
    /// Opens a CDF file and returns a safe handle for reading and parsing operations.
    /// </summary>
    /// <param name="filePath">Callback function to handle file parse errors.</param>
    /// <param name="errorCallback"></param>
    /// <returns>A <see cref="SafeCdfHandle"/> for the opened CDF file, or an invalid handle if the operation fails.</returns>
    internal static SafeCdfHandle CryptCATCDFOpenSafe(string filePath, CryptCATCDFCallBack errorCallback)
    {
        IntPtr handle = CryptCATCDFOpen(filePath, errorCallback);
        return new SafeCdfHandle(handle, ownsHandle: true);
    }
}