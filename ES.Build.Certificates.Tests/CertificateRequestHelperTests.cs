// <copyright file="CertificateRequestHelperTests.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Certificates.Tests;

using ES.Build.Signing.Data.DataModels;
using ES.Build.Signing.Data.Enums;
using ES.Build.Signing.Library;
using ES.Build.Signing.Utilities;

[TestClass]
public class CertificateRequestHelperTests : CertificateRequestTestBase
{
    /// <summary>
    /// Validates error handling when no certificates are provided.
    /// </summary>
    [TestMethod]
    public void BadCertificateInfosFail_Test()
    {
        // empty cert info list
        ArgumentException ex1 = Assert.ThrowsException<ArgumentException>(() => CertificateRequestHelper.GenerateCertificateSubmissions([]));
        Assert.AreEqual("GenerateCertificateSubmissions: No certificates to generate requests for.", ex1.Message);

        // null cert info list
        ArgumentNullException ex2 = Assert.ThrowsException<ArgumentNullException>(() => CertificateRequestHelper.GenerateCertificateSubmission(null!));
        Assert.AreEqual("Value cannot be null. (Parameter 'certInfo')", ex2.Message);
    }

    /// <summary>
    /// Validates that sign tool can identify our certificates by template name.
    /// </summary>
    [TestMethod]
    public void SignToolCanUseTemplateName_Test()
    {
        // Clear out any existing certs with the testing friendly name
        RemoveTestCertificates([CertEnrollReqStore]);
        string customTemplateName = CustomTemplateName + Guid.NewGuid();

        // SignTool path and arguments
        string signToolPath = Path.Combine(AssemblyPath, "external", "DesktopSigningTools", "signtool.exe");
        string fileToSign = Path.Combine(AssemblyPath, "external", "DesktopSigningTools", "makecat.exe");
        string signToolArgs = $"sign /v /debug /a /fd SHA256 /c {customTemplateName} /s {CertEnrollReqStore} {fileToSign}";

        // This should fail because there is no certificate with CertificateTemplate={customTemplateName} in the store.
        ProcessHelper processHelper = new();
        ProcessHelperResult result = processHelper.Execute(signToolPath, signToolArgs);
        Assert.IsFalse(result.Succeeded, string.Join("\n", result.AllStandardOutputLines));

        try
        {
            CertificateInfo certInfo = TestCertInfoProvider.GetCertificateInfo("CustomTemplate");
            certInfo.TemplateName = customTemplateName;

            ICertificateRequestSubmission certReqData = CertificateRequestHelper.GenerateCertificateSubmission(certInfo, TestCertificateComment);

            Assert.IsNotNull(certReqData);
            using X509Certificate2 root = CertificateRequestHelper.CreateRsaTestCertificate(UnitTestRootName);

            CertificateRequest request = CertificateRequest.LoadSigningRequestPem(
                certReqData.Request.CreateSigningRequestPem(),
                CertificateRequestHelper.AlgorithmTypeNameMap[certInfo.HashAlgorithm.Value],
                CertificateRequestLoadOptions.UnsafeLoadCertificateExtensions,
                RSASignaturePadding.Pkcs1);

            using X509Certificate2 signedPub = request.Create(root, root.NotBefore, root.NotAfter, [1, 2, 3, 4]);
            using X509Certificate2 mergedCert = certReqData.Merge(signedPub);

            Pkcs12LoaderLimits limits = new()
            {
                // Preserves the certificate alias, also known as the friendly name.
                PreserveCertificateAlias = true
            };
            using X509Certificate2 exportableCert = X509CertificateLoader.LoadPkcs12(
                mergedCert.Export(X509ContentType.Pfx, string.Empty),
                string.Empty,
                X509KeyStorageFlags.Exportable | X509KeyStorageFlags.UserKeySet | X509KeyStorageFlags.PersistKeySet,
                limits);

            exportableCert.FriendlyName = certInfo.Name + TestFriendlySuffix;

            CertificateFileAndStoreWrapper storeWrapper = new();
            storeWrapper.InstallCertificates([exportableCert], CertEnrollReqStore, StoreLocation.CurrentUser);

            // SignTool should now succeed because the certificate with the required template is in the store.
            result = processHelper.Execute(TimeSpan.MaxValue, signToolPath, signToolArgs, Console.WriteLine);
            Assert.IsTrue(result.Succeeded, string.Join("\n", result.AllStandardOutputLines));

            // X509CertificateLoader does not support loading cert from signed file https://github.com/dotnet/runtime/discussions/108740
            // Suppress warning until we have a better way to do this.
#pragma warning disable SYSLIB0057
            // Verify that signed files have embedded certificate comment.
            X509Certificate2 embeddedCertificate = new(X509Certificate.CreateFromSignedFile(fileToSign));
#pragma warning restore SYSLIB0057
            X509Extension comment = embeddedCertificate.Extensions.Where(ext => ext.Oid.Value == CertificateRequestHelper.NetscapeCommentsOID).FirstOrDefault();
            Assert.AreEqual(TestCertificateComment, comment.Format(false));
        }
        catch(Exception e)
        {
            Console.WriteLine(e);
            throw;
        }
        finally
        {
            // Clean up the test certificates.
            RemoveTestCertificates([CertEnrollReqStore]);
        }
    }

