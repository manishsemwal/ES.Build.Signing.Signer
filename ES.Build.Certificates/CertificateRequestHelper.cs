// <copyright file="CertificateRequestHelper.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

// Ignore Spelling: req, rsa kvp ecdsa Ecc Dsa algo Oid

namespace ES.Build.Certificates;

using System.Formats.Asn1;
using System.Security.Cryptography;
using ES.Build.Signing.Data.Enums;
using HashAlgorithm = Signing.Data.Enums.HashAlgorithm;

/// <summary>
/// A class defining a certificate requester. This class is responsible for creating public/private key pairs and generating corresponding certificate requests for CAs.
/// ECC certificates, and certificates not updated by MSPKI are not supported.
/// </summary>
public static class CertificateRequestHelper
{
    /// <summary>
    /// The default key length for RSA certificates. This value is used when the key length is not specified in the CertificateInfo.
    /// </summary>
    public static int DefaultRsaKeyLength { get; } = 2048;

    /// <summary>
    /// The default key length for ECC certificates. This value is used when the key length is not specified in the CertificateInfo.
    /// </summary>
    public static int DefaultEccKeyLength { get; } = 521;

    internal static readonly string ProviderName = "Microsoft Enhanced Cryptographic Provider v1.0";
    internal static readonly string RequestClientName = "Windows Build Signing Certificate Requester";

    /// <summary>
    /// https://security.stackexchange.com/questions/31476/enhanced-key-usage-vs-extended-key-usage
    /// </summary>
    public const string EkuOID = "2.5.29.37";

    /// <summary>
    /// https://learn.microsoft.com/en-us/openspecs/windows_protocols/ms-wcce/a5eaae36-e9f3-4dc5-a687-bfa7115954f1
    /// </summary>
    public const string EnrollmentCryptoProviderOID = "1.3.6.1.4.1.311.13.2.2";

    /// <summary>
    /// https://learn.microsoft.com/en-us/windows/win32/seccrypto/constants-for-netscape-extensions
    /// </summary>
    public const string NetscapeCommentsOID = "2.16.840.1.113730.1.13";

    /// <summary>
    /// https://learn.microsoft.com/en-us/openspecs/windows_protocols/ms-wcce/7c677cba-030d-48be-ba2b-01e407705f34?redirectedfrom=MSDN
    /// </summary>
    public const string OSVersionOID = "1.3.6.1.4.1.311.13.2.3";

    /// <summary>
    /// https://learn.microsoft.com/en-us/openspecs/windows_protocols/ms-wcce/a5eaae36-e9f3-4dc5-a687-bfa7115954f1
    /// </summary>
    public const string ProviderNameOID = "1.3.6.1.4.1.311.13.2.2";

    /// <summary>
    /// https://learn.microsoft.com/en-us/openspecs/windows_protocols/ms-wcce/92f07a54-2889-45e3-afd0-94b60daa80ec
    /// </summary>
    public const string EnrollKeyValuePairOID = "1.3.6.1.4.1.311.13.2.1";

    /// <summary>
    /// https://learn.microsoft.com/en-us/openspecs/windows_protocols/ms-wcce/3aec3e50-511a-42f9-a5d5-240af503e470
    /// </summary>
    public const string TemplateNameOID = "1.3.6.1.4.1.311.20.2";

    /// <summary>
    /// https://learn.microsoft.com/en-us/openspecs/windows_protocols/ms-wcce/9da866e5-9ce9-4a83-9064-0d20af8b2ccf
    /// </summary>
    public const string TemplateInfoOID = "1.3.6.1.4.1.311.21.7";

    /// <summary>
    /// https://learn.microsoft.com/en-us/openspecs/windows_protocols/ms-wcce/64e5ff6d-c6dd-4578-92f7-b3d895f9b9c7
    /// </summary>
    public const string RequestClientOID = "1.3.6.1.4.1.311.21.20";

    /// <summary>
    /// OID for RSA keys
    /// </summary>
    public const string RsaOid = "1.2.840.113549.1.1.1";

