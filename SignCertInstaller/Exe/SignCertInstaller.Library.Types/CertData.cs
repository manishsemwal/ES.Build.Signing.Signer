// <copyright file="CertInfo.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.SignCertInstaller.Library.Types;

using System;
using System.Security.Cryptography.X509Certificates;
using Azure.Security.KeyVault.Secrets;
using ES.Build.Signing.Extensions;
using Newtonsoft.Json;

public class CertData : IDisposable, IEquatable<CertData>, IComparable<CertData>
{
    /// <summary>
    /// The tag name to set a certificate to be exportable when installed
    /// </summary>
    [JsonIgnore]
    public const string ExportableTag = "Exportable";

    /// <summary>
    /// The tag name to set a certificate to be exportable when installed
    /// </summary>
    [JsonIgnore]
    public const string CertificateTypeTag = "CertificateType";

    /// <summary>
    /// Gets or sets the algorithm used.
    /// </summary>
    public string? Algorithm { get; set; }

    /// <summary>
    /// Gets or sets the issuer information.
    /// </summary>
    public string? Issuer { get; set; }

    /// <summary>
    /// Gets or sets the certificate name
    /// </summary>
    public string? Name { get; set; }

    /// <summary>
    /// Gets or sets the serial number.
    /// </summary>
    public string? SerialNumber { get; set; }

    /// <summary>
    /// Gets or sets the subject information.
    /// </summary>
    public string? Subject { get; set; }

    /// <summary>
    /// Gets or sets the tags associated with the certificate.
    /// Each tag is a key-value pair.
    /// </summary>
    public Dictionary<string, string>? Tags { get; set; }

    /// <summary>
    /// Gets or sets the thumbprint.
    /// </summary>
    public string? Thumbprint { get; set; }

    /// <summary>
    /// Gets or sets the updated on date and time.
    /// </summary>
    public DateTimeOffset? UpdatedOn { get; set; }

    /// <summary>
    /// Gets or sets the valid from date and time.
    /// </summary>
    public DateTime? ValidFrom { get; set; }

    /// <summary>
    /// Gets or sets the valid to date and time.
    /// </summary>
    public DateTime? ValidTo { get; set; }

    /// <summary>
    /// Gets or sets the vault URI.
    /// </summary>
    public Uri? VaultUri { get; set; }

    /// <summary>
    /// Gets or sets the certificate object.
    /// </summary>
    [JsonIgnore]
    public X509Certificate2 Certificate { get; set; }

    /// <summary>
    /// Gets if the certificate is exportable.
    /// </summary>
    [JsonIgnore]
    public bool IsExportable => (Tags?.TryGetValue(ExportableTag, out string isExportableStr) ?? false) ?
        bool.TryParse(isExportableStr, out bool isExportable) ? isExportable : false : false;

#pragma warning disable CS0618 // Type or member is obsolete
    /// <summary>
    /// Gets if the certificate is a leaf certificate based on the CertificateType tag.
    /// </summary>
    [JsonIgnore]
    public bool IsLeaf => (Tags?.TryGetValue(CertificateTypeTag, out string certificateTypeStr) ?? false) ?
        Enum.TryParse(certificateTypeStr, out CertificateType certificateType) ? certificateType is CertificateType.Leaf or CertificateType.Test : false : false;
#pragma warning restore CS0618 // Type or member is obsolete

    /// <summary>
    /// Gets if the certificate is an intermediate certificate based on the CertificateType tag.
    /// </summary>
    [JsonIgnore]
    public bool IsIntermediate => (Tags?.TryGetValue(CertificateTypeTag, out string certificateTypeStr) ?? false) ?
        Enum.TryParse(certificateTypeStr, out CertificateType certificateType) ? certificateType is CertificateType.Intermediate : false : false;

    /// <summary>
    /// Gets if the certificate is a root certificate based on the CertificateType tag.
    /// </summary>
    [JsonIgnore]
    public bool IsRoot => (Tags?.TryGetValue(CertificateTypeTag, out string certificateTypeStr) ?? false) ?
        Enum.TryParse(certificateTypeStr, out CertificateType certificateType) ? certificateType is CertificateType.Root : false : false;

    /// <summary>
    /// Deserializes a JSON string to a CertificateInfoData object.
    /// </summary>
    /// <param name="json">The JSON string to deserialize.</param>
    /// <returns>A CertificateInfoData object or null if the deserialization fails.</returns>
    /// <exception cref="ArgumentNullException">Thrown if the input string is null.</exception>
    public static CertData? Deserialize(string json)
    {
        ArgumentNullException.ThrowIfNull(json);

        return JsonConvert.DeserializeObject<CertData>(json);
    }

    /// <summary>
    /// Serializes the current CertificateInfoData object to a JSON string.
    /// </summary>
    /// <returns>A JSON string representing the current object.</returns>
    public string Serialize()
    {
        return JsonConvert.SerializeObject(this, Formatting.Indented);
    }

