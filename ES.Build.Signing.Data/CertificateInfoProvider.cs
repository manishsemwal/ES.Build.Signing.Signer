// <copyright file="CertificateInfoProvider.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

// Ignore Spelling: eku

namespace ES.Build.Signing.Data;

using ES.Build.Signing.Data.DataModels;
using ES.Build.Signing.Data.Interfaces;

/// <summary>
/// A provider class for certificate information.
/// </summary>
public sealed class CertificateInfoProvider : ICertificateInfoProvider
{
    /// <summary>
    /// Gets the eku value provider for looking up the EKU OIDs.
    /// </summary>
    public IEkuValueProvider EkuValueProvider { get; }

    /// <summary>
    /// Gets the certificate information folder.
    /// </summary>
    public string CertificateInfoFolder { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="CertificateInfoProvider" /> class.
    /// </summary>
    /// <param name="ekuValueProvider">
    /// Optional. Specifies the eku provider to use to resolve EKU values.
    /// In normal use, please use null, it will default to <see cref="EkuValueProvider"/>
    /// </param>
    /// <param name="certificateInfoFolder">
    /// Optional. Specifies the folder path or resource path to load certificate infos from.
    /// In normal use, please use null, it will default to <see cref="ResourceConstants.CertificateInfoFolderPath"/>
    /// </param>
    public CertificateInfoProvider(IEkuValueProvider? ekuValueProvider = null, string? certificateInfoFolder = null)
    {
        EkuValueProvider = ekuValueProvider ?? new EkuValueProvider();
        CertificateInfoFolder = certificateInfoFolder ?? ResourceConstants.CertificateInfoFolderPath;
    }

    /// <summary>
    /// Gets the certificate information.
    /// </summary>
    /// <param name="certificate">The name of the certificate to retrieve information for.</param>
    /// <returns>The certificate information.</returns>
    /// <exception cref="ArgumentException">Certificate name is null or whitespace</exception>
    /// <exception cref="InvalidDataException">Failure to deserialize XML file.</exception>
    public CertificateInfo? GetCertificateInfo(string certificate)
    {
        if (string.IsNullOrWhiteSpace(certificate))
        {
            throw new ArgumentException("Name is null or whitespace.", nameof(certificate));
        }

        string xmlPath = Path.ChangeExtension(Path.Combine(CertificateInfoFolder, certificate), ".xml");

        return GetCertificateInfo(xmlPath, EkuValueProvider);
    }

    /// <summary>
    /// Gets the certificate information. For unit tests.
    /// </summary>
    /// <param name="xmlPath">The path to the folder to the XML file to read.</param>
    /// <param name="pfxPath">The path to where we used to store PFX files</param>
    /// <param name="ekuValueProvider">An EkuValueProvider</param>
    /// <returns>The certificate information.</returns>
    /// <exception cref="FileNotFoundException">Certificate xmlPath is not found</exception>
    /// <exception cref="InvalidDataException">Failure to deserialize XML file.</exception>
    internal static CertificateInfo? GetCertificateInfo(string xmlPath, IEkuValueProvider ekuValueProvider)
    {
        if (!ResourceHelper.Exists(xmlPath) && !RetryFileHelper.FileExists(xmlPath))
        {
            throw new FileNotFoundException($"CertificateInfo {nameof(xmlPath)} does not exist '{xmlPath}'", xmlPath);
        }

        CertificateInfo? certificateInfo = CertificateInfo.Deserialize(xmlPath);
        if (certificateInfo is null)
        {
            throw new InvalidDataException($"Failed to deserialize file {xmlPath}");
        }
        else
        {
            foreach (EnhancedKeyUsage eku in certificateInfo.Ekus)
            {
                ekuValueProvider.PopulateEkuValue(eku);
            }
        }

        return certificateInfo;
    }

    /// <summary>
    /// Gets a list of all available CertificateInfos
    /// </summary>
    /// <returns>List of all available CertificateInfos</returns>
    public List<CertificateInfo> GetAllCertificateInfos()
    {
        List<CertificateInfo> certInfoList = [];
        List<string> certificateFilePaths;
        certificateFilePaths = Path.IsPathRooted(CertificateInfoFolder) ?
            new(Directory.GetFiles(CertificateInfoFolder, "*.xml").Select(d => Path.GetFileName(d)))
            : ResourceHelper.GetFilteredFileList(CertificateInfoFolder, ".xml");

        foreach (string path in certificateFilePaths)
        {
            try
            {
                CertificateInfo? certificateInfo = GetCertificateInfo(path);
                if (certificateInfo is not null)
                {
                    certInfoList.Add(certificateInfo);
                }
            }
            // Exception means it was one of the non-CertificateInfo files in the directory or invalid one
            catch (System.Xml.XmlException) { }
            catch (InvalidOperationException) { }
            catch (InvalidDataException) { }
        }
        return certInfoList;
    }
}