    /// <summary>
    /// Validates that sign tool can use mldsa certificates to sign.
    /// </summary>
    [TestMethod]
    public void SignToolMLDsa_Test()
    {
        if (!MLDsa.IsSupported)
        {
            Assert.Inconclusive("MLDsa is not supported on this platform, skipping test.");
        }

        // Clear out any existing certs with the testing friendly name
        RemoveTestCertificates([CertEnrollReqStore]);
        string customTemplateName = CustomTemplateName + Guid.NewGuid();

        // SignTool path and arguments
        string signToolPath = Path.Combine(AssemblyPath, "external", "DesktopSigningTools", "signtool.exe");
        string fileToSign = Path.Combine(AssemblyPath, "external", "DesktopSigningTools", "makecat.exe");
        string signToolArgs = $"sign /v /debug /a /fd SHA384 /c {customTemplateName} /s {CertEnrollReqStore} {fileToSign}";

        // This should fail because there is no certificate with CertificateTemplate={customTemplateName} in the store.
        ProcessHelper processHelper = new();
        ProcessHelperResult result = processHelper.Execute(signToolPath, signToolArgs);
        Assert.IsFalse(result.Succeeded, string.Join("\n", result.AllStandardOutputLines));

        try
        {
            CertificateInfo certInfo = TestCertInfoProvider.GetCertificateInfo("MLDsa");
            certInfo.TemplateName = customTemplateName;
            certInfo.AlgorithmType = AlgorithmType.MLDsa65;

            ICertificateRequestSubmission certReqData = CertificateRequestHelper.GenerateCertificateSubmission(certInfo, TestCertificateComment);

            Assert.IsNotNull(certReqData);
            using X509Certificate2 root = CertificateRequestHelper.CreateMLDsaTestCertificate(UnitTestRootName, algo: MLDsaAlgorithm.MLDsa65);

#pragma warning disable SYSLIB5006 // Type is for evaluation purposes only and is subject to change or removal in future updates. Suppress this diagnostic to proceed.
            X509SignatureGenerator sigGenerator = X509SignatureGenerator.CreateForMLDsa(root.GetMLDsaPrivateKey());
#pragma warning restore SYSLIB5006 // Type is for evaluation purposes only and is subject to change or removal in future updates. Suppress this diagnostic to proceed.
            CertificateRequest request = CertificateRequest.LoadSigningRequestPem(
                certReqData.Request.CreateSigningRequestPem(),
                new(MLDsaAlgorithm.MLDsa65.ToString()),
                CertificateRequestLoadOptions.UnsafeLoadCertificateExtensions);

            using X509Certificate2 signedPub = request.Create(root.IssuerName, sigGenerator, root.NotBefore, root.NotAfter, [1, 2, 3, 4]);
            using X509Certificate2 mergedCert = certReqData.Merge(signedPub);
            using X509Certificate2 exportableCert = X509CertificateLoader.LoadPkcs12(
                mergedCert.Export(X509ContentType.Pfx, string.Empty),
                string.Empty,
                X509KeyStorageFlags.Exportable | X509KeyStorageFlags.UserKeySet | X509KeyStorageFlags.PersistKeySet,
                new Pkcs12LoaderLimits
                {
                    PreserveCertificateAlias = true,
                });

            exportableCert.FriendlyName = certInfo.Name + TestFriendlySuffix;

            CertificateFileAndStoreWrapper storeWrapper = new();
            storeWrapper.InstallCertificates([exportableCert], CertEnrollReqStore, StoreLocation.CurrentUser);

            // SignTool should now succeed because the certificate with the required template is in the store.
            result = processHelper.Execute(TimeSpan.MaxValue, signToolPath, signToolArgs, Console.WriteLine);
            Assert.IsTrue(result.Succeeded, $"SignTool ExitCode: {result.ReturnCode}\nstdout:\n{string.Join("\n", result.AllStandardOutputLines)}");

            // X509CertificateLoader does not support loading cert from signed file https://github.com/dotnet/runtime/discussions/108740
            // Suppress warning until we have a better way to do this.
            // Verify that signed files have embedded certificate comment.
#pragma warning disable SYSLIB0057 // Type or member is obsolete
            X509Certificate2 embeddedCertificate = new(X509Certificate.CreateFromSignedFile(fileToSign));
#pragma warning restore SYSLIB0057 // Type or member is obsolete
            X509Extension comment = embeddedCertificate.Extensions.Where(ext => ext.Oid.Value == CertificateRequestHelper.NetscapeCommentsOID).FirstOrDefault();
            Assert.AreEqual(TestCertificateComment, comment.Format(false));
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            throw;
        }
        finally
        {
            // Clean up the test certificates.
            RemoveTestCertificates([CertEnrollReqStore]);
        }
    }

