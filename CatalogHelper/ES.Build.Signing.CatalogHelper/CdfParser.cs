// <copyright file="CdfParser.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.CatalogHelper;

using System.Runtime.InteropServices;
using ES.Build.Signing.CatalogHelper.CatalogStructures;
using ES.Build.Signing.CatalogHelper.DataModels;

/// <summary>
/// Provides functionality to parse a Catalog Definition File (CDF).
/// </summary>
public static class CdfParser
{
    /// <summary>
    /// Parses the CDF file and extracts catalog member information.
    /// </summary>
    /// <param name="cdfFilePath">The path to the CDF file to be parsed.</param>
    /// <remarks>This method opens the CDF file and enumerates its member entries, extracting relevant
    /// information into <see cref="ParseInfo.CatalogMembers"/>. If the file cannot be opened or parsed, an error
    /// message is added to <see cref="ParseInfo.Errors"/>.</remarks>
    /// <returns>A <see cref="ParseInfo"/> object containing the parsed catalog member information and any errors encountered
    /// during parsing.</returns>
    /// <exception cref="FileNotFoundException"></exception>
    public static ParseInfo Parse(string cdfFilePath)
    {
        ArgumentNullException.ThrowIfNullOrWhiteSpace(cdfFilePath, nameof(cdfFilePath));

        if (File.Exists(cdfFilePath) is false)
        {
            throw new FileNotFoundException($"The specified CDF file does not exist: {cdfFilePath}", cdfFilePath);
        }

        ParseInfo cdfParseInfo = new (cdfFilePath);

        void ParseErrorCallback(uint dwErrorArea, uint dwLocalError, string pwszLine)
        {
            string errorArea = Enum.GetName(typeof(CdfParseErrorCode), dwErrorArea) ?? "Unknown";
            string errorType = Enum.GetName(typeof(CdfParseErrorCode), dwLocalError) ?? "Unknown";
            cdfParseInfo.Errors.Add($"Error: CDF area: {errorArea}, Type: {errorType}, Line: {pwszLine}");
        }

        // Open CDF File
        using SafeCdfHandle cdfHandle = CatalogDefinitionNativeMethods.CryptCATCDFOpenSafe(cdfFilePath, ParseErrorCallback);
        if (!cdfHandle.IsInvalid)
        {
            // Navigate all the files hash entries in the .cdf file
            IntPtr memberInfo = IntPtr.Zero;
            IntPtr memberTag = IntPtr.Zero;
            while ((memberTag = CatalogDefinitionNativeMethods.CryptCATCDFEnumMembersByCDFTagEx(cdfHandle, memberTag, ParseErrorCallback, ref memberInfo, true, IntPtr.Zero))
                        != IntPtr.Zero)
            {
                if (memberInfo == IntPtr.Zero)
                {
                    break;
                }

                CRYPTCATMEMBER member = Marshal.PtrToStructure<CRYPTCATMEMBER>(memberInfo);
                if (!string.IsNullOrWhiteSpace(member.FileName))
                {
                    CatalogMemberInfo catalogMemberInfo = new(member.ReferenceTag)
                    {
                        File = member.FileName
                    };
                    cdfParseInfo.CatalogMembers.Add(catalogMemberInfo);
                }

                memberInfo = IntPtr.Zero;
            }
        }
        else
        {
            cdfParseInfo.Errors.Add($"Failed to parse the CDF file {cdfFilePath}");
        }

        return cdfParseInfo;
    }
}