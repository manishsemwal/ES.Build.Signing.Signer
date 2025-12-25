// <copyright file="DigitalSignatureVerifier.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Library;

using System;
using System.Text;
using System.Security.Cryptography;
using System.Security.Cryptography.Pkcs;

/// <summary>
/// Contains functionalities to verify digital signature of signed files.
/// </summary>
public class DigitalSignatureVerifier
{
    /// <summary>
    /// For script files: Decodes the digital signature, checks the validity of the signature and returns it in a SignedCms object.
    /// </summary>
    /// <param name="scriptFilePath">Path to the file whose digital signature needs to be verified.</param>
    /// <param name="verifySignatureOnly">If true, only the digital signature is verified. If false, the signers' certificates are also verified.</param>
    /// <exception cref="ArgumentNullException">Thrown when the scriptFilePath is null.</exception>
    /// <exception cref="FileNotFoundException">Thrown when the file specified by scriptFilePath is not found.</exception>
    /// <exception cref="SignatureVerificationFailedException">Thrown when the signature block is not found or the signature is invalid or corrupted.</exception>
    public static SignedCms ReadScriptSignature(string scriptFilePath, bool verifySignatureOnly)
    {
        ArgumentNullException.ThrowIfNull(scriptFilePath);

        if (!File.Exists(scriptFilePath))
        {
            throw new FileNotFoundException("File not found.", scriptFilePath);
        }

        // Read all the content of the script file
        string fileContent = RetryFileHelper.ReadAllText(scriptFilePath);

        // Extract the signature block from the file
        string? signatureBlock = ExtractSignatureBlock(fileContent, Path.GetExtension(scriptFilePath));

        if (string.IsNullOrEmpty(signatureBlock))
        {
            // Throw exception if the signature block is not found.
            throw new SignatureVerificationFailedException("Signature block not found in the script file.");
        }

        try
        {
            // Convert Base64 string to byte array
            // If we don't use Convert.FromBase64String, we get the following exception while decoding the signature:
            // AsnContentException: The provided data is tagged with 'Universal' class value '0', but it should have been 'Universal' class value '16'"
            byte[] signatureData = Convert.FromBase64String(signatureBlock);

            // Decode the signature using SignedCms
            SignedCms signedCms = new();
            signedCms.Decode(signatureData);

            // Verify if the signature is valid and not tempered
            signedCms.CheckSignature(verifySignatureOnly);

            return signedCms;
        }
        catch (Exception ex)
        {
            throw new SignatureVerificationFailedException("Failed to decode the signature. The signature might be invalid or corrupted.", ex);
        }
    }

    private static readonly Dictionary<string, (string StartMarker, string EndMarker)> FileTypeMarkers = new()
    {
        { ".ps1", ("# SIG # Begin signature block", "# SIG # End signature block") },
        { ".psm1", ("# SIG # Begin signature block", "# SIG # End signature block") },
        { ".psd1", ("# SIG # Begin signature block", "# SIG # End signature block") },
        { ".ps1xml", ("<!-- SIG # Begin signature block -->", "<!-- SIG # End signature block -->") },
        { ".psc1", ("<!-- SIG # Begin signature block -->", "<!-- SIG # End signature block -->") },
        { ".cdxml", ("<!-- SIG # Begin signature block -->", "<!-- SIG # End signature block -->") }
    };

    /// <summary>
    /// Extract Base64 encoded signature block from file content.
    /// </summary>
    /// <param name="fileContent">All the content of the file.</param>
    /// <returns>The signature block.</returns>
    /// <exception cref="NotSupportedException">Thrown when the file format is not supported.</exception>
    private static string? ExtractSignatureBlock(string fileContent, string fileType)
    {
        if (!FileTypeMarkers.TryGetValue(fileType, out var markers))
        {
            throw new NotSupportedException($"The file format '{fileType}' is not supported.");
        }

        int start = fileContent.IndexOf(markers.StartMarker, StringComparison.OrdinalIgnoreCase);
        int end = fileContent.IndexOf(markers.EndMarker, StringComparison.OrdinalIgnoreCase);

        if (start >= 0 && end > start)
        {
            // Extract Base64 signature content between markers
            return fileContent.Substring(start + markers.StartMarker.Length, end - start - markers.StartMarker.Length).Trim().Replace("#", string.Empty).Replace("<!--", string.Empty).Replace("-->", string.Empty);
        }

        // Add more cases here for other script file types if needed

        return null;
    }

    /// <summary>
    /// Extracts the authenticated attributes from the signed CMS object.
    /// </summary>
    /// <param name="signedCms">Contains decoded signature message.</param>
    /// <returns>A dictionary that maps Authenticated Attributes OIDs with their Values.</returns>
    /// <exception cref="ArgumentNullException">Thrown when the signedCms is null.</exception>
    public static Dictionary<string, string> ExtractAuthenticatedAttributes(SignedCms signedCms)
    {
        ArgumentNullException.ThrowIfNull(signedCms);

        Dictionary<string, string> authenticatedAttributes = new();

        foreach (SignerInfo? signerInfo in signedCms.SignerInfos)
        {
            foreach (CryptographicAttributeObject? attribute in signerInfo.SignedAttributes)
            {
                foreach (AsnEncodedData? asnData in attribute.Values)
                {
                    authenticatedAttributes.Add(attribute.Oid.Value, DecodeASN1AttributeValue(asnData.Format(true)));
                }
            }
        }

        return authenticatedAttributes;
    }

    /// <summary>
    /// Decode a ASN1 encoded string to UTF8.
    /// </summary>
    /// <param name="hexString">The ASN1 encoded string in hexadecimal format.</param>
    /// <returns>The decoded UTF8 string.</returns>
    /// <exception cref="SignatureVerificationFailedException">Thrown when the hexString is invalid and cannot be decoded.</exception>
    private static string DecodeASN1AttributeValue(string hexString)
    {
        // Remove spaces and other formatting from the hex string, if any
        hexString = hexString.Replace(" ", "").Replace("\r", "").Replace("\n", "");

        try
        {
            // Convert hex string to byte array
            byte[] asnDataBytes = Convert.FromHexString(hexString);

            // The first two bytes usually represent metadata (type and length), skip them for decoding the actual value
            // Skip the first byte (tag) and second byte (length)
            byte[] actualDataBytes = new byte[asnDataBytes.Length - 2];
            Array.Copy(asnDataBytes, 2, actualDataBytes, 0, asnDataBytes.Length - 2);

            // Convert the actual data bytes to UTF-8 string
            string decodedValue = Encoding.UTF8.GetString(actualDataBytes);

            return decodedValue;
        }
        catch (Exception ex)
        {
            throw new SignatureVerificationFailedException("Failed to decode the hexString. The input might not be a valid hex string.", ex);
        }
    }
}