    /// <summary>
    /// OID for ECC keys
    /// </summary>
    public const string EccOid = "1.2.840.10045.2.1";

    // Mapping of supported AlgorithmTypes to HashAlgorithmNames
    internal static Dictionary<HashAlgorithm, HashAlgorithmName> AlgorithmTypeNameMap = new()
    {
        { HashAlgorithm.Sha256, HashAlgorithmName.SHA256 },
        { HashAlgorithm.Sha384, HashAlgorithmName.SHA384 }
    };

    // Mapping of supported AlgorithmTypes to MLDsaAlgorithm
    internal static Dictionary<AlgorithmType, MLDsaAlgorithm> AlgorithmTypeToMLDsaType = new()
    {
        { AlgorithmType.MLDsa44, MLDsaAlgorithm.MLDsa44 },
        { AlgorithmType.MLDsa65, MLDsaAlgorithm.MLDsa65 },
        { AlgorithmType.MLDsa87, MLDsaAlgorithm.MLDsa87 }
    };

    /// <summary>
    /// Generates a CertificateRequestSubmission for each certificate needed to build Windows. Filters out certificates that are not updated with MSPKI or are ECC certificates.
    /// </summary>
    /// <param name="certComments">String to include in the Netscape Comments X509Extension</param>
    /// <param name="logger">Logger to write events to</param>
    /// <returns>Array of CertificateRequestSubmissions objects with all necessary information to submit a public key signing request to a CA</returns>
    public static ICertificateRequestSubmission[] GenerateCertificateSubmissions(string certComments = "", ILogger? logger = null)
    {
        EkuValueProvider ekuProvider = new(ResourceConstants.EkuValuesFilePath);
        string certInfoFolder = ResourceConstants.CertificateInfoFolderPath;
        CertificateInfoProvider certInfoProvider = new(ekuProvider, certInfoFolder);
        return GenerateCertificateSubmissions(certInfoProvider, certComments, logger);
    }

    /// <summary>
    /// Generates a CertificateRequestSubmission for each CertificateInfo in certInfos. Filters out certificates that are not updated with MSPKI or are ECC certificates.
    /// </summary>
    /// <param name="certProvider">CertificateProvider to supply certificate infos</param>
    /// <param name="certComments">String to include in the Netscape Comments X509Extension</param>
    /// <param name="logger">Logger to write events to</param>
    /// <returns>Array of CertificateRequestSubmissions objects with all necessary information to submit a public key signing request to a CA</returns>
    /// <exception cref="ArgumentException">Can be thrown when no certificate infos are provided</exception>
    public static ICertificateRequestSubmission[] GenerateCertificateSubmissions(ICertificateInfoProvider certProvider, string certComments = "", ILogger? logger = null)
        => GenerateCertificateSubmissions([.. certProvider.GetAllCertificateInfos()], certComments, logger);

    /// <summary>
    /// Generates a CertificateRequestSubmission for each CertificateInfo in certInfos. Filters out certificates that are not updated with MSPKI or are ECC certificates.
    /// </summary>
    /// <param name="certInfos">The CertificateInfos to build the requests from</param>
    /// <param name="certComments">String to include in the Netscape Comments X509Extension</param>
    /// <param name="logger">Logger to write events to</param>
    /// <returns>Array of CertificateRequestSubmissions objects with all necessary information to submit a public key signing request to a CA</returns>
    /// <exception cref="ArgumentException">Can be thrown when certInfo is empty</exception>
    /// <exception cref="ArgumentNullException">Can be thrown when certInfo is null</exception>
    public static ICertificateRequestSubmission[] GenerateCertificateSubmissions(CertificateInfo[] certInfos, string certComments = "", ILogger? logger = null)
    {
        ArgumentNullException.ThrowIfNull(certInfos, nameof(certInfos));
        logger?.LogInformation($"Generating {certInfos.Length} certificate request(s)...");

        if (certInfos.Length == 0)
        {
            string msg = $"{nameof(GenerateCertificateSubmissions)}: No certificates to generate requests for.";
            logger?.LogWarning(msg);
            throw new ArgumentException(msg);
        }

        // Generate the .req files
        ICertificateRequestSubmission[] requests = new ICertificateRequestSubmission[certInfos.Length];

        // Technical Notes:
        // We know exactly how many elements we should be getting back, so no need to use
        // a data structure with synchronization overhead like ConcurrentDictionary or ConcurrentBag.
        // Technically those data structures are not intended for this scenario anyway, and can cause undefined behavior
        // leading to duplicates and missing elements. Technically you could use Linq's AsParallel.Select() to achieve
        // the transformation, but it is not as performant.
        Parallel.For(0, certInfos.Length, i =>
        {
            try
            {
                requests[i] = GenerateCertificateSubmission(certInfos[i], certComments, logger) ?? throw new NullReferenceException();
            }
            catch (Exception e)
            {
                logger?.LogWarning(e, $"Failed to generate request for {certInfos[i].Name}");
                throw;
            }
        });

        return [.. requests];
    }