    /// <summary>
    /// Also ensures that the certificate requests can be fulfilled by a CA and the resulting certificate looks and behaves as expected.
    /// </summary>
    [TestMethod]
    public void CertRequestMatchesPriorVersionEndToEnd_Test()
    {
        var certRequests = CertificateRequestHelper.GenerateCertificateSubmissions(TestCertificateComment);
        Assert.AreEqual(RequestableCertificatesCount, certRequests.Length);

        string oldRequestPEM;
        CertificateRequest oldRequest;
        CertificateRequest newRequest;

        // Test CA
        using X509Certificate2? root = CertificateRequestHelper.CreateRsaTestCertificate(UnitTestRootName);

        // Filtering out "new" certificates that do not have a baseline to compare against.
        // TODO: What kind of validation do we want to do for these new certificates?
        certRequests = [.. certRequests.Where(certReq =>
            !certReq.SourceCertInfo.Name.StartsWith("MarinerSha2") &&
            !certReq.SourceCertInfo.Name.StartsWith("Drtm") &&
            !certReq.SourceCertInfo.Name.StartsWith("WpOem") &&
            !certReq.SourceCertInfo.Name.Equals("RevokeStlSha2p7") &&
            !certReq.SourceCertInfo.Name.Equals("SbcpSupplementalSha2p7") &&
            !certReq.SourceCertInfo.Name.Equals("SecureBootVarsSha2p7"))];

        foreach (ICertificateRequestSubmission certRequestData in certRequests)
        {
            CertificateInfo certInfo = certRequestData.SourceCertInfo;
            Console.WriteLine($"Validating {certInfo.Name}");

            // Old requests always used SHA256.
            oldRequestPEM = File.ReadAllText(Path.Combine(OldRequestFolderPath, Path.ChangeExtension(certInfo.FileName, LegacyRequestExt)));
            oldRequest = CertificateRequest.LoadSigningRequestPem(oldRequestPEM, HashAlgorithmName.SHA256, CertificateRequestLoadOptions.UnsafeLoadCertificateExtensions);

            // New requests can have dynamic algorithm.
            HashAlgorithmName expectedAlgorithm = CertificateRequestHelper.AlgorithmTypeNameMap[certInfo.HashAlgorithm.Value];
            newRequest = CertificateRequest.LoadSigningRequestPem(certRequestData.Request.CreateSigningRequestPem(), expectedAlgorithm, CertificateRequestLoadOptions.UnsafeLoadCertificateExtensions, RSASignaturePadding.Pkcs1);

            ValidateRequestAgainstLegacy(newRequest, oldRequest);

            // Fulfill CA Request (sign public key and create certificate)
            using X509Certificate2 newPublicTestCert = newRequest.Create(root, root.NotBefore, root.NotAfter, new byte[] { 1, 2, 3, 4 });

            // The certificate store will do this part automatically when you manually install a certificate.
            using X509Certificate2 mergedPrivateCert = certRequestData.Merge(newPublicTestCert);

            ValidatePrivateCertificate(mergedPrivateCert, certInfo);
        }
    }

