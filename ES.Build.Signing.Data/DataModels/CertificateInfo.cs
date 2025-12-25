// <copyright file="CertificateInfo.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

// Ignore Spelling: Deserialize Ekus Eku

namespace ES.Build.Signing.Data.DataModels;

/// <summary>
/// A class representing certificate information.
/// </summary>
[SerializableAttribute()]
public sealed class CertificateInfo
{
    /// <summary>
    /// Gets or sets the algorithm type.
    /// </summary>
    public AlgorithmType AlgorithmType { get; set; }

    /// <summary>
    /// Gets or sets the architecture.
    /// </summary>
    public string? Architecture { get; set; }

    /// <summary>
    /// Gets or sets the description.
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// Gets or sets the EKUs.
    /// </summary>
    public HashSet<EnhancedKeyUsage> Ekus { get; set; } = [];

    /// <summary>
    /// Gets or sets the type of the EKU scenario.
    /// </summary>
    public string? EkuType { get; set; }

    /// <summary>
    /// Gets or sets the allow list of files that are allowed to be signed with this certificate.
    /// </summary>
    public HashSet<AllowListFile> FileAllowList { get; set; } = [];

    /// <summary>
    /// Gets or sets the file name for the certificate info data
    /// </summary>
    public string? FileName => ResourceHelper.GetFileName(FilePath);

    /// <summary>
    /// Gets or sets the path to the xml file that describes the CertificateInfo
    /// This could be a resource name Scenarios.CertificateInfo.3rdParty.xml or a full path d:\os\temp\whatever\3rdParty.xml
    /// </summary>
    public string? FilePath { get; set; }

    /// <summary>
    /// Gets or sets the test certificate details.
    /// </summary>
    public FlightCertificateDetails? FlightCertificateDetails { get; set; }

    /// <summary>
    /// Gets or sets the hash algorithm.
    /// </summary>
    public HashAlgorithm? HashAlgorithm { get; set; }

    /// <summary>
    /// Gets or sets if this is a valid certificate info, typically used for testing.
    /// </summary>
    public bool IsValid { get; set; } = true;

    /// <summary>
    /// Gets or sets the key length to use for this certificate
    /// </summary>
    public int KeyLength { get; set; }

    /// <summary>
    /// Gets the certificate info name from the file name
    /// </summary>
    public string? Name => Path.GetFileNameWithoutExtension(FileName);

    /// <summary>
    /// Gets or sets the release certificate details.
    /// </summary>
    public ReleaseCertificateDetails? ReleaseCertificateDetails { get; set; }

    /// <summary>
    /// Gets or sets the subject.
    /// </summary>
    public CertificateSubject? Subject { get; set; }

    /// <summary>
    /// Gets or sets the optional root subject name.
    /// </summary>
    /// <remarks>
    /// If empty, the selected root for test signing will be the default test root
    /// </remarks>
    public string? RootSubjectName { get; set; }

    /// <summary>
    /// Gets or sets the certificate authority (CA) that issued the certificate.
    /// This is used for selecting the correct intermediate creating / requesting certificates.
    /// </summary>
    public string? IssuerSubjectName { get; set; }

    /// <summary>
    /// Gets or sets the name of the template.
    /// </summary>
    public string? TemplateName { get; set; }

    /// <summary>
    /// Gets or sets the test certificate details.
    /// </summary>
    public TestCertificateDetails? TestCertificateDetails { get; set; }

    /// <summary>
    /// Deserialize the [CertificateInfo]
    /// </summary>
    /// <param name="xml">The xml content</param>
    /// <returns>The [CertificateInfo]; otherwise null if the xml could not be parsed</returns>
    public static CertificateInfo? Deserialize(string? filePath)
    {
        ArgumentNullException.ThrowIfNull(filePath);

        CertificateInfo? certificateInfo = null;
        // Determine if this file is legacy format or not by checking for a namespace
        string? xml = ResourceHelper.Exists(filePath) ? ResourceHelper.ReadAllText(filePath) : RetryFileHelper.ReadAllText(filePath);

        if (!string.IsNullOrWhiteSpace(xml))
        {
            bool legacyFormat = xml.FirstLineContainsIgnoreCase("xmlns");

            certificateInfo = XmlHelper.Deserialize<CertificateInfo>(xml, legacyFormat: legacyFormat);
            if (certificateInfo is not null)
            {
                // Example paths which the [ResourceHelper.GetFileName] should resolve
                // Scenarios.CertificateInfo.3rdParty.xml
                // Scenarios\CertificateInfo\3rdParty.xml
                // d:\os\temp\signing\certificates\3rdParty.xml
                certificateInfo.FilePath = filePath;
            }
        }

        return certificateInfo;
    }
}