    /// <summary>
    /// Generates a CertificateRequestSubmission for the given certificate info.
    /// </summary>
    /// <param name="certInfo">The CertificateInfo to build the request from</param>
    /// <param name="certComments">String to include in the Netscape Comments X509Extension</param>
    /// <param name="logger">Logger to write events to</param>
    /// <returns>CertificateRequestSubmission object with all necessary information to submit a public key signing request to a CA</returns>
    /// <exception cref="ArgumentNullException">Can be thrown when certInfo is null</exception>
    public static ICertificateRequestSubmission GenerateCertificateSubmission(
        CertificateInfo certInfo,
        string certComments = "",
        ILogger? logger = null)
    {
        ArgumentNullException.ThrowIfNull(certInfo, nameof(certInfo));

        logger?.Log(LogLevel.Debug, $"Generating request for {certInfo.Name}...");

        ICertificateRequestSubmission certificateSubmission;

#pragma warning disable CS0618 // Type or member is obsolete
        switch (certInfo.AlgorithmType)
        {
            case AlgorithmType.RSA:
            case AlgorithmType.Sha1:
            case AlgorithmType.Sha2:
            case AlgorithmType.Sha1And2:
            case AlgorithmType.Sha384:
                certificateSubmission = new RsaX509RequestSubmission(certInfo);
                break;
            case AlgorithmType.MLDsa44:
            case AlgorithmType.MLDsa65:
            case AlgorithmType.MLDsa87:
                certificateSubmission = new MLDsaX509RequestSubmission(certInfo);
                break;
            case AlgorithmType.Ecc:
                certificateSubmission = new ECDsaX509RequestSubmission(certInfo);
                break;
            default:
                throw new ArgumentException($"GenerateCertificateSubmissionAlgorithm type {certInfo.AlgorithmType} not supported by {nameof(CertificateRequestHelper)}");
        }
#pragma warning restore CS0618 // Type or member is obsolete

        // Fill out the request
        BuildCertificateRequest(certificateSubmission, certComments, logger);
        return certificateSubmission;
    }