    /// <summary>
    /// Creates an empty instance of <see cref="CertData"/>
    /// </summary>
    public CertData()
    {
        // nothing, this is here for Json Deserialization
    }

    /// <summary>
    /// Creates an populated instance of <see cref="CertData"/>
    /// </summary>
    /// <param name="certificate">The certificate</param>
    public CertData(X509Certificate2 certificate)
    {
        Algorithm = certificate.GetKeyAlgorithm();
        Certificate = certificate;
        Issuer = certificate.Issuer;
        Name = certificate.Subject.ReplaceIgnoreCase(" ", "_");
        SerialNumber = certificate.SerialNumber;
        Subject = certificate.Subject;
        Thumbprint = certificate.Thumbprint;
        UpdatedOn = DateTimeOffset.UtcNow;
        ValidFrom = certificate.NotBefore;
        ValidTo = certificate.NotAfter;
    }

    /// <summary>
    /// Creates an populated instance of <see cref="CertData"/>
    /// </summary>
    /// <param name="certificate">The certificate</param>
    /// <param name="secret">The key vault secret</param>
    public CertData(X509Certificate2 certificate, KeyVaultSecret secret)
    {
        Algorithm = certificate.GetKeyAlgorithm();
        Certificate = certificate;
        Issuer = certificate.Issuer;
        Name = secret.Name;
        SerialNumber = certificate.SerialNumber;
        Subject = certificate.Subject;
        Tags = secret.Properties.Tags.ToDictionary(kvp => kvp.Key, kvp => kvp.Value);
        Thumbprint = certificate.Thumbprint;
        UpdatedOn = secret.Properties.UpdatedOn;
        ValidFrom = certificate.NotBefore;
        ValidTo = certificate.NotAfter;
        VaultUri = secret.Id;
    }

    /// <summary>
    /// Disposes of the certificate if any
    /// </summary>
    public void Dispose()
    {
        Certificate?.Dispose();
    }

    public override int GetHashCode()
    {
        if (Certificate is not null)
        {
            return Certificate.SerialNumber.GetHashCode();
        }

        return
            Algorithm?.GetHashCode() ?? 0 ^
            Name?.GetHashCode() ?? 0 ^
            Issuer?.GetHashCode() ?? 0 ^
            Subject?.GetHashCode() ?? 0 ^
            Tags?.Select(kvp => kvp.Key.GetHashCode() ^ kvp.Value.GetHashCode()).Aggregate((a, b) => a ^ b) ?? 0 ^
            UpdatedOn?.GetHashCode() ?? 0 ^
            VaultUri?.GetHashCode() ?? 0;
    }

    public override bool Equals(object? obj)
    {
        return Equals(obj as CertData);
    }

    public bool Equals(CertData? other)
    {
        if (other is null)
        {
            return false;
        }

        if (Certificate is not null)
        {
            return Certificate.SerialNumber.Equals(other.Certificate.SerialNumber);
        }

        return
            Algorithm is not null && Algorithm.Equals(other.Algorithm) &&
            Name is not null && Name.Equals(other.Name) &&
            Issuer is not null && Issuer.Equals(other.Issuer) &&
            Subject is not null && Subject.Equals(other.Subject) &&
            Tags is not null && Tags.SequenceEqual(other.Tags) &&
            UpdatedOn is not null && UpdatedOn.Equals(other.UpdatedOn) &&
            VaultUri is not null && VaultUri.Equals(other.VaultUri);
    }

    public int CompareTo(CertData? other)
    {
        if (other is null)
        {
            return 1;
        }

        if (Certificate is not null)
        {
            return Certificate.SerialNumber.CompareTo(other.Certificate.SerialNumber);
        }

        if (Name is not null)
        {
            int result = Name.CompareTo(other.Name);
            if (result != 0)
            {
                return result;
            }
        }

        if (Subject is not null)
        {
            int result = Subject.CompareTo(other.Subject);
            if (result != 0)
            {
                return result;
            }
        }

        if (Issuer is not null)
        {
            int result = Issuer.CompareTo(other.Issuer);
            if (result != 0)
            {
                return result;
            }
        }

        if (Tags is not null)
        {
            if (other.Tags is null)
            {
                return 1;
            }

            int result = Tags.Count.CompareTo(other.Tags.Count);
            if (result != 0)
            {
                return result;
            }

            foreach (var tag in Tags)
            {
                if (other.Tags.TryGetValue(tag.Key, out string? value) is false)
                {
                    return 1;
                }

                result = tag.Value.CompareTo(value);
                if (result != 0)
                {
                    return result;
                }
            }
        }

        if (VaultUri is not null)
        {
            int result = VaultUri.OriginalString.CompareTo(other.VaultUri.OriginalString);
            if (result != 0)
            {
                return result;
            }
        }

        if (UpdatedOn is not null)
        {
            int result = UpdatedOn.Value.CompareTo(other.UpdatedOn.Value);
            if (result != 0)
            {
                return result;
            }
        }

        return 0;
    }
}