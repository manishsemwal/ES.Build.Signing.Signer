// <copyright file="CatalogParser.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.CatalogHelper;

using System;
using System.Runtime.InteropServices;
using ES.Build.Signing.CatalogHelper.CatalogStructures;
using ES.Build.Signing.CatalogHelper.DataModels;

/// <summary>
/// Provides functionality to parse a catalog file.
/// </summary>
public static class CatalogParser
{
    /// <summary>
    /// Parses the catalog file and extracts catalog member information.
    /// </summary>
    /// <param name="catalogFilePath">Path to the catalog file to be parsed.</param>
    /// <remarks>This method opens the catalog file and enumerates its member entries, extracting relevant
    /// information into <see cref="ParseInfo.CatalogMembers"/>. If the file cannot be opened or parsed, an error
    /// message is added to <see cref="ParseInfo.Errors"/>.</remarks>
    /// <returns>A <see cref="ParseInfo"/> object containing the parsed catalog member information and any errors encountered
    /// during parsing.</returns>
    /// <exception cref="FileNotFoundException"></exception>
    public static ParseInfo Parse(string catalogFilePath)
    {
        ArgumentNullException.ThrowIfNull(catalogFilePath, nameof(catalogFilePath));

        if (File.Exists(catalogFilePath) is false)
        {
            throw new FileNotFoundException($"The specified catalog file does not exist: {catalogFilePath}", catalogFilePath);
        }

        ParseInfo catalogParseInfo = new(catalogFilePath);

        using SafeCatalogHandle catalogFileHandle =
            CatalogNativeMethods.CryptCATOpenSafe(catalogFilePath, 0, IntPtr.Zero, (uint)CatalogVersion.CRYPTCAT_VERSION_1, 0);

        if (!catalogFileHandle.IsInvalid)
        {
            IntPtr catalogData = CatalogNativeMethods.CryptCATStoreFromHandle(catalogFileHandle);
            CRYPTCATSTORE catalogInfo = Marshal.PtrToStructure<CRYPTCATSTORE>(catalogData);

            catalogParseInfo.CatalogVersion = catalogInfo.DwPublicVersion;
            catalogParseInfo.CatalogEncodingType = catalogInfo.DwEncodingType;

            IntPtr memberPtr = IntPtr.Zero;

            // Enumerate through the catalog members
            while ((memberPtr = CatalogNativeMethods.CryptCATEnumerateMember(catalogFileHandle, memberPtr)) != IntPtr.Zero)
            {
                // Retrieve the catalog member structure
                CRYPTCATMEMBER member = Marshal.PtrToStructure<CRYPTCATMEMBER>(memberPtr);

                CatalogMemberInfo memberInfo = new(member.ReferenceTag);

                IntPtr attrPtr = IntPtr.Zero;

                // Enumerate through the attributes of the catalog member and retrieve the catalog attribute structure
                while ((attrPtr = CatalogNativeMethods.CryptCATEnumerateAttr(catalogFileHandle, memberPtr, attrPtr)) != IntPtr.Zero)
                {
                    CRYPTCATATTRIBUTE attr = Marshal.PtrToStructure<CRYPTCATATTRIBUTE>(attrPtr);
                    memberInfo.Attributes.Add(new CatalogAttributeInfo(attr.ReferenceTag, attr.Value));
                }

                catalogParseInfo.CatalogMembers.Add(memberInfo);
            }
        }
        else
        {
            catalogParseInfo.Errors.Add($"Failed to parse the catalog file {catalogFilePath}");
        }

        return catalogParseInfo;
    }

    /// <summary>
    /// Indicates whether the specified file is a catalog file.
    /// </summary>
    /// <param name="catalogFilePath">Catalog file path.</param>
    /// <returns></returns>
    public static bool IsCatalogFile(string catalogFilePath)
    {
        ArgumentNullException.ThrowIfNull(catalogFilePath, nameof(catalogFilePath));

        return File.Exists(catalogFilePath)
            ? CatalogNativeMethods.IsCatalogFile(IntPtr.Zero, catalogFilePath)
            : throw new FileNotFoundException($"The specified catalog file does not exist: {catalogFilePath}", catalogFilePath);
    }
}