    /// <summary>
    /// Also ensures that the certificate requests can be fulfilled by a CA and the resulting certificate looks and behaves as expected.
    /// </summary>
    [TestMethod]
    [DataRow(ResourceConstants.CertificateInfoFolderPath)]
    [DataRow(ResourceConstants.Sha384CertificateInfoFolderPath)]
    [DataRow(ResourceConstants.MLDsa44CertificateInfoFolderPath)]
    [DataRow(ResourceConstants.MLDsa65CertificateInfoFolderPath)]
    public void CertRequestMatchesCertificateInfo(string certInfoPath)
    {
        if (!MLDsa.IsSupported && certInfoPath.Contains("mldsa", StringComparison.InvariantCultureIgnoreCase))
        {
            Assert.Inconclusive("MLDsa is not supported on this platform, skipping test.");
        }

        EkuValueProvider ekuProvider = new(ResourceConstants.EkuValuesFilePath);
        CertificateInfoProvider certInfoProvider = new(ekuProvider, certInfoPath);
        ICertificateRequestSubmission[] certRequests =
            CertificateRequestHelper.GenerateCertificateSubmissions(certInfoProvider, TestCertificateComment);

        CertificateRequest newRequest;

        // Test RSA CA
        using X509Certificate2? rsaRoot = CertificateRequestHelper.CreateRsaTestCertificate(UnitTestRootName, null, HashAlgorithmName.SHA384, 4096);

        // Test ECC CA
        using X509Certificate2? eccRoot = CertificateRequestHelper.CreateECDsaTestCertificate(UnitTestRootName);

        // Test MLDsa CA
        using X509Certificate2? mldsaRoot = MLDsa.IsSupported
            ? CertificateRequestHelper.CreateMLDsaTestCertificate(UnitTestRootName, algo: MLDsaAlgorithm.MLDsa65)
            : null;

        foreach (ICertificateRequestSubmission certRequestData in certRequests)
        {
            CertificateInfo certInfo = certRequestData.SourceCertInfo;
            Console.WriteLine($"Validating {certInfo.Name}");

            // New requests can have dynamic algorithm.
            bool isMLDsa = certInfo.AlgorithmType is AlgorithmType.MLDsa44 or AlgorithmType.MLDsa65 or AlgorithmType.MLDsa87;
            RSASignaturePadding? rsaPadding = certInfo.AlgorithmType == AlgorithmType.Ecc || isMLDsa ? null : RSASignaturePadding.Pkcs1;
            HashAlgorithmName expectedAlgorithm = isMLDsa
                // For pure-MLDsa and related algorithms, there is no hash algorithm.
                // In practice, the parameter must be set anyway for `CertificateRequest.LoadSigningRequestPem`.
                // Internally, .NET will throw this away entirely when actually creating the certificate:
                // https://www.ietf.org/archive/id/draft-salter-lamps-cms-ml-dsa-00.html#name-pure-mode-vs-pre-hash-mode
                // https://source.dot.net/System.Security.Cryptography/R/fe100c08778d2f13.html
                // https://source.dot.net/#System.Security.Cryptography/System/Security/Cryptography/X509Certificates/CertificateRequest.cs,359
                ? new HashAlgorithmName(CertificateRequestHelper.AlgorithmTypeToMLDsaType[certInfo.AlgorithmType].Name) 
                : CertificateRequestHelper.AlgorithmTypeNameMap[certInfo.HashAlgorithm.Value];

            // Export to PEM and reload to ensure that the request is valid, since this string
            // is the only thing that the CA will see in production.
            string pemRequest = certRequestData.Request.CreateSigningRequestPem();
            newRequest = CertificateRequest.LoadSigningRequestPem(
                pemRequest,
                expectedAlgorithm,
                CertificateRequestLoadOptions.UnsafeLoadCertificateExtensions,
                rsaPadding);

            // Validate the new request against the certificate info
            ValidateRequestAgainstCertInfo(newRequest, certInfo);

            X509Certificate2? root = isMLDsa ? mldsaRoot : certInfo.AlgorithmType == AlgorithmType.Ecc ? eccRoot : rsaRoot;

            // Generate a serial number for the new certificate
            byte[] serialNumber = new byte[8];
            RandomNumberGenerator.Fill(serialNumber);

            // Fulfill CA Request (sign public key and create certificate)
#pragma warning disable SYSLIB5006 // Type is for evaluation purposes only and is subject to change or removal in future updates. Suppress this diagnostic to proceed.
            using X509Certificate2 newPublicTestCert = isMLDsa
                ? newRequest.Create(
                    root.IssuerName,
                    X509SignatureGenerator.CreateForMLDsa(root.GetMLDsaPrivateKey()!),
                    root.NotBefore,
                    root.NotAfter,
                    serialNumber)
                : newRequest.Create(
                    root,
                    root.NotBefore,
                    root.NotAfter,
                    serialNumber);

            // The certificate store will do this part automatically when you manually install a certificate.
            using X509Certificate2 mergedPrivateCert = certRequestData.Merge(newPublicTestCert);

            // Attempt to sign the certificate with the private key
            byte[] data = new byte[32];
            RandomNumberGenerator.Fill(data);
            switch (certInfo.AlgorithmType)
            {
                case AlgorithmType.MLDsa44:
                case AlgorithmType.MLDsa65:
                case AlgorithmType.MLDsa87:
                    _ = mergedPrivateCert.GetMLDsaPrivateKey()?.SignData(data);
                    break;
                case AlgorithmType.Ecc:
                    _ = mergedPrivateCert.GetECDsaPrivateKey()?.SignData(data, expectedAlgorithm);
                    break;
                default:
                    _ = mergedPrivateCert.GetRSAPrivateKey()?.SignData(data, expectedAlgorithm, rsaPadding);
                    break;
            }
            
#pragma warning restore SYSLIB5006 // Type is for evaluation purposes only and is subject to change or removal in future updates. Suppress this diagnostic to proceed.

            ValidatePrivateCertificate(mergedPrivateCert, certInfo);
        }
    }