    /// <summary>
    /// Fills out the certificate request using the PKCS#10 Request Format.
    /// https://learn.microsoft.com/en-us/openspecs/windows_protocols/ms-wcce/0f92ce74-f921-41d8-8a1b-a6814d4e7fa7
    /// </summary>
    /// <param name="certificateSubmission"> The ICertificateRequestSubmission describing the request.</param>
    /// <param name="certComments">String to include in the Netscape Comments X509Extension</param>
    /// <param name="logger">Logger to write events to</param>
    /// <returns>CertificateRequest based on the provided certificate info and RSA</returns>
    /// <exception cref="ArgumentNullException">Can be thrown when certInfo or rsa is null</exception>
    public static CertificateRequest BuildCertificateRequest(
        ICertificateRequestSubmission certificateSubmission,
        string certComments = "",
        ILogger? logger = null)
    {
        CertificateRequest request = certificateSubmission.Request;
        CertificateInfo certInfo = certificateSubmission.SourceCertInfo;

        logger?.Log(LogLevel.Debug, $"Encoding ASN.1 certificate data for \"{certInfo.Name}\".\nCertificate comments: \"{certComments}\"");

        // Setup writer to encode ASN.1 attributes
        // Each field in the request, identified by an OID, represents an ASN.1 encoded data object.
        // Some fields are automatically generated by the CertificateRequest class, such as ekus and key usage flags.
        // Other fields must be manually encoded and added to the request as either an extension or as a request attribute.
        // Each field has its own structure as defined by the Windows Client Certificate Enrollment Protocol
        // https://learn.microsoft.com/en-us/openspecs/windows_protocols/ms-wcce/446a0fca-7f27-4436-965d-191635518466
        AsnWriter asnWriter = new(AsnEncodingRules.DER);

        // Set fields for a leaf node signing certificate.
        request.CertificateExtensions.Add(
            X509BasicConstraintsExtension.CreateForEndEntity(true));

        request.CertificateExtensions.Add(
            new X509KeyUsageExtension(X509KeyUsageFlags.DigitalSignature, true));

        request.CertificateExtensions.Add(
            new X509SubjectKeyIdentifierExtension(request.PublicKey, false));

        // EKUs as OIDs
        OidCollection ekus = [];
        foreach (EnhancedKeyUsage eku in certInfo.Ekus)
        {
            ekus.Add(new Oid(eku.Value, eku.Type));
        }

        // Add EKUs to the request
        X509EnhancedKeyUsageExtension ekuExt = new(ekus, false);
        request.CertificateExtensions.Add(ekuExt);

        // Add template name to the request, if present
        if (!string.IsNullOrWhiteSpace(certInfo.TemplateName))
        {
            asnWriter.WriteCharacterString(UniversalTagNumber.UTF8String, certInfo.TemplateName);
            request.CertificateExtensions.Add(
                new X509Extension(
                    new AsnEncodedData(
                        new Oid(TemplateNameOID),
                        asnWriter.Encode()),
                    false));

            asnWriter.Reset();

            // Add the template name as a request attribute as well since that's what the old requests did
            asnWriter.PushSequence();
            asnWriter.WriteCharacterString(UniversalTagNumber.BMPString, "CertificateTemplate");
            asnWriter.WriteCharacterString(UniversalTagNumber.BMPString, certInfo.TemplateName);
            asnWriter.PopSequence();
            request.OtherRequestAttributes.Add(
                new AsnEncodedData(
                    new Oid(EnrollKeyValuePairOID),
                    asnWriter.Encode()));

            asnWriter.Reset();
        }

        // TODO: Find a more appropriate way to add comments as an extension. Maybe use the SubjectAltName extension?
        // Add any additional comments that will be viewable on the certificate 
        if (!string.IsNullOrWhiteSpace(certComments))
        {
            asnWriter.WriteCharacterString(UniversalTagNumber.UTF8String, certComments);
            request.CertificateExtensions.Add(
                new X509Extension(
                    new AsnEncodedData(
                        new Oid(NetscapeCommentsOID),
                        asnWriter.Encode()),
                    false));

            asnWriter.Reset();
        }

        // Write additional request attributes
        // Add OS Version to the request
        asnWriter.WriteCharacterString(UniversalTagNumber.BMPString, $"{Environment.OSVersion.Version}");
        request.OtherRequestAttributes.Add(
            new AsnEncodedData(
                new Oid(OSVersionOID),
                asnWriter.Encode()));

        asnWriter.Reset();

        // Add Request Client Information to the request
        asnWriter.PushSequence();
        asnWriter.WriteInteger(0, Asn1Tag.Integer);
        asnWriter.WriteCharacterString(UniversalTagNumber.UTF8String, $"{Environment.MachineName}");
        asnWriter.WriteCharacterString(UniversalTagNumber.UTF8String, $"{Environment.UserName}");
        asnWriter.WriteCharacterString(UniversalTagNumber.UTF8String, RequestClientName);
        asnWriter.PopSequence();
        request.OtherRequestAttributes.Add(
            new AsnEncodedData(
                new Oid(RequestClientOID),
                asnWriter.Encode()));

        asnWriter.Reset();

        // Add Provider Name to the request
        asnWriter.PushSequence();
        asnWriter.WriteInteger(2, Asn1Tag.Integer);
        asnWriter.WriteCharacterString(UniversalTagNumber.BMPString, ProviderName);
        asnWriter.WriteBitString([], 0, Asn1Tag.PrimitiveBitString);
        asnWriter.PopSequence();
        request.OtherRequestAttributes.Add(
            new AsnEncodedData(
                new Oid(ProviderNameOID),
                asnWriter.Encode()));

        asnWriter.Reset();

        logger?.Log(LogLevel.Debug, $"Successfully wrote ASN.1 request extensions and attributes for {certInfo.Name}");

        return request;
    }