    /// <summary>
    /// Validates the certificate request against the certificate info.
    /// </summary>
    /// <param name="request"></param>
    /// <param name="certInfo"></param>
    public void ValidateRequestAgainstCertInfo(CertificateRequest request, CertificateInfo certInfo)
    {
        string expectedHashAlgorithm = "";
        switch (certInfo.AlgorithmType)
        {
            case AlgorithmType.MLDsa44:
                expectedHashAlgorithm = MLDsaAlgorithm.MLDsa44.Name;
                break;
            case AlgorithmType.MLDsa65:
                expectedHashAlgorithm = MLDsaAlgorithm.MLDsa65.Name;
                break;
            case AlgorithmType.MLDsa87:
                expectedHashAlgorithm = MLDsaAlgorithm.MLDsa87.Name;
                break;
            default: // Checks for RSA and ECC (AsymmetricAlgorithm keys)
                expectedHashAlgorithm = CertificateRequestHelper.AlgorithmTypeNameMap[certInfo.HashAlgorithm.Value].Name;
                bool isEcc = certInfo.AlgorithmType == AlgorithmType.Ecc;
                int expectedKeySize = certInfo.KeyLength is > 0
                    ? certInfo.KeyLength
                    : isEcc
                        ? CertificateRequestHelper.DefaultEccKeyLength
                        : CertificateRequestHelper.DefaultRsaKeyLength;
                Assert.AreEqual(expectedKeySize, isEcc ?
                    request.PublicKey.GetECDsaPublicKey().KeySize :
                    request.PublicKey.GetRSAPublicKey().KeySize);
                break;

        }
        int expectedAttributeCount = string.IsNullOrWhiteSpace(certInfo.TemplateName) ? MinimumRequestAttributesCount : MinimumRequestAttributesCount + 1;

        Assert.AreEqual(certInfo.Subject.ToString(), request.SubjectName.Name);
        Assert.AreEqual(expectedHashAlgorithm, request.HashAlgorithm.Name);

        // These attributes are always present.
        // Might want to verify specific values in the future. For now, just checking for presence
        Assert.AreEqual(expectedAttributeCount, request.OtherRequestAttributes.Count);
        Assert.IsTrue(request.OtherRequestAttributes.Any(asn => asn.Oid.Value.Equals(CertificateRequestHelper.EnrollmentCryptoProviderOID)));
        Assert.IsTrue(request.OtherRequestAttributes.Any(asn => asn.Oid.Value.Equals(CertificateRequestHelper.OSVersionOID)));
        Assert.IsTrue(request.OtherRequestAttributes.Any(asn => asn.Oid.Value.Equals(CertificateRequestHelper.RequestClientOID)));
    }

    /// <summary>
    /// Validates the certificate request against the old request.
    /// </summary>
    /// <param name="request"></param>
    /// <param name="oldRequest"></param>
    public void ValidateRequestAgainstLegacy(CertificateRequest request, CertificateRequest oldRequest)
    {
        // Subject name, public key size should match.
        Assert.AreEqual(oldRequest.SubjectName.Name, request.SubjectName.Name);
        Assert.IsTrue(oldRequest.PublicKey.GetRSAPublicKey().KeySize <= request.PublicKey.GetRSAPublicKey().KeySize, "New KeySize must be >= Old keySize");

        // Crypto provider should match.
        AsnEncodedData cryptoProvider = request.OtherRequestAttributes.FirstOrDefault(asn => asn.Oid.Value.Equals(CertificateRequestHelper.EnrollmentCryptoProviderOID));
        AsnEncodedData cryptoProviderOld = oldRequest.OtherRequestAttributes.FirstOrDefault(asn => asn.Oid.Value.Equals(CertificateRequestHelper.EnrollmentCryptoProviderOID));
        Assert.AreEqual(cryptoProviderOld.Format(true), cryptoProvider.Format(true));

        // Validate template names match. This check is very important for compatibility with legacy code that rely on specific template names.
        AsnEncodedData templateData = request.OtherRequestAttributes.FirstOrDefault(asn => asn.Oid.Value.Equals(CertificateRequestHelper.EnrollKeyValuePairOID));
        AsnEncodedData templateDataOld = oldRequest.OtherRequestAttributes.FirstOrDefault(asn => asn.Oid.Value.Equals(CertificateRequestHelper.EnrollKeyValuePairOID));
        Assert.AreEqual(templateDataOld?.Format(false), templateData?.Format(false));
    }

    public static void ValidatePrivateCertificate(X509Certificate2 cert, CertificateInfo certInfo)
    {
        int expectedExtensionCount = MinimumExtensionCount;

        Assert.IsTrue(cert.HasPrivateKey);

        // Validate template name if present in certificate info.
        if (!string.IsNullOrWhiteSpace(certInfo.TemplateName))
        {
            expectedExtensionCount++;
            AsnEncodedData templateNameData = cert.Extensions.FirstOrDefault(asn => asn.Oid.Value.Equals(CertificateRequestHelper.TemplateNameOID));
            Assert.AreEqual(certInfo.TemplateName, templateNameData.Format(false));

            // Add this back in if we need to support template OIDs in the future.
            // Validate the template oid is present in the certificate.
            //AsnEncodedData templateInfoData = cert.Extensions.FirstOrDefault(asn => asn.Oid.Value.Equals(CertificateRequester.TemplateInfoOID));
            //Assert.IsTrue(templateInfoData.Format(false).Contains(certInfo.TemplateName));
        }

        // Validate the number of extensions.
        Assert.AreEqual(expectedExtensionCount, cert.Extensions.Count);

        // Validate EKUs.
        OidCollection ekus = ((X509EnhancedKeyUsageExtension)cert.Extensions.Where(ext => ext.GetType() == typeof(X509EnhancedKeyUsageExtension)).FirstOrDefault()).EnhancedKeyUsages;
        Assert.AreEqual(certInfo.Ekus.Count, ekus.Count);
        foreach (Oid eku in ekus)
        {
            Assert.IsNotNull(certInfo.Ekus.FirstOrDefault(e => e.Value == eku.Value));
        }

        // Should always be end-entity.
        X509BasicConstraintsExtension basicConstrainsts = (X509BasicConstraintsExtension)cert.Extensions.Where(ext => ext.GetType() == typeof(X509BasicConstraintsExtension)).FirstOrDefault();
        Assert.IsTrue(basicConstrainsts.Critical);
        Assert.IsFalse(basicConstrainsts.CertificateAuthority);

        // Should always have a subject key identifier.
        X509SubjectKeyIdentifierExtension subjectKeyId = (X509SubjectKeyIdentifierExtension)cert.Extensions.Where(ext => ext.GetType() == typeof(X509SubjectKeyIdentifierExtension)).FirstOrDefault();
        Assert.IsFalse(subjectKeyId.Critical);

        // Should only ever have DigitalSignature key usage.
        X509KeyUsageExtension keyUsage = (X509KeyUsageExtension)cert.Extensions.Where(ext => ext.GetType() == typeof(X509KeyUsageExtension)).FirstOrDefault();
        Assert.IsTrue(keyUsage.Critical);
        Assert.AreEqual(X509KeyUsageFlags.DigitalSignature, keyUsage.KeyUsages);

        // Verify certificate comment.
        X509Extension comment = cert.Extensions.Where(ext => ext.Oid.Value == CertificateRequestHelper.NetscapeCommentsOID).FirstOrDefault();
        Assert.IsFalse(comment.Critical);
        Assert.AreEqual(TestCertificateComment, comment.Format(false));
    }