    /// <summary>
    /// Creates an RSA test certificate
    /// </summary>
    /// <param name="subjectName">The subject name</param>
    /// <param name="issuingCert">The issuing certificate</param>
    /// <param name="algo">The certificate algorithm</param>
    /// <param name="keySize">The size of the key in bits</param>
    /// <returns>The certificate if created</returns>
    public static X509Certificate2 CreateRsaTestCertificate(
        string subjectName,
        X509Certificate2? issuingCert = null,
        HashAlgorithmName? algo = null,
        int keySize = 2048)
    {
        using RSA rsa = RSA.Create(keySize);
        return CreateRsaTestCertificate(subjectName, rsa, issuingCert, algo);
    }

    /// <summary>
    /// Creates an RSA test certificate
    /// </summary>
    /// <param name="subjectName">The subject name</param>
    /// <param name="rsa">The RSA key pair</param>
    /// <param name="issuingCert">The issuing certificate</param>
    /// <param name="algo">The certificate algorithm</param>
    /// <returns>The certificate if created</returns>
    public static X509Certificate2 CreateRsaTestCertificate(
        string subjectName,
        RSA rsa,
        X509Certificate2? issuingCert = null,
        HashAlgorithmName? algo = null)
    {
        algo ??= HashAlgorithmName.SHA256; // Not a compile time constant so can't make it a default parameter
        X509Certificate2? testCertificate = null;
        CertificateRequest request = new(subjectName, rsa, algo.Value, RSASignaturePadding.Pkcs1);
        request.CertificateExtensions.Add(
            new X509BasicConstraintsExtension(
                certificateAuthority: true,
                hasPathLengthConstraint: false,
                pathLengthConstraint: 0,
                critical: false));

        if (issuingCert == null)
        {
            testCertificate = request.CreateSelfSigned(DateTimeOffset.Now, DateTimeOffset.Now.AddYears(1));
        }
        else
        {
            // Generate a serial number for the new certificate
            byte[] serialNumber = new byte[8];
            RandomNumberGenerator.Fill(serialNumber);
            X509Certificate2 cert = request.Create(issuingCert, issuingCert.NotBefore, issuingCert.NotAfter, serialNumber);
            testCertificate = cert.CopyWithPrivateKey(rsa);
        }

        return testCertificate;
    }

    /// <summary>
    /// Creates an ECDSA test certificate
    /// </summary>
    /// <param name="subjectName">The subject name</param>
    /// <param name="issuingCert">The issuing certificate</param>
    /// <param name="algo">The certificate algorithm</param>
    /// <returns>The certificate if created</returns>
    public static X509Certificate2 CreateECDsaTestCertificate(
        string subjectName,
        X509Certificate2? issuingCert = null,
        HashAlgorithmName? algo = null)
    {
        using ECDsa ecdsa = ECDsa.Create();
        return CreateECDsaTestCertificate(subjectName, ecdsa, issuingCert, algo);
    }