    /// <summary>
    /// Prints attributes and extensions of a certificate request.
    /// </summary>
    /// <param name="request"></param>
    public static void DumpRequestAttributesAndExtensions(CertificateRequest request)
    {
        Console.WriteLine("Attributes:");
        foreach (var attribute in request.OtherRequestAttributes)
        {
            Console.WriteLine(attribute.Oid.FriendlyName + ": " + attribute.Format(true));
        }

        Console.WriteLine("Extensions:");
        foreach (var ext in request.CertificateExtensions)
        {
            Console.WriteLine(ext.Oid.FriendlyName + ": " + ext.Format(true));
        }
    }

    // Keeping this here for reference/testing in case we need to add them back in the future.
    //internal static Dictionary<string, string> TemplateToOidMap = new()
    //{
    //    { "MSITDynamicCodeSignerSHA2-CS", "1.3.6.1.4.1.311.21.8.7587021.751874.11030412.6202749.3702260.207.8874745.5703489" },
    //    { "MSITTestCodeSigningSha2-CS", "1.3.6.1.4.1.311.21.8.7587021.751874.11030412.6202749.3702260.207.195000.4717730" },
    //    { "MSITTestCodeSigningSha2-IUM-WSCV-PP-CS", "1.3.6.1.4.1.311.21.8.7587021.751874.11030412.6202749.3702260.207.12105284.11320240" },
    //    { "MSITTestCodeSigningSha2-IUM-WSCV-PP-TCB-CS", "1.3.6.1.4.1.311.21.8.7587021.751874.11030412.6202749.3702260.207.8388153.4771539" },
    //    { "MSITTestCodeSigningSha2-PPI-WSCV-CS", "1.3.6.1.4.1.311.21.8.7587021.751874.11030412.6202749.3702260.207.6698985.8215648" },
    //    { "MSITTestCodeSigningSha2AM-ARM-CS", "1.3.6.1.4.1.311.21.8.7587021.751874.11030412.6202749.3702260.207.7265569.11980042" },
    //    { "MSITTestCodeSigningSha2AM-CS", "1.3.6.1.4.1.311.21.8.7587021.751874.11030412.6202749.3702260.207.1941904.1088204" },
    //    { "MSITTestCodeSigningSha2ARM-CS", "1.3.6.1.4.1.311.21.8.7587021.751874.11030412.6202749.3702260.207.7901015.6217505" },
    //    { "MSITTestCodeSigningSha2Appstore-CS", "1.3.6.1.4.1.311.21.8.7587021.751874.11030412.6202749.3702260.207.4550596.11342367" },
    //    { "MSITTestCodeSigningSha2ELAM-CS", "1.3.6.1.4.1.311.21.8.7587021.751874.11030412.6202749.3702260.207.6174361.10866515" },
    //    { "MSITTestCodeSigningSha2HALExt-CS", "1.3.6.1.4.1.311.21.8.3380221.16601181.3818162.12495781.947198.6.8247584.14582420" },
    //    { "MSITTestCodeSigningSha2HALExt-WP-AE", "1.3.6.1.4.1.311.21.8.7587021.751874.11030412.6202749.3702260.207.914282.15961069" },
    //    { "MSITTestCodeSigningSha2Kits-CS", "1.3.6.1.4.1.311.21.8.7587021.751874.11030412.6202749.3702260.207.3163957.10258795" },
    //    { "MSITTestCodeSigningSha2MicrosoftCorpSystemAppCS", "1.3.6.1.4.1.311.21.8.7587021.751874.11030412.6202749.3702260.207.7721948.16449548" },
    //    { "MSITTestCodeSigningSha2Store1stParty-WP-CS", "1.3.6.1.4.1.311.21.8.7587021.751874.11030412.6202749.3702260.207.5263787.14645125" },
    //    { "MSITTestCodeSigningSha2Store1stParty-WP-WS-CS", "1.3.6.1.4.1.311.21.8.7587021.751874.11030412.6202749.3702260.207.1849285.5821617" },
    //    { "MSITTestCodeSigningSha2Store2ndParty-WP-CS", "1.3.6.1.4.1.311.21.8.7587021.751874.11030412.6202749.3702260.207.4032570.5175205" },
    //    { "MSITTestCodeSigningSha2Store2ndParty-WP-WS-CS", "1.3.6.1.4.1.311.21.8.7587021.751874.11030412.6202749.3702260.207.11735367.14840284" },
    //    { "MSITTestCodeSigningSha2Store3rdParty-WP-CS", "1.3.6.1.4.1.311.21.8.7587021.751874.11030412.6202749.3702260.207.5599124.2478086" },
    //    { "MSITTestCodeSigningSha2Store3rdParty-WP-WS-CS", "1.3.6.1.4.1.311.21.8.7587021.751874.11030412.6202749.3702260.207.7439081.16496653" },
    //    { "MSITTestCodeSigningSha2TCBPP-ARM-CS", "1.3.6.1.4.1.311.21.8.7587021.751874.11030412.6202749.3702260.207.7841573.14682773" },
    //    { "MSITTestCodeSigningSha2TCBPP-CS", "1.3.6.1.4.1.311.21.8.7587021.751874.11030412.6202749.3702260.207.1727846.4766867" },
    //    { "MSITTestCodeSigningSha2WHDV-CS", "1.3.6.1.4.1.311.21.8.3380221.16601181.3818162.12495781.947198.6.6508494.5390692" },
    //    { "MSITTestCodeSigningSha2WP-CS", "1.3.6.1.4.1.311.21.8.7587021.751874.11030412.6202749.3702260.207.904030.13074811" },
    //    { "MSITTestCodeSigningSha2WP-PPL-CS", "1.3.6.1.4.1.311.21.8.7587021.751874.11030412.6202749.3702260.207.6217864.7387975" },
    //    { "MSITTestCodeSigningSha2WP-TCB-PP-CS", "1.3.6.1.4.1.311.21.8.7587021.751874.11030412.6202749.3702260.207.9112938.3721623" },
    //    { "MSITTestCodeSigningSha2WP-TCB-PPL-CS", "1.3.6.1.4.1.311.21.8.7587021.751874.11030412.6202749.3702260.207.7834976.7919331" },
    //    { "MSITTestCodeSigningSha2WSCV-ARM-CS", "1.3.6.1.4.1.311.21.8.7587021.751874.11030412.6202749.3702260.207.13213672.3409812" },
    //    { "MSITTestCodeSigningSha2WSCV-CS", "1.3.6.1.4.1.311.21.8.7587021.751874.11030412.6202749.3702260.207.8829161.11032221" },
    //    { "MSITTestCodeSigningSha2WSCV-WP-AE", "1.3.6.1.4.1.311.21.8.7587021.751874.11030412.6202749.3702260.207.4167089.4524209" },
    //    { "MSITTestCodeSigningSha2WSCVPP-ARM-CS", "1.3.6.1.4.1.311.21.8.7587021.751874.11030412.6202749.3702260.207.12029447.14937308" },
    //    { "MSITTestCodeSigningSha2WSCVPP-CS", "1.3.6.1.4.1.311.21.8.7587021.751874.11030412.6202749.3702260.207.3817013.2540859" },
    //    { "MSITTestCodeSigningSha2Win3rdParty-CS", "1.3.6.1.4.1.311.21.8.7587021.751874.11030412.6202749.3702260.207.8631668.3397906" },
    //    { "MSITTestCodeSigningSha2WinPPL-ARM-CS", "1.3.6.1.4.1.311.21.8.7587021.751874.11030412.6202749.3702260.207.7132025.4722966" },
    //    { "MSITTestCodeSigningSha2WinPPL-CS", "1.3.6.1.4.1.311.21.8.7587021.751874.11030412.6202749.3702260.207.11027355.6604199" },
    //    { "MSITTestCodeSigningSha2WinTCBPPL-ARM-CS", "1.3.6.1.4.1.311.21.8.7587021.751874.11030412.6202749.3702260.207.9243755.16098602" },
    //    { "MSITTestCodeSigningSha2WinTCBPPL-CS", "1.3.6.1.4.1.311.21.8.7587021.751874.11030412.6202749.3702260.207.15549301.15943722" }
    //};
}