    /// <summary>
    /// Creates an ECDSA test certificate
    /// </summary>
    /// <param name="subjectName">The subject name</param>
    /// <param name="ecdsa">The Ecc key pair</param>
    /// <param name="issuingCert">The issuing certificate</param>
    /// <param name="algo">The certificate algorithm</param>
    /// <returns>The certificate if created</returns>
    public static X509Certificate2 CreateECDsaTestCertificate(
        string subjectName,
        ECDsa ecdsa,
        X509Certificate2? issuingCert = null,
        HashAlgorithmName? algo = null)
    {
        algo ??= HashAlgorithmName.SHA256; // Not a compile time constant so can't make it a default parameter
        X509Certificate2? testCertificate = null;
        CertificateRequest request = new(subjectName, ecdsa, algo.Value);
        request.CertificateExtensions.Add(
            new X509BasicConstraintsExtension(
                certificateAuthority: true,
                hasPathLengthConstraint: false,
                pathLengthConstraint: 0,
                critical: false));

        if (issuingCert == null)
        {
            testCertificate = request.CreateSelfSigned(DateTimeOffset.Now, DateTimeOffset.Now.AddYears(1));
        }
        else
        {
            // Generate a serial number for the new certificate
            byte[] serialNumber = new byte[8];
            RandomNumberGenerator.Fill(serialNumber);
            X509Certificate2 cert = request.Create(issuingCert, issuingCert.NotBefore, issuingCert.NotAfter, serialNumber);
            testCertificate = cert.CopyWithPrivateKey(ecdsa);
        }

        return testCertificate;
    }

#pragma warning disable SYSLIB5006 // Type is for evaluation purposes only and is subject to change or removal in future updates. Suppress this diagnostic to proceed.
    /// <summary>
    /// Creates an MLDsa test certificate
    /// </summary>
    /// <param name="subjectName">The subject name</param>
    /// <param name="issuingCert">The issuing certificate</param>
    /// <param name="algo">The certificate algorithm</param>
    /// <returns>The certificate if created</returns>
    public static X509Certificate2 CreateMLDsaTestCertificate(
        string subjectName,
        X509Certificate2? issuingCert = null,
        MLDsaAlgorithm? algo = null)
    {
        using MLDsa mldsa = MLDsa.GenerateKey(algo ?? MLDsaAlgorithm.MLDsa65);
        return CreateMLDsaTestCertificate(subjectName, mldsa, issuingCert);
    }

    /// <summary>
    /// Creates an MLDsa test certificate
    /// </summary>
    /// <param name="subjectName">The subject name</param>
    /// <param name="mldsa">The MLDsa key pair</param>
    /// <param name="issuingCert">The issuing certificate</param>
    /// <returns>The certificate if created</returns>
    public static X509Certificate2 CreateMLDsaTestCertificate(
        string subjectName,
        MLDsa mldsa,
        X509Certificate2? issuingCert = null)
    {
        X509Certificate2? testCertificate = null;
        CertificateRequest request = new(subjectName, mldsa);
        request.CertificateExtensions.Add(
            new X509BasicConstraintsExtension(
                certificateAuthority: true,
                hasPathLengthConstraint: false,
                pathLengthConstraint: 0,
                critical: false));
        if (issuingCert == null)
        {
            testCertificate = request.CreateSelfSigned(DateTimeOffset.Now, DateTimeOffset.Now.AddYears(1));
        }
        else
        {
            // Generate a serial number for the new certificate
            byte[] serialNumber = new byte[8];
            RandomNumberGenerator.Fill(serialNumber);

            // Generate the certificate
            X509SignatureGenerator sigGenerator = X509SignatureGenerator.CreateForMLDsa(issuingCert.GetMLDsaPrivateKey());
            X509Certificate2 cert = request.Create(issuingCert.IssuerName, sigGenerator, issuingCert.NotBefore, issuingCert.NotAfter, serialNumber);
            testCertificate = cert.CopyWithPrivateKey(mldsa);
        }

        return testCertificate;
    }

    /// <summary>
    /// Merges the signed public key with the private key to create a certificate. Uses CertificateRequestData.Name as the friendly name.
    /// </summary>
    /// <param name="signedCert">A public certificate that has been signed by a CA</param>
    /// <param name="privateCert">A private certificate that contains the private key</param>
    /// <returns>A new X509Certificate2 object representing the certificate that was passed in, including its private key</returns>
    /// <exception cref="ArgumentNullException">Can be thrown when signed public key is null</exception>
    /// <exception cref="CryptographicException">Can be thrown on failure to retrieve private key</exception>
    public static X509Certificate2 Merge(X509Certificate2 signedCert, X509Certificate2 privateCert)
    {
        ArgumentNullException.ThrowIfNull(signedCert, nameof(signedCert));
        ArgumentNullException.ThrowIfNull(privateCert, nameof(privateCert));

        return !signedCert.GetPublicKeyString().EqualsIgnoreCase(privateCert.GetPublicKeyString())
            ? throw new CryptographicException($"Public key of signed certificate does not match private certificate.", nameof(signedCert))
            : signedCert.GetRSAPublicKey() is not null
                ? Merge(signedCert, privateCert.GetRSAPrivateKey())
                : signedCert.GetECDsaPublicKey() is not null
                    ? Merge(signedCert, privateCert.GetECDsaPrivateKey())
                    : signedCert.GetMLDsaPublicKey() is not null
                        ? Merge(signedCert, privateCert.GetMLDsaPrivateKey())
                        : throw new ArgumentException($"Unrecognized key type OID: {signedCert.PublicKey.Oid.Value}");
    }

    /// <summary>
    /// Merges the signed public key with the private key to create a certificate.
    /// </summary>
    /// <param name="signedCert"></param>
    /// <param name="key"></param>
    /// <returns></returns>
    /// <exception cref="ArgumentException"></exception>
    public static X509Certificate2 Merge(X509Certificate2 signedCert, AsymmetricAlgorithm key)
    {
        ArgumentNullException.ThrowIfNull(signedCert, nameof(signedCert));
        ArgumentNullException.ThrowIfNull(key, nameof(key));
        string keyTypeOid = signedCert.PublicKey.Oid.Value ?? throw new ArgumentException($"Could not determine key type of signed certificate.", nameof(signedCert));

        return signedCert.GetRSAPublicKey() is not null && key is RSA
            ? signedCert.CopyWithPrivateKey((RSA)key)
            : signedCert.GetECDsaPublicKey() is not null && key is ECDsa
                ? signedCert.CopyWithPrivateKey((ECDsa)key)
                : throw new ArgumentException($"{nameof(AsymmetricAlgorithm)} key was of type {(key.SignatureAlgorithm)}, but certificate key is: {keyTypeOid}");
    }

    /// <summary>
    /// Merges the signed public key with the private key to create a certificate.
    /// </summary>
    /// <param name="signedCert"></param>
    /// <param name="key"></param>
    /// <returns></returns>
    /// <exception cref="ArgumentException"></exception>
    public static X509Certificate2 Merge(X509Certificate2 signedCert, MLDsa key)
    {
        ArgumentNullException.ThrowIfNull(signedCert, nameof(signedCert));
        ArgumentNullException.ThrowIfNull(key, nameof(key));
        string keyTypeOid = signedCert.PublicKey.Oid.Value ?? throw new ArgumentException($"Could not determine key type of signed certificate.", nameof(signedCert));

        return signedCert.GetMLDsaPublicKey() is not null 
            ? signedCert.CopyWithPrivateKey(key)
            : throw new ArgumentException($"{nameof(MLDsa)} key was of type {(key.Algorithm)}, but certificate key is: {keyTypeOid}");
    }
#pragma warning restore SYSLIB5006 // Type is for evaluation purposes only and is subject to change or removal in future updates. Suppress this diagnostic to proceed.


    /// <summary>
    /// Returns true if the key algorithm is ECC 
    /// </summary>
    /// <param name="key">The X509Certificate2 object to check</param>
    /// <returns>Boolindicating if the key uses an ECC algorithm type</returns>
    public static bool IsEcc(PublicKey key)
        => key.Oid.Value == EccOid;
}